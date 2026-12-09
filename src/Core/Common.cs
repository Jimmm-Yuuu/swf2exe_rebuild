using System;
using System.IO;
using System.Text;

namespace SwfToExe.Core
{
    // 带本地化键的错误，UI 层负责翻译
    public sealed class AppError : Exception
    {
        public readonly string Key;
        public readonly object[] Args;

        public AppError(string key, params object[] args)
            : base(key)
        {
            Key = key;
            Args = args ?? new object[0];
        }

        public AppError(string key, Exception inner, params object[] args)
            : base(key, inner)
        {
            Key = key;
            Args = args ?? new object[0];
        }
    }

    public static class PathUtil
    {
        public static string Clean(string path)
        {
            if (path == null) return null;
            string p = path.Trim().Trim('"');
            p = Environment.ExpandEnvironmentVariables(p);
            return p;
        }

        // 只给接近 MAX_PATH 的路径加 \\?\ 前缀，普通路径保持原样
        public static string Extended(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) return path;
            if (path.Length < 245) return path;
            if (path.StartsWith(@"\\", StringComparison.Ordinal)) return @"\\?\UNC\" + path.Substring(2);
            if (path.Length >= 2 && path[1] == ':') return @"\\?\" + path;
            return path;
        }

        public static string Combine(string dir, string name)
        {
            if (string.IsNullOrEmpty(dir)) return name;
            if (dir.EndsWith("\\", StringComparison.Ordinal) || dir.EndsWith("/", StringComparison.Ordinal))
                return dir + name;
            return dir + "\\" + name;
        }

        public static string DirectoryOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int i = path.LastIndexOfAny(new char[] { '\\', '/' });
            if (i < 0) return "";
            if (i == 2 && path.Length > 1 && path[1] == ':') return path.Substring(0, 3);
            return path.Substring(0, i);
        }

        public static string FileNameOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int i = path.LastIndexOfAny(new char[] { '\\', '/' });
            return i < 0 ? path : path.Substring(i + 1);
        }

        public static string FileNameWithoutExtension(string path)
        {
            string name = FileNameOf(path);
            int i = name.LastIndexOf('.');
            return i > 0 ? name.Substring(0, i) : name;
        }

        public static bool FileExists(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            try { return File.Exists(Extended(path)); }
            catch { return false; }
        }

        public static bool DirExists(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            try { return Directory.Exists(Extended(path)); }
            catch { return false; }
        }

        public static void EnsureDirectory(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new AppError("err.invalidPath", path);
            if (DirExists(path)) return;
            try { Directory.CreateDirectory(Extended(path)); }
            catch (Exception ex) { throw new AppError("err.outDir", ex, path); }
        }

        public static string NormalizeDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return dir;
            string p = dir.Trim().Trim('"');
            while (p.Length > 3 && (p.EndsWith("\\", StringComparison.Ordinal) || p.EndsWith("/", StringComparison.Ordinal)))
                p = p.Substring(0, p.Length - 1);
            return p;
        }

        public static string AbsolutePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            string p = Clean(path);
            if (Path.IsPathRooted(p)) return p;
            return Combine(Environment.CurrentDirectory, p);
        }
    }

    public static class TextFile
    {
        public static readonly Encoding Utf8 = new UTF8Encoding(false);
    }
}
