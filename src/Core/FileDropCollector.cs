using System;
using System.Collections.Generic;
using System.IO;

namespace SwfToExe.Core
{
    public sealed class CollectResult
    {
        public readonly List<string> Files = new List<string>();
        public int Ignored;
        public int Missing;
        public int ReadErrors;
    }

    public static class FileDropCollector
    {
        public static CollectResult Collect(IEnumerable<string> paths, bool recursive)
        {
            CollectResult result = new CollectResult();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (paths == null) return result;

            foreach (string raw in paths)
            {
                string path = PathUtil.Clean(raw);
                if (string.IsNullOrEmpty(path)) continue;

                if (PathUtil.DirExists(path))
                {
                    AddDirectory(result, seen, path, recursive);
                    continue;
                }

                if (PathUtil.FileExists(path))
                {
                    if (IsSwf(path)) AddFile(result, seen, path);
                    else result.Ignored++;
                    continue;
                }

                result.Missing++;
            }
            return result;
        }

        public static bool IsSwf(string path)
        {
            string ext = Path.GetExtension(path);
            return string.Equals(ext, ".swf", StringComparison.OrdinalIgnoreCase);
        }

        private static void AddDirectory(CollectResult result, HashSet<string> seen, string dir, bool recursive)
        {
            SearchOption option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            List<string> found = new List<string>();
            try
            {
                foreach (string file in Directory.EnumerateFiles(PathUtil.Extended(dir), "*", option))
                {
                    if (IsSwf(file)) found.Add(file);
                }
            }
            catch (UnauthorizedAccessException)
            {
                result.ReadErrors++;
            }
            catch (IOException)
            {
                result.ReadErrors++;
            }

            found.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string file in found) AddFile(result, seen, file);
        }

        private static void AddFile(CollectResult result, HashSet<string> seen, string file)
        {
            string full = file;
            try { full = Path.GetFullPath(file); }
            catch { }
            if (seen.Add(full)) result.Files.Add(full);
        }
    }
}
