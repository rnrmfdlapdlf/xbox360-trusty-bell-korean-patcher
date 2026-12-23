using System;
using System.Collections.Generic;
using System.IO;

namespace TrustyBellKoreanPatcher.Patching
{
    // 선택한 치트를 한글 패치가 끝난 default.xex의 게임 코드에 적용한다.
    // 주소는 일본판 기준이며, 고치기 전에 원래 명령이 맞는지 모두 확인한다.
    // 추가 코드는 코드 영역 끝의 빈 공간(0x82290100부터)에 넣는다.
    internal static class CheatPatcher
    {
        private const uint FileFormatInfoKey = 0x3FF;
        private const uint ImageBase = 0x82000000;

        private sealed class CodeEdit
        {
            public readonly uint Address;
            public readonly uint[] Original;   // null이면 빈 공간(모두 0)
            public readonly uint[] Replacement;

            public CodeEdit(uint address, uint[] original, uint[] replacement)
            {
                Address = address;
                Original = original;
                Replacement = replacement;
            }
        }

        // 필드 메뉴를 열 때 "세이브 포인트 위인가"를 읽는 명령을 항상 1로 바꾼다.
        // 원래 플래그(0x823B52E0)는 필드 조작에도 쓰이므로 건드리지 않는다.
        private static readonly CodeEdit[] SaveAnywhere =
        {
            new CodeEdit(0x8219DF28,
                new uint[] { 0x896B0130 },
                new uint[] { 0x39600001 })
        };

        // 적의 공격에 방어 표시가 떴을 때 버튼을 누른 것으로 처리한다. 반격할 수 있으면 A(반격), 아니면 B(방어).
        // 적의 차례에는 직접 누른 A/B를 무시한다. 너무 일찍 누르면 그 공격을 막을 수 없게 되기 때문이다.
        private static readonly CodeEdit[] AutoGuard =
        {
            new CodeEdit(0x821864F4,
                new uint[] { 0x897D0008 },
                new uint[] { 0x48109C0C }),
            new CodeEdit(0x82290100, null, new uint[]
            {
                0x817D0020, 0x2C0B0000, 0x418200C4, 0x897D0008, 0x2C0B0000, 0x408200B8,
                0x3D600008, 0x616B1FB0, 0x7D7F582E, 0x2C0B0000, 0x418200A4, 0x816B00C4,
                0x2C0B0000, 0x41820098, 0x816B0000, 0x2C0B0000, 0x4182008C, 0x3B800000,
                0x3BC00000, 0x3D600008, 0x616B2004, 0x7D7F582E, 0x2C0B0002, 0x40820070,
                0x815D0020, 0x3D600001, 0x616B3FB8, 0x7D6A58AE, 0x2C0B0000, 0x40820058,
                0x897D003C, 0x716B0002, 0x4082002C, 0x7FE3FB78, 0x4BEDFDB1, 0x546B063F,
                0x4082001C, 0x7FA3EB78, 0x4BEF4441, 0x546B063F, 0x4182000C, 0x3BC00001,
                0x48000024, 0x897D003C, 0x716B0010, 0x40820018, 0x7FA3EB78, 0x4BEF431D,
                0x546B063F, 0x41820008, 0x3B800001, 0x897D0008, 0x4BEF6328
            })
        };

        // 전투 HP를 필드로 되돌리는 단계: "0 이하면 1로"를 "최대 HP로"로 바꾼다.
        private static readonly CodeEdit[] HealAfterBattle =
        {
            new CodeEdit(0x8216D3E4,
                new uint[] { 0x817E0000, 0x2F0B0000, 0x4199000C, 0x39600001, 0x917E0000 },
                new uint[] { 0x817E0004, 0x917E0000, 0x60000000, 0x60000000, 0x60000000 })
        };

        // 적이 등장할 때 두 형태의 최대 HP와 현재 HP를 75%로 줄인다. 게임의 2회차 적 강화와 같은 자리다.
        private static readonly CodeEdit[] WeakenEnemies =
        {
            new CodeEdit(0x82163430,
                new uint[] { 0xE97FC2BE },
                new uint[] { 0x4812CDD0 }),
            new CodeEdit(0x82290200, null, new uint[]
            {
                0x817FC2BC, 0x556AF0BE, 0x7D6A5850, 0x917FC2BC, 0x917FC2B8, 0x817F01C4,
                0x556AF0BE, 0x7D6A5850, 0x917F01C4, 0x917F01C0, 0xE97FC2BE, 0x4BED3208
            })
        };

        // 게임은 2회차부터 적의 HP·공격력·방어력에 1.3을 곱한다. 1회차라서 그냥 끝나는 자리를 추가 코드로 이어,
        // 고른 능력치에 게임과 같은 계산을 한다. 2회차에서는 원래 코드로 돌아가므로 두 번 곱해지지 않는다.
        private const uint EncoreHp = 1;
        private const uint EncoreAttack = 2;
        private const uint EncoreDefense = 4;

        private static CodeEdit[] EncoreStats(uint statMask)
        {
            return new CodeEdit[]
            {
                new CodeEdit(0x82162E08,
                    new uint[] { 0x4D820020 },
                    new uint[] { 0x4812D4F8 }),
                new CodeEdit(0x82290300, null, new uint[]
                {
                    0x41820008, 0x4BED2B08, 0x1D647EC8, 0x7D6B1A14, 0x3D6B0007, 0x396B8C20,
                    0x3D408207, 0xC00A07B4, 0x39200002, 0x39000000 | statMask, 0x814B3D48, 0x2C0AFFFF,
                    0x418200BC, 0x710A0001, 0x41820054, 0xE94B0002, 0xF941FFE0, 0xC9A1FFE0,
                    0xFDA06E9C, 0xFDA06818, 0xEDAD0032, 0xFDA0681E, 0xD9A1FFE0, 0x8141FFE4,
                    0x914B0000, 0xE94B0006, 0xF941FFE0, 0xC9A1FFE0, 0xFDA06E9C, 0xFDA06818,
                    0xEDAD0032, 0xFDA0681E, 0xD9A1FFE0, 0x8141FFE4, 0x914B0004, 0x710A0002,
                    0x4182002C, 0xA94B0008, 0xF941FFE0, 0xC9A1FFE0, 0xFDA06E9C, 0xFDA06818,
                    0xEDAD0032, 0xFDA0681E, 0xD9A1FFE0, 0x8141FFE4, 0xB14B0008, 0x710A0004,
                    0x4182002C, 0xA94B0014, 0xF941FFE0, 0xC9A1FFE0, 0xFDA06E9C, 0xFDA06818,
                    0xEDAD0032, 0xFDA0681E, 0xD9A1FFE0, 0x8141FFE4, 0xB14B0014, 0x396B3F08,
                    0x3529FFFF, 0x4082FF34, 0x4E800020
                })
            };
        }

        // 적이 주는 피해 1.5배: "2회차이면"이라는 조건을 없앤다.
        private static readonly CodeEdit[] EncoreDamage =
        {
            new CodeEdit(0x8216F7D4,
                new uint[] { 0x4082000C },
                new uint[] { 0x4800000C })
        };

        // 적용한 치트 이름을 돌려준다. 고른 치트가 없으면 파일을 건드리지 않는다.
        public static IList<string> Apply(string xexPath, PatchOptions options)
        {
            List<CodeEdit> selected = new List<CodeEdit>();
            List<string> names = new List<string>();
            if (options.SaveAnywhere)
            {
                selected.AddRange(SaveAnywhere);
                names.Add("어디서나 세이브");
            }

            if (options.AutoGuard)
            {
                selected.AddRange(AutoGuard);
                names.Add("오토 방어");
            }

            if (options.HealAfterBattle)
            {
                selected.AddRange(HealAfterBattle);
                names.Add("전투 종료 시 HP 회복");
            }

            if (options.WeakenEnemies)
            {
                selected.AddRange(WeakenEnemies);
                names.Add("적 체력 25% 감소");
            }

            uint statMask = 0;
            if (options.EncoreEnemyHp)
            {
                statMask |= EncoreHp;
                names.Add("적 체력 1.3배");
            }

            if (options.EncoreEnemyAttack)
            {
                statMask |= EncoreAttack;
                names.Add("적 공격력 1.3배");
            }

            if (options.EncoreEnemyDefense)
            {
                statMask |= EncoreDefense;
                names.Add("적 방어력 1.3배");
            }

            if (statMask != 0)
            {
                selected.AddRange(EncoreStats(statMask));
            }

            if (options.EncoreEnemyDamage)
            {
                selected.AddRange(EncoreDamage);
                names.Add("적이 주는 피해 1.5배");
            }

            if (selected.Count == 0)
            {
                return names;
            }

            byte[] xex = File.ReadAllBytes(xexPath);
            foreach (CodeEdit edit in selected)
            {
                int offset = FileOffset(xex, edit.Address, edit.Replacement.Length * 4);
                for (int i = 0; i < edit.Replacement.Length; i++)
                {
                    uint expected = edit.Original == null ? 0 : edit.Original[i];
                    if (Bin.U32BE(xex, offset + i * 4) != expected)
                    {
                        throw new InvalidDataException(
                            "치트를 적용할 게임 코드가 일본판 원본과 다릅니다. (0x" + (edit.Address + (uint)i * 4).ToString("X8") + ")");
                    }
                }
            }

            foreach (CodeEdit edit in selected)
            {
                int offset = FileOffset(xex, edit.Address, edit.Replacement.Length * 4);
                for (int i = 0; i < edit.Replacement.Length; i++)
                {
                    Bin.PutU32BE(xex, offset + i * 4, edit.Replacement[i]);
                }
            }

            File.WriteAllBytes(xexPath, xex);
            return names;
        }

        // 메모리 주소 → 파일 위치. basic 압축은 (저장된 바이트 수, 생략된 0의 수) 묶음이 이어진다.
        private static int FileOffset(byte[] xex, uint address, int length)
        {
            int format = XexTitle.HeaderValue(xex, FileFormatInfoKey);
            if (Bin.U16BE(xex, format + 4) != 0 || Bin.U16BE(xex, format + 6) != 1)
            {
                throw new InvalidDataException("치트를 적용할 수 없는 XEX 형식입니다.");
            }

            int position = checked((int)(address - ImageBase));
            int blocks = ((int)Bin.U32BE(xex, format) - 8) / 8;
            int filePosition = (int)Bin.U32BE(xex, 8);
            int imagePosition = 0;
            for (int i = 0; i < blocks; i++)
            {
                int data = (int)Bin.U32BE(xex, format + 8 + i * 8);
                int zeros = (int)Bin.U32BE(xex, format + 12 + i * 8);
                if (position >= imagePosition && position + length <= imagePosition + data)
                {
                    return filePosition + position - imagePosition;
                }

                filePosition += data;
                imagePosition += data + zeros;
            }

            throw new InvalidDataException("치트를 적용할 코드가 XEX 안에 없습니다.");
        }
    }
}
