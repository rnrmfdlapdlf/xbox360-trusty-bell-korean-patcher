using System;
using System.IO;

namespace TrustyBellKoreanPatcher.Patching
{
    internal static class PathUtil
    {
        public static string AvailableDirectory(string desired)
        {
            if (!Directory.Exists(desired) && !File.Exists(desired))
            {
                return desired;
            }

            for (int i = 2; i < 1000; i++)
            {
                string candidate = desired + "_" + i;
                if (!Directory.Exists(candidate) && !File.Exists(candidate))
                {
                    return candidate;
                }
            }

            throw new IOException("사용 가능한 폴더 이름을 찾을 수 없습니다: " + desired);
        }

        public static string AvailableFile(string desired)
        {
            if (!File.Exists(desired) && !Directory.Exists(desired))
            {
                return desired;
            }

            string dir = Path.GetDirectoryName(desired);
            string name = Path.GetFileNameWithoutExtension(desired);
            string ext = Path.GetExtension(desired);
            for (int i = 2; i < 1000; i++)
            {
                string candidate = Path.Combine(dir, name + "_" + i + ext);
                if (!File.Exists(candidate) && !Directory.Exists(candidate))
                {
                    return candidate;
                }
            }

            throw new IOException("사용 가능한 파일 이름을 찾을 수 없습니다: " + desired);
        }

        /// <summary>
        /// Deletes a temporary work folder created by the patcher. Refuses
        /// anything that is not a direct child of <paramref name="parent"/>
        /// with the expected name, or that contains links.
        /// </summary>
        public static void DeleteWorkDirectory(string workDir, string parent, string expectedName)
        {
            DirectoryInfo dir = new DirectoryInfo(Path.GetFullPath(workDir));
            if (!dir.Exists)
            {
                return;
            }

            string parentFull = new DirectoryInfo(Path.GetFullPath(parent)).FullName.TrimEnd('\\');
            if (dir.Parent == null || !String.Equals(dir.Parent.FullName.TrimEnd('\\'), parentFull, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("임시 작업 폴더 위치가 예상과 다릅니다: " + dir.FullName);
            }

            if (!dir.Name.StartsWith(expectedName, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("임시 작업 폴더 이름이 예상과 다릅니다: " + dir.FullName);
            }

            EnsureNoReparsePoints(dir.FullName);
            Directory.Delete(dir.FullName, true);
        }

        /// <summary>Deletes an output folder this run created (used when the run fails).</summary>
        public static void DeleteOutputDirectory(string directory)
        {
            if (directory != null && Directory.Exists(directory))
            {
                EnsureNoReparsePoints(directory);
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Copies a folder tree (XEX folder input -> work folder). The source is only read.</summary>
        public static void CopyDirectory(string sourceDirectory, string destinationDirectory)
        {
            Directory.CreateDirectory(destinationDirectory);
            foreach (string file in Directory.GetFiles(sourceDirectory))
            {
                File.Copy(file, Path.Combine(destinationDirectory, Path.GetFileName(file)));
            }

            foreach (string directory in Directory.GetDirectories(sourceDirectory))
            {
                CopyDirectory(directory, Path.Combine(destinationDirectory, Path.GetFileName(directory)));
            }
        }

        private static void EnsureNoReparsePoints(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException("임시 작업 폴더에 링크가 있어 안전하게 삭제할 수 없습니다: " + path);
            }

            foreach (string entry in Directory.GetFileSystemEntries(path))
            {
                FileAttributes attributes = File.GetAttributes(entry);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new IOException("임시 작업 폴더에 링크가 있어 안전하게 삭제할 수 없습니다: " + entry);
                }

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    EnsureNoReparsePoints(entry);
                }
            }
        }
    }
}
