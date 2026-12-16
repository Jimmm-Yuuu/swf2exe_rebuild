using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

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
        private sealed class BuiltInKernel
        {
            public readonly string ResourceName;
            public readonly string FileName;
            public readonly string Version;
            public readonly long Size;
            public readonly string Sha256;

            public BuiltInKernel(string resourceName, string fileName, string version, long size, string sha256)
            {
                ResourceName = resourceName;
                FileName = fileName;
                Version = version;
                Size = size;
                Sha256 = sha256;
            }
        }

        // 发射时由 build.cmd 以 /resource 嵌入，顺序即下拉框顺序
        private static readonly BuiltInKernel[] BuiltIns = new BuiltInKernel[]
        {
            new BuiltInKernel("kernels.flash-32.0-sa.exe", "flash-32.0-sa.exe", "32,0,0,363", 15469112,
                "5ACBC0793EE17356A5851C7E285B941544FAC53CF6ECD1404412D0648B1D49D8"),
            new BuiltInKernel("kernels.flash-11.4-sa.exe", "flash-11.4-sa.exe", "11,4,402,278", 8872368,
                "B277D396B95267ACFDEC357BACD53B696D73D1155745B022464F631C14DE5FCC")
        };

        public static List<KernelInfo> BuiltIn()
        {
            List<KernelInfo> result = new List<KernelInfo>();
            foreach (BuiltInKernel definition in BuiltIns)
            {
                KernelInfo info = new KernelInfo();
                info.Path = EnsureExtracted(definition);
                info.FileName = definition.FileName;
                info.Product = "Shockwave Flash";
                info.Version = definition.Version;
                info.Size = definition.Size;
                info.HasTrailerMarker = true;
                result.Add(info);
            }
            return result;
        }

        // 按路径、文件名或旧版文件名找到对应的内置内核
        public static int IndexOf(List<KernelInfo> kernels, string savedPath)
        {
            if (kernels == null || kernels.Count == 0 || string.IsNullOrEmpty(savedPath)) return -1;
            string cleaned = PathUtil.Clean(savedPath);
            for (int i = 0; i < kernels.Count; i++)
            {
                if (string.Equals(kernels[i].Path, cleaned, StringComparison.OrdinalIgnoreCase)) return i;
            }

            string fileName = PathUtil.FileNameOf(cleaned);
            for (int i = 0; i < kernels.Count; i++)
            {
                if (string.Equals(kernels[i].FileName, fileName, StringComparison.OrdinalIgnoreCase)) return i;
            }

            string prefer = null;
            if (string.Equals(fileName, "flashplayer_sa.exe", StringComparison.OrdinalIgnoreCase)) prefer = "32.0";
            else if (string.Equals(fileName, "SA.exe", StringComparison.OrdinalIgnoreCase)) prefer = "11.4";
            if (prefer != null)
            {
                for (int i = 0; i < kernels.Count; i++)
                {
                    if (string.Equals(kernels[i].ShortVersion, prefer, StringComparison.Ordinal)) return i;
                }
            }
            return -1;
        }

        private static string EnsureExtracted(BuiltInKernel definition)
        {
            string directory = PathUtil.Combine(Settings.StorageDirectory, "kernels");
            string target = PathUtil.Combine(directory, definition.FileName);
            if (IsValid(target, definition)) return target;

            try
            {
                if (!PathUtil.DirExists(directory)) Directory.CreateDirectory(PathUtil.Extended(directory));
            }
            catch (Exception ex)
            {
                throw new AppError("err.kernelExtract", ex, target);
            }

            string resourceName = definition.ResourceName;
            Stream resource = typeof(KernelCatalog).Assembly.GetManifestResourceStream(resourceName);
            if (resource == null)
                throw new AppError("err.kernelBuiltInMissing", definition.FileName);

            string temp = target + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                using (resource)
                using (FileStream output = new FileStream(PathUtil.Extended(temp), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024, FileOptions.SequentialScan))
                {
                    byte[] buffer = new byte[1024 * 1024];
                    while (true)
                    {
                        int read = resource.Read(buffer, 0, buffer.Length);
                        if (read <= 0) break;
                        output.Write(buffer, 0, read);
                    }
                    output.Flush(true);
                }

                if (!IsValid(temp, definition))
                    throw new AppError("err.kernelBuiltInInvalid", definition.FileName);

                try
                {
                    if (PathUtil.FileExists(target))
                        File.Replace(PathUtil.Extended(temp), PathUtil.Extended(target), null, true);
                    else
                        File.Move(PathUtil.Extended(temp), PathUtil.Extended(target));
                }
                catch (Exception)
                {
                    // 另一个实例可能刚写入同一份缓存；有效就直接使用
                    if (!IsValid(target, definition)) throw;
                }
                return target;
            }
            catch (AppError)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new AppError("err.kernelExtract", ex, target);
            }
            finally
            {
                try
                {
                    if (PathUtil.FileExists(temp)) File.Delete(PathUtil.Extended(temp));
                }
                catch
                {
                    // 临时文件清理失败不覆盖原始错误
                }
            }
        }

        private static bool IsValid(string path, BuiltInKernel definition)
        {
            try
            {
                if (!PathUtil.FileExists(path)) return false;
                using (FileStream fs = new FileStream(PathUtil.Extended(path), FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Length != definition.Size) return false;
                }
                using (SHA256 sha = SHA256.Create())
                using (FileStream fs = new FileStream(PathUtil.Extended(path), FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    string hash = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
                    return string.Equals(hash, definition.Sha256, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
