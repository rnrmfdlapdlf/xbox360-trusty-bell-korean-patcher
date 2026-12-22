using System;
using System.Collections.Generic;
using System.IO;

namespace TrustyBellKoreanPatcher.Patching
{
    internal sealed class PatchResult
    {
        public PatchResult()
        {
            Outputs = new List<string>();
        }

        public List<string> Outputs { get; private set; }

        // default.xex를 패치하지 못했을 때의 안내. 정상이면 null.
        public string Warning { get; set; }
    }

    // 전체 흐름: 원본(ISO / XEX 폴더 / GOD) → 작업 폴더 → 한글 패치 → ISO / GOD / XEX.
    // 원본은 읽기만 하고, 결과는 원본 옆에 새 이름으로 만든다.
    internal static class PatchEngine
    {
        private const long GiB = 1024L * 1024 * 1024;
        private const long MinimumIsoBytes = 100L * 1024 * 1024;

        public static PatchResult Run(PatchOptions options, PatchLog log)
        {
            log.Stage(1, "패치 데이터 확인 중...");
            if (options.Source == null)
            {
                throw new InvalidOperationException("패치할 원본 게임(ISO / XEX / GOD)을 먼저 넣어 주세요.");
            }

            if (!options.HasOutput)
            {
                throw new InvalidOperationException("출력 형식(ISO / GOD / XEX)을 하나 이상 선택해 주세요.");
            }

            PatchRuntime.RequirePatchBundle(PatchRuntime.BundleRoot);
            PatchRuntime.RequireTool("exiso.exe");
            PatchRuntime.RequireTool("xextool.exe");
            if (options.OutputGod)
            {
                PatchRuntime.RequireTool("iso2god.exe");
            }

            PatchResult result = PatchGame(options, log);
            log.Stage(100, "완료");
            foreach (string path in result.Outputs)
            {
                log.Info("결과: " + path);
            }

            return result;
        }

        private static PatchResult PatchGame(PatchOptions options, PatchLog log)
        {
            GameSource source = options.Source;
            log.Stage(3, "원본 게임 확인 중...");
            if (!source.Exists())
            {
                throw new FileNotFoundException("선택한 원본 게임이 없습니다.", source.Path);
            }

            if (source.Kind == GameSourceKind.Iso && new FileInfo(source.Path).Length < MinimumIsoBytes)
            {
                throw new InvalidDataException("ISO 파일이 너무 작습니다. 원본 게임 ISO인지 확인해 주세요.");
            }

            string outputDirectory = source.OutputDirectory;
            string baseName = source.BaseName;
            CheckFreeSpace(options, outputDirectory);

            string workName = baseName + "_patcher_work";
            string workRoot = PathUtil.AvailableDirectory(Path.Combine(outputDirectory, workName));
            string extractRoot = Path.Combine(workRoot, "xiso_root");

            // ISO를 고르지 않았는데 XEX 폴더로 GOD를 만들 때는 작업 폴더 안에 임시로 만들고 함께 지운다.
            string isoPath = options.OutputIso
                ? PathUtil.AvailableFile(Path.Combine(outputDirectory, baseName + "_repacked.iso"))
                : Path.Combine(workRoot, "repacked.iso");
            string godDirectory = options.OutputGod
                ? PathUtil.AvailableDirectory(Path.Combine(outputDirectory, baseName + "_GOD"))
                : null;
            string xexDirectory = options.OutputXex
                ? PathUtil.AvailableDirectory(Path.Combine(outputDirectory, baseName + "_XEX"))
                : null;

            PatchResult result = new PatchResult();
            try
            {
                Directory.CreateDirectory(extractRoot);
                bool hasOriginalImage = source.Kind != GameSourceKind.XexFolder;
                string originalImage = source.Kind == GameSourceKind.God ? Path.Combine(workRoot, "source_from_god.iso") : source.Path;
                string gameRoot = PrepareGame(source, workRoot, extractRoot, originalImage, options.OutputGod, log);

                log.Stage(38, "대사·글꼴·이미지 한글 패치 적용 중...");
                PatchBundleApplyResult applied = BinaryPatchBundle.Apply(
                    gameRoot,
                    PatchRuntime.BundleRoot,
                    Math.Max(1, Math.Min(10, Environment.ProcessorCount)),
                    PatchRuntime.ToolPath("xextool.exe"),
                    workRoot);
                log.Info(String.Format("파일 {0:N0}개를 패치했습니다.", applied.TotalFiles));
                if (applied.XexSkipped)
                {
                    result.Warning = "default.xex가 지원하는 일본판과 달라 메뉴·아이템 번역은 빠졌습니다.";
                    log.Info("주의: " + result.Warning + " (" + applied.XexSkipReason + ")");
                }

                if (options.OutputIso || (options.OutputGod && !hasOriginalImage))
                {
                    log.Stage(62, "ISO 생성 중... (몇 분 걸릴 수 있습니다)");
                    BuildIso(gameRoot, isoPath, workRoot);
                    if (options.OutputIso)
                    {
                        result.Outputs.Add(isoPath);
                    }
                }

                if (options.OutputGod)
                {
                    string godImage = isoPath;
                    if (hasOriginalImage)
                    {
                        godImage = Path.Combine(workRoot, "god_image.iso");
                        BuildGodImage(originalImage, godImage, gameRoot, source.Kind == GameSourceKind.God, log);
                    }

                    log.Stage(85, "GOD 생성 중... (몇 분 걸릴 수 있습니다)");
                    BuildGod(godImage, godDirectory, gameRoot, workRoot, log);
                    result.Outputs.Add(godDirectory);
                }

                if (options.OutputXex)
                {
                    // ISO/GOD를 다 만든 뒤 패치된 폴더를 그대로 옮긴다(같은 드라이브라 복사하지 않는다).
                    log.Stage(96, "XEX 폴더 저장 중...");
                    Directory.Move(gameRoot, xexDirectory);
                    result.Outputs.Add(xexDirectory);
                }

                log.Stage(98, "임시 작업 폴더 정리 중...");
                try
                {
                    PathUtil.DeleteWorkDirectory(workRoot, outputDirectory, workName);
                }
                catch (Exception ex)
                {
                    log.Info("결과는 정상이지만 임시 작업 폴더를 지우지 못했습니다: " + ex.Message);
                }

                return result;
            }
            catch
            {
                // 이번 실행에서 만든 작업 폴더와 덜 만들어진 결과물만 지우고, 원래 오류를 그대로 알린다.
                log.Stage(0, "오류가 발생해 임시 파일을 정리하는 중...");
                TryCleanUp(delegate { PathUtil.DeleteWorkDirectory(workRoot, outputDirectory, workName); });
                TryCleanUp(delegate
                {
                    if (options.OutputIso && File.Exists(isoPath))
                    {
                        File.Delete(isoPath);
                    }
                });
                TryCleanUp(delegate { PathUtil.DeleteOutputDirectory(godDirectory); });
                TryCleanUp(delegate { PathUtil.DeleteOutputDirectory(xexDirectory); });
                throw;
            }
        }

        // 원본 게임을 작업 폴더에 풀고 default.xex가 있는 폴더를 돌려준다.
        // GOD는 먼저 originalImage로 복원하며, GOD로 출력할 때는 그 이미지를 남겨 둔다.
        private static string PrepareGame(GameSource source, string workRoot, string extractRoot, string originalImage, bool keepImage, PatchLog log)
        {
            if (source.Kind == GameSourceKind.XexFolder)
            {
                log.Stage(5, "원본 XEX 폴더 복사 중... (몇 분 걸릴 수 있습니다)");
                PathUtil.CopyDirectory(source.Path, extractRoot);
                return FindGameRoot(extractRoot);
            }

            if (source.Kind == GameSourceKind.God)
            {
                log.Stage(5, "원본 GOD를 ISO로 복원 중... (몇 분 걸릴 수 있습니다)");
                GodImageReader.WriteIso(source.GodDataDirectory, originalImage, delegate(int done, int total)
                {
                    log.Progress(5 + 10 * done / total);
                });
            }

            log.Stage(16, "원본 ISO 해제 중... (몇 분 걸릴 수 있습니다)");
            RunTool("exiso.exe",
                "-q -x -d " + ExternalToolRunner.QuoteArgument(extractRoot) + " " + ExternalToolRunner.QuoteArgument(originalImage),
                workRoot);
            if (source.Kind == GameSourceKind.God && !keepImage)
            {
                File.Delete(originalImage);
            }

            return FindGameRoot(extractRoot);
        }

        // exiso는 파일을 폴더에 바로 풀거나, ISO 이름의 하위 폴더에 푼다.
        private static string FindGameRoot(string extractRoot)
        {
            List<string> candidates = new List<string>();
            candidates.Add(extractRoot);
            candidates.AddRange(Directory.GetDirectories(extractRoot));
            foreach (string directory in candidates)
            {
                if (File.Exists(Path.Combine(directory, "default.xex")) && File.Exists(Path.Combine(directory, "index.vmtoc")))
                {
                    return directory;
                }
            }

            throw new InvalidDataException("트러스티 벨의 게임 파일을 찾지 못했습니다. 일본판 원본인지 확인해 주세요.");
        }

        private static void BuildIso(string gameRoot, string isoPath, string workRoot)
        {
            RunTool("exiso.exe",
                "-q -c " + ExternalToolRunner.QuoteArgument(gameRoot) + " " + ExternalToolRunner.QuoteArgument(isoPath),
                workRoot);
            FileInfo info = new FileInfo(isoPath);
            if (!info.Exists || info.Length < MinimumIsoBytes)
            {
                throw new InvalidOperationException("ISO 생성에 실패했습니다.");
            }
        }

        // GOD용 이미지는 원본 이미지에 바뀐 파일만 덮어써서 만든다(XdvdfsImage 참고).
        private static void BuildGodImage(string originalImage, string godImage, string gameRoot, bool deleteOriginalImage, PatchLog log)
        {
            log.Stage(74, "GOD용 이미지 준비 중... (몇 분 걸릴 수 있습니다)");
            XdvdfsImage.CopyWithoutPadding(originalImage, godImage);
            if (deleteOriginalImage)
            {
                File.Delete(originalImage);   // GOD에서 복원한 임시 이미지
            }

            int changed = XdvdfsImage.ApplyFolder(godImage, gameRoot);
            log.Info(String.Format("원본 이미지에 바뀐 파일 {0:N0}개를 덮어썼습니다.", changed));
        }

        private static void BuildGod(string image, string godDirectory, string gameRoot, string workRoot, PatchLog log)
        {
            string gameTitle = XexTitle.Read(Path.Combine(gameRoot, "default.xex"));
            log.Info("게임 이름: " + gameTitle);
            Directory.CreateDirectory(godDirectory);
            RunTool("iso2god.exe",
                "--game-title " + ExternalToolRunner.QuoteArgument(gameTitle) + " "
                + ExternalToolRunner.QuoteArgument(image) + " " + ExternalToolRunner.QuoteArgument(godDirectory),
                workRoot);
            if (Directory.GetFiles(godDirectory, "Data*", SearchOption.AllDirectories).Length == 0)
            {
                throw new InvalidOperationException("GOD 변환 결과가 비어 있습니다.");
            }
        }

        private static void RunTool(string toolName, string arguments, string workingDirectory)
        {
            ExternalToolRunner.Run(PatchRuntime.ToolPath(toolName), arguments, workingDirectory, toolName, null);
        }

        // 게임 파일(약 7GB)이 풀리면서 조금 커지므로 항목마다 9GB로 잡는다.
        private static void CheckFreeSpace(PatchOptions options, string directory)
        {
            string root = Path.GetPathRoot(Path.GetFullPath(directory));
            if (String.IsNullOrEmpty(root) || root.StartsWith(@"\\"))
            {
                return;   // 네트워크 경로는 확인할 수 없다.
            }

            const long unit = 9 * GiB;
            long needed = unit;   // 작업 폴더
            if (options.OutputIso || (options.OutputGod && options.Source.Kind == GameSourceKind.XexFolder))
            {
                needed += unit;
            }

            if (options.OutputGod)
            {
                needed += options.Source.Kind == GameSourceKind.XexFolder ? unit : 2 * unit;   // GOD + 임시 이미지
            }

            if (options.Source.Kind == GameSourceKind.God)
            {
                needed += unit;   // GOD에서 복원한 이미지
            }

            if (new DriveInfo(root).AvailableFreeSpace < needed)
            {
                throw new IOException(String.Format(
                    "결과를 저장할 드라이브({0})의 여유 공간이 부족합니다. 최소 {1:N0}GB가 필요합니다.", root, needed / GiB));
            }
        }

        private static void TryCleanUp(Action cleanUp)
        {
            try
            {
                cleanUp();
            }
            catch (Exception)
            {
                // 정리 중 오류는 원래 오류를 가리지 않도록 삼킨다.
            }
        }
    }
}
