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

        // 치트 (기본값은 모두 꺼짐)
        public bool SaveAnywhere { get; set; }
        public bool AutoGuard { get; set; }
        public bool HealAfterBattle { get; set; }
        public bool WeakenEnemies { get; set; }

        // 2회차 난이도 (항목별로 고를 수 있다)
        public bool EncoreEnemyHp { get; set; }
        public bool EncoreEnemyAttack { get; set; }
        public bool EncoreEnemyDefense { get; set; }
        public bool EncoreEnemyDamage { get; set; }

        public bool HasOutput
        {
            get { return OutputIso || OutputGod || OutputXex; }
        }
    }
}
