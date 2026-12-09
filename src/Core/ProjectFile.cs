using System;
using System.Collections.Generic;
using System.IO;

namespace SwfToExe.Core
{
    public sealed class ProjectData
    {
        public string OutputDir = "";
        public string KernelPath = "";
        public string Language = "";
        public List<string> Files = new List<string>();
    }

    public static class ProjectFile
    {
        public const string Extension = ".swf2exe";
        private const string Header = "# SwfToExe project v1";

        public static void Save(string path, ProjectData data)
        {
            try
            {
                PathUtil.EnsureDirectory(PathUtil.DirectoryOf(path));
                List<string> lines = new List<string>();
                lines.Add(Header);
                lines.Add("language=" + (data.Language ?? ""));
                lines.Add("output=" + (data.OutputDir ?? ""));
                lines.Add("kernel=" + (data.KernelPath ?? ""));
                lines.Add("[files]");
                lines.AddRange(data.Files);
                File.WriteAllLines(PathUtil.Extended(path), lines.ToArray(), TextFile.Utf8);
            }
            catch (Exception ex)
            {
                throw new AppError("project.saveFailed", ex, path);
            }
        }

        public static ProjectData Load(string path)
        {
            if (!PathUtil.FileExists(path))
                throw new AppError("err.fileMissing", path);

            try
            {
                ProjectData data = new ProjectData();
                bool inFiles = false;
                foreach (string raw in File.ReadAllLines(PathUtil.Extended(path), TextFile.Utf8))
                {
                    string line = raw.TrimEnd('\r');
                    if (!inFiles && line.Trim().Length == 0) continue;
                    if (!inFiles && line.StartsWith("#", StringComparison.Ordinal)) continue;
                    if (!inFiles && line.Trim().Equals("[files]", StringComparison.OrdinalIgnoreCase))
                    {
                        inFiles = true;
                        continue;
                    }
                    if (!inFiles && line.StartsWith("language=", StringComparison.OrdinalIgnoreCase))
                    {
                        data.Language = line.Substring("language=".Length).Trim();
                        continue;
                    }
                    if (!inFiles && line.StartsWith("output=", StringComparison.OrdinalIgnoreCase))
                    {
                        data.OutputDir = line.Substring("output=".Length).Trim();
                        continue;
                    }
                    if (!inFiles && line.StartsWith("kernel=", StringComparison.OrdinalIgnoreCase))
                    {
                        data.KernelPath = line.Substring("kernel=".Length).Trim();
                        continue;
                    }
                    if (inFiles)
                    {
                        string file = line.Trim();
                        if (file.Length > 0) data.Files.Add(file);
                    }
                }
                return data;
            }
            catch (AppError)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new AppError("project.loadFailed", ex, path);
            }
        }
    }
}
