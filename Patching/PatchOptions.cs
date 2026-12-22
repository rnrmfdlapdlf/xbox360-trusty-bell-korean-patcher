namespace TrustyBellKoreanPatcher.Patching
{
    // 무엇을 어떤 형식으로 만들지 (화면 또는 명령줄에서 정한다).
    internal sealed class PatchOptions
    {
        public PatchOptions()
        {
            OutputIso = true;
        }

        // 원본 게임: ISO 파일, XEX 폴더 또는 GOD
        public GameSource Source { get; set; }

        // 출력 형식 (여러 개 선택 가능)
        public bool OutputIso { get; set; }
        public bool OutputGod { get; set; }
        public bool OutputXex { get; set; }

        public bool HasOutput
        {
            get { return OutputIso || OutputGod || OutputXex; }
        }
    }
}
