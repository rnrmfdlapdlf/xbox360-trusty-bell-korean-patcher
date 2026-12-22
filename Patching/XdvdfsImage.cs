using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TrustyBellKoreanPatcher.Patching
{
    // GOD용 게임 이미지를 원본 이미지로 만든다.
    // exiso로 새로 만든 이미지의 GOD는 실기에서 시작 직후 튕겼고, 원본 배치를 유지한 이미지의 GOD는 정상 동작했다.
    //
    // 1) CopyWithoutPadding: 앞쪽 채움 데이터(약 1.7GB)만 빼고 복사한다.
    //    파일 순서, 간격, 속성, 폴더 목록은 원본 그대로이고 전체가 앞으로 당겨질 뿐이다(실기 확인).
    // 2) ApplyFolder: 바뀐 파일만 덮어쓴다.
    //
    // 파일이 원래 차지하던 섹터 안에 들어가면 제자리에 쓴다. 커진 파일은 다른 커진 파일이 비운 자리에 넣고,
    // 맞는 자리가 없으면 마지막 파일 뒤로 옮긴다. 그 뒤 파일 목록(XDVDFS)의 시작 섹터와 크기를 고친다.
    // 이 게임은 커지는 파일이 500개가 넘어서, 비운 자리를 다시 쓰지 않으면 이미지가 3GB쯤 커진다.
    internal static class XdvdfsImage
    {
        private const int SectorSize = 2048;
        private const long RelocationAlignment = 0x10000;
        private const string VolumeMagic = "MICROSOFT*XBOX*MEDIA";
        private const byte DirectoryAttribute = 0x10;
        private const long VolumeOffset = 0x10000;
        private const int RootSectorField = 20;

        // 볼륨 정보(32번 섹터)가 있는 맨 앞은 남기고, 1MB 단위로 당겨 섹터 정렬을 유지한다.
        private const uint HeadSectors = 64;
        private const uint ShiftUnit = 512;

        // 게임 파티션이 시작할 수 있는 위치(XISO, XGD2, XGD1, XGD3)
        private static readonly long[] PartitionOffsets = { 0, 0xFD90000, 0x18300000, 0x2080000 };

        private sealed class Entry
        {
            public long TableOffset;
            public uint Sector;
            public uint Size;
            public string Path;
            public bool IsDirectory;
            public long NewSize;
        }

        // 이미지 안의 빈자리 (파티션 기준 바이트 위치)
        private sealed class Extent
        {
            public long Start;
            public long End;
        }

        /// <summary>
        /// Writes the game partition of <paramref name="sourcePath"/> to a new image without the filler before
        /// the first directory / file; returns the number of bytes left out.
        /// </summary>
        public static long CopyWithoutPadding(string sourcePath, string outputPath)
        {
            using (FileStream source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            using (FileStream output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1 << 20))
            {
                byte[] volume;
                long partition = FindPartition(source, out volume);
                uint root = Bin.U32LE(volume, RootSectorField);
                List<Entry> entries = new List<Entry>();
                long used = 0;
                ReadDirectory(source, partition, root, Bin.U32LE(volume, RootSectorField + 4), "", entries, ref used);

                uint first = root;
                foreach (Entry entry in entries)
                {
                    if (entry.Size > 0)
                    {
                        first = Math.Min(first, entry.Sector);
                    }
                }

                uint shift = first > HeadSectors ? (first - HeadSectors) / ShiftUnit * ShiftUnit : 0;
                long shiftBytes = (long)shift * SectorSize;
                long head = (long)(first - shift) * SectorSize;
                long end = Math.Min(source.Length - partition, Align(used, RelocationAlignment));
                CopyRange(source, partition, output, head);
                CopyRange(source, partition + head + shiftBytes, output, end - head - shiftBytes);

                WriteU32LE(output, VolumeOffset + RootSectorField, root - shift);
                foreach (Entry entry in entries)
                {
                    if (entry.Size > 0)
                    {
                        WriteU32LE(output, entry.TableOffset - partition - shiftBytes + 4, entry.Sector - shift);
                    }
                }

                return shiftBytes;
            }
        }

        /// <summary>Overwrites the files of <paramref name="imagePath"/> that differ from <paramref name="gameRoot"/>; returns how many changed.</summary>
        public static int ApplyFolder(string imagePath, string gameRoot)
        {
            using (FileStream image = new FileStream(imagePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None, 1 << 20))
            {
                byte[] volume;
                long partition = FindPartition(image, out volume);
                List<Entry> entries = new List<Entry>();
                long used = 0;   // 파일과 폴더 목록이 쓰는 영역의 끝 (파티션 기준)
                ReadDirectory(image, partition, Bin.U32LE(volume, RootSectorField), Bin.U32LE(volume, RootSectorField + 4), "", entries, ref used);

                List<Entry> grown = new List<Entry>();
                List<Extent> holes = new List<Extent>();
                int changed = 0;
                foreach (Entry entry in entries)
                {
                    if (entry.IsDirectory)
                    {
                        continue;
                    }

                    string source = Path.Combine(gameRoot, entry.Path);
                    if (!File.Exists(source))
                    {
                        throw new FileNotFoundException("패치된 게임 폴더에 원본 파일이 없습니다.", source);
                    }

                    entry.NewSize = new FileInfo(source).Length;
                    if (entry.NewSize > UInt32.MaxValue)
                    {
                        throw new InvalidDataException("파일이 너무 큽니다: " + entry.Path);
                    }

                    long position = (long)entry.Sector * SectorSize;
                    if (entry.NewSize == entry.Size && SameContent(image, partition + position, source))
                    {
                        continue;
                    }

                    changed++;
                    long room = Align(entry.Size, SectorSize);
                    if (entry.NewSize <= room)
                    {
                        WriteFile(image, partition, entry, position, room, source);
                        continue;
                    }

                    grown.Add(entry);
                    if (room > 0)
                    {
                        holes.Add(new Extent { Start = position, End = position + room });
                    }
                }

                // 큰 파일부터 빈자리를 고른다. 원본과 비교하는 읽기가 모두 끝난 뒤라 빈자리를 덮어써도 된다.
                MergeExtents(holes);
                grown.Sort(delegate(Entry x, Entry y)
                {
                    int bySize = y.NewSize.CompareTo(x.NewSize);
                    return bySize != 0 ? bySize : x.Sector.CompareTo(y.Sector);
                });
                long free = Align(used, RelocationAlignment);
                foreach (Entry entry in grown)
                {
                    long room = Align(entry.NewSize, SectorSize);
                    long position = TakeHole(holes, room);
                    if (position < 0)
                    {
                        position = free;
                        free = Align(position + room, RelocationAlignment);
                    }

                    WriteFile(image, partition, entry, position, room, Path.Combine(gameRoot, entry.Path));
                }

                // 뒤쪽에 남은 원본 채움 데이터를 잘라낸다. 끝은 64KB 단위로 맞춘다.
                long end = partition + free;
                if (image.Length > end)
                {
                    image.SetLength(end);
                }

                return changed;
            }
        }

        /// <summary>Joins extents that touch each other.</summary>
        private static void MergeExtents(List<Extent> extents)
        {
            extents.Sort(delegate(Extent x, Extent y) { return x.Start.CompareTo(y.Start); });
            for (int i = extents.Count - 1; i > 0; i--)
            {
                if (extents[i - 1].End == extents[i].Start)
                {
                    extents[i - 1].End = extents[i].End;
                    extents.RemoveAt(i);
                }
            }
        }

        /// <summary>Takes room from the smallest hole that is large enough; returns -1 when there is none.</summary>
        private static long TakeHole(List<Extent> holes, long room)
        {
            Extent best = null;
            foreach (Extent hole in holes)
            {
                if (Align(hole.Start, RelocationAlignment) + room <= hole.End
                    && (best == null || hole.End - hole.Start < best.End - best.Start))
                {
                    best = hole;
                }
            }

            if (best == null)
            {
                return -1;
            }

            long position = Align(best.Start, RelocationAlignment);
            best.Start = position + room;
            return position;
        }

        private static void WriteFile(FileStream image, long partition, Entry entry, long position, long room, string source)
        {
            CopyInto(image, partition + position, source, room);
            WriteU32LE(image, entry.TableOffset + 4, (uint)(position / SectorSize));
            WriteU32LE(image, entry.TableOffset + 8, (uint)entry.NewSize);
        }

        private static long FindPartition(FileStream image, out byte[] volume)
        {
            volume = new byte[0x20];
            foreach (long offset in PartitionOffsets)
            {
                if (offset + VolumeOffset + volume.Length > image.Length)
                {
                    continue;
                }

                image.Seek(offset + VolumeOffset, SeekOrigin.Begin);
                ReadExactly(image, volume, volume.Length);
                if (Bin.StartsWith(volume, VolumeMagic))
                {
                    return offset;
                }
            }

            throw new InvalidDataException("게임 이미지의 파일 목록을 찾지 못했습니다.");
        }

        private static void ReadDirectory(FileStream image, long partition, uint sector, uint size, string path, List<Entry> entries, ref long used)
        {
            if (size == 0)
            {
                return;
            }

            long tableOffset = partition + (long)sector * SectorSize;
            byte[] table = new byte[size];
            image.Seek(tableOffset, SeekOrigin.Begin);
            ReadExactly(image, table, table.Length);
            used = Math.Max(used, (long)sector * SectorSize + Align(size, SectorSize));

            // 목록은 이진 트리: 왼쪽/오른쪽 u16(4바이트 단위), 섹터 u32, 크기 u32, 속성 u8, 이름 길이 u8, 이름
            HashSet<int> visited = new HashSet<int>();
            Stack<int> pending = new Stack<int>();
            pending.Push(0);
            while (pending.Count > 0)
            {
                int offset = pending.Pop();
                if (offset + 14 > table.Length || !visited.Add(offset))
                {
                    throw new InvalidDataException("게임 이미지의 파일 목록이 손상되었습니다.");
                }

                int left = Bin.U16LE(table, offset) * 4;
                int right = Bin.U16LE(table, offset + 2) * 4;
                uint start = Bin.U32LE(table, offset + 4);
                uint length = Bin.U32LE(table, offset + 8);
                string name = Path.Combine(path, Encoding.ASCII.GetString(table, offset + 14, table[offset + 13]));
                bool isDirectory = (table[offset + 12] & DirectoryAttribute) != 0;
                entries.Add(new Entry { TableOffset = tableOffset + offset, Sector = start, Size = length, Path = name, IsDirectory = isDirectory });
                if (isDirectory)
                {
                    ReadDirectory(image, partition, start, length, name, entries, ref used);
                }
                else
                {
                    used = Math.Max(used, (long)start * SectorSize + Align(length, SectorSize));
                }

                if (right != 0)
                {
                    pending.Push(right);
                }

                if (left != 0)
                {
                    pending.Push(left);
                }
            }
        }

        private static bool SameContent(FileStream image, long offset, string sourcePath)
        {
            byte[] a = new byte[1 << 20];
            byte[] b = new byte[1 << 20];
            image.Seek(offset, SeekOrigin.Begin);
            using (FileStream source = File.OpenRead(sourcePath))
            {
                long left = source.Length;
                while (left > 0)
                {
                    int count = (int)Math.Min(left, a.Length);
                    ReadExactly(image, a, count);
                    ReadExactly(source, b, count);
                    for (int i = 0; i < count; i++)
                    {
                        if (a[i] != b[i])
                        {
                            return false;
                        }
                    }

                    left -= count;
                }
            }

            return true;
        }

        /// <summary>Copies the file and fills the rest of its room with zeros.</summary>
        private static void CopyInto(FileStream image, long offset, string sourcePath, long room)
        {
            image.Seek(offset, SeekOrigin.Begin);
            using (FileStream source = File.OpenRead(sourcePath))
            {
                source.CopyTo(image, 1 << 20);
                byte[] zeros = new byte[1 << 16];
                for (long left = room - source.Length; left > 0; left -= zeros.Length)
                {
                    image.Write(zeros, 0, (int)Math.Min(left, zeros.Length));
                }
            }
        }

        private static void CopyRange(FileStream source, long offset, FileStream output, long count)
        {
            byte[] buffer = new byte[1 << 20];
            source.Seek(offset, SeekOrigin.Begin);
            for (long left = count; left > 0; left -= buffer.Length)
            {
                int part = (int)Math.Min(left, buffer.Length);
                ReadExactly(source, buffer, part);
                output.Write(buffer, 0, part);
            }
        }

        private static void WriteU32LE(FileStream image, long offset, uint value)
        {
            byte[] bytes = new byte[4];
            Bin.PutU32LE(bytes, 0, value);
            image.Seek(offset, SeekOrigin.Begin);
            image.Write(bytes, 0, bytes.Length);
        }

        private static long Align(long value, long unit)
        {
            return (value + unit - 1) / unit * unit;
        }

        private static void ReadExactly(Stream stream, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0)
                {
                    throw new EndOfStreamException("게임 이미지가 예상보다 짧습니다.");
                }

                offset += read;
            }
        }
    }
}
