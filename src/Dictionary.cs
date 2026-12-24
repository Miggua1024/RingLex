using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Ring
{
    internal class Entry
    {
        public string Word, Phonetic, Meaning;
    }

    internal static class Terms
    {
        public static string Reverse(string query)
        {
            string key = query.Trim(' ', '。', '，', '、', '“', '”');
            return Regex.IsMatch(key, @"^[一-鿿]{1,16}$") ? Lexicon.Reverse(key) : null;
        }

        // Try phrases containing the selection, longest first, without crossing punctuation.
        public static string InContext(string text, int start, int length)
        {
            string selection = text.Substring(start, length).Trim();
            if (selection.Length == 0 || selection.Length > 128) return null;
            start = text.IndexOf(selection, start, StringComparison.Ordinal);
            int left = start, right = start + selection.Length;
            for (int i = 0; i < 4; i++)
            {
                var match = Regex.Match(text.Substring(0, left), @"\b[A-Za-z'-]+[ \t]+$");
                if (!match.Success) break;
                left = match.Index;
            }
            for (int i = 0; i < 4; i++)
            {
                var match = Regex.Match(text.Substring(right), @"^[ \t]+[A-Za-z'-]+\b");
                if (!match.Success) break;
                right += match.Length;
            }
            string best = selection;
            var words = Regex.Matches(text.Substring(left, right - left), @"[A-Za-z'-]+");
            for (int i = 0; i < words.Count && left + words[i].Index <= start; ++i)
            for (int j = Math.Min(i + 4, words.Count - 1); j > i; --j)
            {
                int end = words[j].Index + words[j].Length;
                if (left + end < start + selection.Length) break;
                string phrase = Regex.Replace(text.Substring(left + words[i].Index, end - words[i].Index), @"\s+", " ");
                if (phrase.Length > best.Length && Lexicon.Lookup(phrase) != null) best = phrase;
            }
            return best;
        }
    }

    // Only the sparse directory lives in memory; one compressed page per search.
    internal static class Lexicon
    {
        private const int Magic = 0x3144584C; // LXD1
        private static readonly string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "words.bin");
        private static readonly string SoundPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sounds.bin");
        private static readonly Lazy<Directory> cache = new Lazy<Directory>(() => Load(PathName));
        private static readonly Lazy<Directory> sounds = new Lazy<Directory>(() => Load(SoundPath));
        private static readonly string ReversePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reverse.bin");
        private static readonly Lazy<Directory> reverse = new Lazy<Directory>(() => Load(ReversePath));
        private static readonly string VariantPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "variants.bin");
        private static readonly Lazy<Directory> variants = new Lazy<Directory>(() => Load(VariantPath));
        private class Directory
        {
            internal string[] Keys;
            internal int[] Offsets;
        }

        private static Directory Load(string path)
        {
            using (var input = new BinaryReader(File.OpenRead(path)))
            {
                if (input.ReadInt32() != Magic) throw new InvalidDataException();
                int index = input.ReadInt32();
                if (index < 8 || index >= input.BaseStream.Length) throw new InvalidDataException();
                input.BaseStream.Position = index;
                int n = input.ReadInt32();
                if (n < 1 || n > 65536) throw new InvalidDataException();
                var dir = new Directory { Keys = new string[n], Offsets = new int[n + 1] };
                for (int i = 0; i < n; ++i)
                {
                    dir.Keys[i] = input.ReadString();
                    dir.Offsets[i] = input.ReadInt32();
                    if (dir.Offsets[i] < 8 || dir.Offsets[i] >= index) throw new InvalidDataException();
                }
                dir.Offsets[n] = index;
                return dir;
            }
        }

        private static string Find(string key, Stream file, Directory dir)
        {
            int pos = Array.BinarySearch(dir.Keys, key, StringComparer.Ordinal);
            if (pos < 0) pos = ~pos - 1;
            if (pos < 0) return null;
            int bytes = dir.Offsets[pos + 1] - dir.Offsets[pos];
            if (bytes <= 0 || bytes > 262144) return null;
            file.Position = dir.Offsets[pos];
            byte[] page = new BinaryReader(file, Encoding.UTF8, true).ReadBytes(bytes);
            using (var raw = new MemoryStream(page))
            using (var zip = new DeflateStream(raw, CompressionMode.Decompress))
            using (var reader = new StreamReader(zip, Encoding.UTF8))
            {
                string line;
                string needle = key + "\t";
                while ((line = reader.ReadLine()) != null)
                    if (line.StartsWith(needle, StringComparison.Ordinal)) return line.Substring(needle.Length);
            }
            return null;
        }

        internal static string[] Pronunciations(string word)
        {
            try
            {
                var dir = sounds.Value;
                using (var file = File.OpenRead(SoundPath))
                {
                    var value = Find(word.ToLowerInvariant(), file, dir);
                    if (value != null)
                    {
                        var fields = value.Split('\t');
                        // Ordinary UK/US IPA and clips, followed by optional US/UK IPA and UK clip triples.
                        if (fields.Length >= 4 && (fields.Length - 4) % 3 == 0) return fields;
                    }
                }
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is InvalidDataException || e is UnauthorizedAccessException ||
                      e is ArgumentException || e is FormatException || e is IndexOutOfRangeException)) throw;
            }
            return new[] {"", "", "", ""};
        }

        internal static string Reverse(string key) { return Extra(key, ReversePath, reverse); }
        internal static string Variants(string word) { return Extra(word.ToLowerInvariant(), VariantPath, variants); }

        private static string Extra(string key, string path, Lazy<Directory> index)
        {
            try
            {
                var dir = index.Value;
                using (var file = File.OpenRead(path)) return Find(key, file, dir);
            }
            catch (Exception e)
            {
                if (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException ||
                    e is FormatException || e is ArgumentException || e is IndexOutOfRangeException) return null;
                throw;
            }
        }

        public static Entry Lookup(string word)
        {
            if (String.IsNullOrWhiteSpace(word) || word.Length > 128) return null;
            string key = word.Trim().Trim('“', '”', '"', '‘', '’', '\'', ':', ',', '.', '?', '!', ';')
                .Replace('’', '\'').Replace('‐', '-').Replace('‑', '-').Replace('\u00A0', ' ').ToLowerInvariant();
            if (key.EndsWith("'s", StringComparison.Ordinal) && key.Length > 3) key = key.Substring(0, key.Length - 2);
            if (key.Length == 0) return null;
            try
            {
                Directory dir = cache.Value;
                using (var file = File.OpenRead(PathName))
                {
                    string value = Find(key, file, dir);
                    if (value == null && key.IndexOf('-') >= 0) value = Find(key.Replace('-', ' '), file, dir);
                    if (value == null && key.IndexOf(' ') >= 0) value = Find(key.Replace(' ', '-'), file, dir);
                    if (value == null) return null;
                    if (value[0] == '=') value = Find(value.Substring(1), file, dir);
                    if (String.IsNullOrEmpty(value)) return null;
                    string[] fields = value.Split('\t');
                    if (fields.Length != 3) return null;
                    return new Entry { Word = fields[0], Phonetic = fields[1], Meaning = fields[2].Replace("\\n", "\n") };
                }
            }
            catch (Exception ex)
            {
                if (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is FormatException || ex is ArgumentException || ex is IndexOutOfRangeException) return null;
                throw;
            }
        }
    }
}
