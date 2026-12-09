using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace SwfToExe.Core
{
    public sealed class KernelInfo
    {
        public string Path;
        public string FileName;
        public string Product;
        public string Version;
        public long Size;
        public bool HasTrailerMarker;

        public string ShortVersion
        {
            get
            {
                if (!string.IsNullOrEmpty(Version))
                {
                    string[] parts = Version.Split(new char[] { ',', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                        return parts[0] + "." + parts[1];
                }
                return Version ?? "";
            }
        }

        public string DisplayName
        {
            get
            {
                string name = string.IsNullOrEmpty(Product) ? "Flash Player" : Product;
                if (name.IndexOf("Shockwave", StringComparison.OrdinalIgnoreCase) >= 0)
                    name = "Flash Player";
                string ver = ShortVersion;
                string text = string.IsNullOrEmpty(ver) ? name : name + " " + ver;
                return text + " · " + FileName;
            }
        }
    }

    public static class KernelCatalog
    {
        public static List<KernelInfo> Discover(string appDirectory)
        {
            List<KernelInfo> result = new List<KernelInfo>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string[] candidates = new string[]
            {
                PathUtil.Combine(PathUtil.Combine(appDirectory, "kernels"), "flash-32.0-sa.exe"),
                PathUtil.Combine(PathUtil.Combine(appDirectory, "kernels"), "flash-11.4-sa.exe"),
                PathUtil.Combine(PathUtil.Combine(appDirectory, "Lib"), "flashplayer_sa.exe"),
                PathUtil.Combine(PathUtil.Combine(appDirectory, "Lib"), "SA.exe"),
                PathUtil.Combine(appDirectory, "flashplayer_sa.exe"),
                PathUtil.Combine(appDirectory, "SA.exe")
            };

            foreach (string path in candidates)
            {
                if (!PathUtil.FileExists(path)) continue;
                if (seen.Contains(path)) continue;
                seen.Add(path);
                try { result.Add(Inspect(path)); }
                catch (AppError) { }
            }
            return result;
        }

        public static KernelInfo Inspect(string path)
        {
            if (!PathUtil.FileExists(path))
                throw new AppError("err.stubMissing", path);

            try
            {
                KernelInfo info = new KernelInfo();
                info.Path = path;
                info.FileName = PathUtil.FileNameOf(path);
                using (FileStream fs = new FileStream(PathUtil.Extended(path), FileMode.Open, FileAccess.Read, FileShare.Read))
                    info.Size = fs.Length;

                FileVersionInfo vi = FileVersionInfo.GetVersionInfo(PathUtil.Extended(path));
                info.Product = vi.ProductName;
                info.Version = vi.FileVersion;
                info.HasTrailerMarker = HasProjectorMarker(path);
                return info;
            }
            catch (AppError)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new AppError("err.stubInvalid", ex, path);
            }
        }

        // 真正的 Flash 独立播放器体内含内嵌影片支持代码，以此判断内核是否可用
        public static bool HasProjectorMarker(string path)
        {
            byte[] marker = new byte[] { 0x56, 0x34, 0x12, 0xFA };
            try
            {
                using (FileStream fs = new FileStream(PathUtil.Extended(path), FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] buffer = new byte[1024 * 1024];
                    int carry = 0;
                    while (true)
                    {
                        int read = fs.Read(buffer, carry, buffer.Length - carry);
                        if (read <= 0) break;
                        int count = carry + read;
                        for (int i = 0; i <= count - 4; i++)
                        {
                            if (buffer[i] == marker[0] && buffer[i + 1] == marker[1] &&
                                buffer[i + 2] == marker[2] && buffer[i + 3] == marker[3])
                                return true;
                        }
                        if (count >= 3)
                        {
                            buffer[0] = buffer[count - 3];
                            buffer[1] = buffer[count - 2];
                            buffer[2] = buffer[count - 1];
                            carry = 3;
                        }
                        else
                        {
                            carry = count;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }
    }
}
