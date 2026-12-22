using System;
using System.IO;

namespace TrustyBellKoreanPatcher.Patching
{
    // 프로그램 옆 Assets 폴더(패치 데이터, 도구, 글꼴)의 위치와 존재 확인.
    internal static class PatchRuntime
    {
        public static string AssetsRoot
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets"); }
        }

        public static string BundleRoot
        {
            get { return Path.Combine(AssetsRoot, "PatchBundle"); }
        }

        public static string ToolPath(string fileName)
        {
            return Path.Combine(AssetsRoot, "Tools", fileName);
        }

        // 도구는 파일이 있는지만 확인한다. 버전·해시는 미리 검사하지 않는다.
        public static void RequireTool(string fileName)
        {
            RequireFile(ToolPath(fileName), fileName);
        }

        public static void RequireFile(string path, string displayName)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException(displayName + "을(를) 찾을 수 없습니다. 프로그램 폴더의 Assets 폴더를 확인해 주세요.", path);
            }
        }

        public static void RequirePatchBundle(string bundleRoot)
        {
            RequireFile(Path.Combine(bundleRoot, "manifest.tsv"), "패치 데이터");
            string patchRoot = Path.Combine(bundleRoot, "patches");
            if (!Directory.Exists(patchRoot) || Directory.GetFiles(patchRoot, "*.tbp.gz").Length == 0)
            {
                throw new DirectoryNotFoundException("패치 데이터를 찾을 수 없습니다: " + patchRoot);
            }
        }
    }
}
