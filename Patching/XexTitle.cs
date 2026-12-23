using System;
using System.IO;
using System.Text;

namespace TrustyBellKoreanPatcher.Patching
{
    /// <summary>
    /// The game name stored in the original default.xex (XDBF resource, title
    /// string 0x8000 of the default language). iso2god does not know this game,
    /// so without it the GOD has no name on the console.
    /// </summary>
    internal static class XexTitle
    {
        private const string Fallback = "Trusty Bell";
        private const uint ResourceInfoKey = 0x2FF;
        private const uint FileFormatInfoKey = 0x3FF;
        private const uint ImageBase = 0x82000000;
        private const int TitleStringId = 0x8000;
        private const ulong DefaultLanguageId = 0x58535443;   // "XSTC"

        /// <summary>Reads the name from a decrypted, basic-compressed default.xex.</summary>
        public static string Read(string decryptedXexPath)
        {
            try
            {
                string title = ReadXdbfTitle(ReadResource(File.ReadAllBytes(decryptedXexPath)));
                return String.IsNullOrWhiteSpace(title) ? Fallback : title.Trim();
            }
            catch (Exception ex)
            {
                if (ex is IndexOutOfRangeException || ex is ArgumentException || ex is InvalidDataException || ex is OverflowException)
                {
                    return Fallback;   // 이름을 못 읽어도 패치는 계속한다.
                }

                throw;
            }
        }

        private static byte[] ReadResource(byte[] xex)
        {
            int resource = HeaderValue(xex, ResourceInfoKey);
            int format = HeaderValue(xex, FileFormatInfoKey);
            int address = checked((int)(Bin.U32BE(xex, resource + 12) - ImageBase));
            int size = checked((int)Bin.U32BE(xex, resource + 16));
            byte[] result = new byte[size];

            // basic 압축: (저장된 바이트 수, 생략된 0의 수) 묶음이 이어진다.
            int blocks = ((int)Bin.U32BE(xex, format) - 8) / 8;
            int filePosition = (int)Bin.U32BE(xex, 8);
            int imagePosition = 0;
            for (int i = 0; i < blocks; i++)
            {
                int data = (int)Bin.U32BE(xex, format + 8 + i * 8);
                int zeros = (int)Bin.U32BE(xex, format + 12 + i * 8);
                int from = Math.Max(address, imagePosition);
                int to = Math.Min(address + size, imagePosition + data);
                if (from < to)
                {
                    Buffer.BlockCopy(xex, filePosition + from - imagePosition, result, from - address, to - from);
                }

                filePosition += data;
                imagePosition += data + zeros;
            }

            return result;
        }

        internal static int HeaderValue(byte[] xex, uint key)
        {
            int count = (int)Bin.U32BE(xex, 20);
            for (int i = 0; i < count; i++)
            {
                if (Bin.U32BE(xex, 24 + i * 8) == key)
                {
                    return (int)Bin.U32BE(xex, 28 + i * 8);
                }
            }

            throw new InvalidDataException("XEX 헤더 항목이 없습니다.");
        }

        private static string ReadXdbfTitle(byte[] d)
        {
            if (!Bin.StartsWith(d, "XDBF"))
            {
                throw new InvalidDataException("XDBF가 아닙니다.");
            }

            int entryCount = (int)Bin.U32BE(d, 12);
            int dataStart = 24 + (int)Bin.U32BE(d, 8) * 18 + (int)Bin.U32BE(d, 16) * 8;
            ulong language = 0;
            for (int i = 0; i < entryCount; i++)
            {
                int entry = 24 + i * 18;
                if (Bin.U16BE(d, entry) == 1 && EntryId(d, entry) == DefaultLanguageId)
                {
                    int end = dataStart + (int)Bin.U32BE(d, entry + 10) + (int)Bin.U32BE(d, entry + 14);
                    language = Bin.U32BE(d, end - 4);
                }
            }

            for (int i = 0; i < entryCount; i++)
            {
                int entry = 24 + i * 18;
                if (Bin.U16BE(d, entry) != 3 || EntryId(d, entry) != language)
                {
                    continue;
                }

                int position = dataStart + (int)Bin.U32BE(d, entry + 10) + 12;
                int strings = Bin.U16BE(d, position);
                position += 2;
                for (int k = 0; k < strings; k++)
                {
                    int id = Bin.U16BE(d, position);
                    int length = Bin.U16BE(d, position + 2);
                    if (id == TitleStringId)
                    {
                        return Encoding.UTF8.GetString(d, position + 4, length);
                    }

                    position += 4 + length;
                }
            }

            return null;
        }

        private static ulong EntryId(byte[] d, int entry)
        {
            return (ulong)Bin.U32BE(d, entry + 2) << 32 | Bin.U32BE(d, entry + 6);
        }
    }
}
