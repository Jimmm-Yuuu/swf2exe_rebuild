using System;
using System.Collections.Generic;
using System.IO;

namespace SwfToExe.Core
{
    public sealed class Settings
    {
        public string Language = "";
        public string Theme = "system";
        public string OutputDir = "";
        public string KernelPath = "";
        public bool Recursive = true;
        public string Overwrite = "auto";
        public string LastInputDir = "";

        private static string _storageDirectory;

        public static string StorageDirectory
        {
            get
            {
                if (!string.IsNullOrEmpty(_storageDirectory)) return _storageDirectory;
                string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(root)) root = AppDomain.CurrentDomain.BaseDirectory;
                return PathUtil.Combine(root, "SwfToExe");
            }
            set { _storageDirectory = value; }
        }

        public static string StorageFile
        {
            get { return PathUtil.Combine(StorageDirectory, "settings.ini"); }
        }

        public static Settings Load()
        {
            Settings settings = new Settings();
            try
            {
                if (!PathUtil.FileExists(StorageFile)) return settings;
                foreach (string raw in File.ReadAllLines(PathUtil.Extended(StorageFile), TextFile.Utf8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string value = line.Substring(eq + 1).Trim();
                    switch (key)
                    {
                        case "language": settings.Language = value; break;
                        case "theme": settings.Theme = value; break;
                        case "outputdir": settings.OutputDir = value; break;
                        case "kernelpath": settings.KernelPath = value; break;
                        case "recursive": settings.Recursive = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "overwrite": settings.Overwrite = value; break;
                        case "lastinputdir": settings.LastInputDir = value; break;
                    }
                }
            }
            catch
            {
                // 设置损坏时退回默认值
            }
            return settings;
        }

        public void Save()
        {
            try
            {
                PathUtil.EnsureDirectory(StorageDirectory);
                List<string> lines = new List<string>();
                lines.Add("# SwfToExe settings");
                lines.Add("language=" + (Language ?? ""));
                lines.Add("theme=" + (Theme ?? "system"));
                lines.Add("outputdir=" + (OutputDir ?? ""));
                lines.Add("kernelpath=" + (KernelPath ?? ""));
                lines.Add("recursive=" + (Recursive ? "1" : "0"));
                lines.Add("overwrite=" + (Overwrite ?? "auto"));
                lines.Add("lastinputdir=" + (LastInputDir ?? ""));
                File.WriteAllLines(PathUtil.Extended(StorageFile), lines.ToArray(), TextFile.Utf8);
            }
            catch
            {
                // 设置无法保存不影响转换
            }
        }
    }
}
