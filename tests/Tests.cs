using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using SwfToExe.Core;

namespace SwfToExe.Tests
{
    internal static class Tests
    {
        private static string _root;
        private static string _work;
        private static int _failed;
        private static int _passed;

        private static int Main(string[] args)
        {
            try
            {
                return MainCore(args);
            }
            catch (Exception fatal)
            {
                try { Console.WriteLine("FATAL " + fatal.GetType().FullName + " | " + fatal.Message); }
                catch { Console.WriteLine("FATAL unprintable"); }
                return 2;
            }
        }

        private static int MainCore(string[] args)
        {
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);
            AppContext.SetSwitch("Switch.System.IO.BlockLongPaths", false);
            _root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
            _work = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "tests", "work"));
            if (Directory.Exists(PathUtil.Extended(_work))) DeleteTree(_work);
            Directory.CreateDirectory(_work);

            Run("FWS 字节一致", ParityFws);
            Run("CWS 字节一致", ParityCws);
            Run("中文与空格路径", ChinesePath);
            Run("非法 SWF 拒绝", InvalidSwf);
            Run("过短文件拒绝", TooShortFile);
            Run("拖拽收集与去重", DropCollector);
            Run("自动编号命名", AutoRename);
            Run("设置往返", SettingsRoundTrip);
            Run("工程文件往返", ProjectRoundTrip);
            Run("内置内核提取与去重", KernelBuiltIn);
            Run("超长路径转换", LongPath);

            Console.WriteLine();
            Console.WriteLine("passed: " + _passed + ", failed: " + _failed);
            if (_failed == 0) DeleteTree(_work);
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("FAIL  " + name + ": " + ex.Message);
                Console.WriteLine("FAIL  " + name + ": " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static string Path(params string[] parts)
        {
            string result = parts[0];
            for (int i = 1; i < parts.Length; i++) result = System.IO.Path.Combine(result, parts[i]);
            return result;
        }

        private static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(PathUtil.Extended(path)))
            {
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
            }
        }

        private static string BuiltInKernel(string shortVersion)
        {
            foreach (KernelInfo kernel in KernelCatalog.BuiltIn())
                if (kernel.ShortVersion == shortVersion) return kernel.Path;
            throw new Exception("内置内核缺少版本 " + shortVersion);
        }

        private static long ConvertSimple(string swf, string target)
        {
            return Converter.ConvertFile(swf, BuiltInKernel("11.4"), target, null, CancellationToken.None);
        }

        private static void ParityFws()
        {
            string target = Path(_work, "FileEG.exe");
            ConvertSimple(Path(_root, "FileEG.swf"), target);
            Assert(Sha256(target) == Sha256(Path(_root, "Output", "FileEG.exe")), "输出与旧工具不一致");
        }

        private static void ParityCws()
        {
            string reference = Path(_root, "Output", "aow1-enhanced-cn.exe");
            byte[] all = File.ReadAllBytes(reference);
            int stub = 8872368;
            byte[] overlay = new byte[all.Length - stub - 8];
            Array.Copy(all, stub, overlay, 0, overlay.Length);
            string swf = Path(_work, "aow-overlay.swf");
            File.WriteAllBytes(swf, overlay);

            string target = Path(_work, "aow1-enhanced-cn.exe");
            ConvertSimple(swf, target);
            Assert(Sha256(target) == Sha256(reference), "CWS 输出与旧工具不一致");
        }

        private static void ChinesePath()
        {
            string dir = Path(_work, "测试 目录");
            Directory.CreateDirectory(dir);
            string swf = Path(dir, "中文 文件.swf");
            File.Copy(Path(_root, "FileEG.swf"), swf);
            string target = Converter.DefaultTarget(swf, Path(dir, "输出 目录"));
            Assert(target.EndsWith("中文 文件.exe", StringComparison.Ordinal), "目标名错误: " + target);
            ConvertSimple(swf, target);
            Assert(Sha256(target) == Sha256(Path(_root, "Output", "FileEG.exe")), "中文路径输出不一致");
        }

        private static void InvalidSwf()
        {
            string swf = Path(_work, "not-swf.swf");
            File.WriteAllBytes(swf, Encoding.ASCII.GetBytes("this is definitely not a flash movie"));
            try
            {
                ConvertSimple(swf, Path(_work, "bad.exe"));
                throw new Exception("未拒绝非法文件");
            }
            catch (AppError ex)
            {
                Assert(ex.Key == "err.notSwf", "错误键错误: " + ex.Key);
            }
        }

        private static void TooShortFile()
        {
            string swf = Path(_work, "short.swf");
            File.WriteAllBytes(swf, new byte[] { 0x46, 0x57, 0x53, 0x0A });
            try
            {
                ConvertSimple(swf, Path(_work, "short.exe"));
                throw new Exception("未拒绝过短文件");
            }
            catch (AppError ex)
            {
                Assert(ex.Key == "err.swfTooShort", "错误键错误: " + ex.Key);
            }
        }

        private static void DropCollector()
        {
            string dir = Path(_work, "drop");
            string sub = Path(dir, "子目录");
            Directory.CreateDirectory(sub);
            File.WriteAllBytes(Path(dir, "a.swf"), new byte[8]);
            File.WriteAllBytes(Path(dir, "b.SWF"), new byte[8]);
            File.WriteAllBytes(Path(dir, "c.txt"), new byte[8]);
            File.WriteAllBytes(Path(sub, "d.swf"), new byte[8]);

            CollectResult top = FileDropCollector.Collect(new string[] { dir, Path(dir, "a.swf") }, false);
            Assert(top.Files.Count == 2, "顶层应收集 2 个，实际 " + top.Files.Count);
            Assert(top.Ignored == 0, "不应忽略文件");
            Assert(top.Files[0].EndsWith("a.swf") && top.Files[1].EndsWith("b.SWF"), "顺序或去重错误");

            CollectResult deep = FileDropCollector.Collect(new string[] { dir }, true);
            Assert(deep.Files.Count == 3, "递归应收集 3 个，实际 " + deep.Files.Count);

            CollectResult mixed = FileDropCollector.Collect(new string[] { Path(dir, "c.txt"), Path(dir, "missing.swf") }, true);
            Assert(mixed.Ignored == 1 && mixed.Missing == 1, "忽略/缺失统计错误");
        }

        private static void AutoRename()
        {
            string dir = Path(_work, "rename");
            Directory.CreateDirectory(dir);
            string first = Path(dir, "game.exe");
            File.WriteAllBytes(first, new byte[1]);
            string second = Naming.NextAvailable(first);
            Assert(second.EndsWith("game (2).exe", StringComparison.Ordinal), "自动编号结果错误: " + second);
            File.WriteAllBytes(second, new byte[1]);
            string third = Naming.NextAvailable(first);
            Assert(third.EndsWith("game (3).exe", StringComparison.Ordinal), "自动编号结果错误: " + third);
        }

        private static void SettingsRoundTrip()
        {
            string dir = Path(_work, "settings");
            Settings.StorageDirectory = dir;
            Settings original = new Settings();
            original.Language = "zh-TW";
            original.Theme = "dark";
            original.OutputDir = Path(_work, "输出 目录");
            original.KernelPath = BuiltInKernel("11.4");
            original.Recursive = true;
            original.Overwrite = "auto";
            original.LastInputDir = Path(_work, "最近 目录");
            original.Save();

            Settings loaded = Settings.Load();
            Assert(loaded.Language == "zh-TW", "language");
            Assert(loaded.Theme == "dark", "theme");
            Assert(loaded.OutputDir == original.OutputDir, "outputdir");
            Assert(loaded.KernelPath == original.KernelPath, "kernelpath");
            Assert(loaded.Recursive, "recursive");
            Assert(loaded.Overwrite == "auto", "overwrite");
            Assert(loaded.LastInputDir == original.LastInputDir, "lastinputdir");
        }

        private static void ProjectRoundTrip()
        {
            ProjectData data = new ProjectData();
            data.OutputDir = Path(_work, "工程 输出");
            data.KernelPath = BuiltInKernel("32.0");
            data.Language = "en-US";
            data.Files.Add(Path(_work, "一 个.swf"));
            data.Files.Add(Path(_work, "二 个.swf"));
            string path = Path(_work, "样例 工程.swf2exe");
            ProjectFile.Save(path, data);

            ProjectData loaded = ProjectFile.Load(path);
            Assert(loaded.OutputDir == data.OutputDir, "output");
            Assert(loaded.KernelPath == data.KernelPath, "kernel");
            Assert(loaded.Language == "en-US", "language");
            Assert(loaded.Files.Count == 2 && loaded.Files[1] == data.Files[1], "files");
        }

        private static void KernelBuiltIn()
        {
            List<KernelInfo> kernels = KernelCatalog.BuiltIn();
            Assert(kernels.Count == 2, "内置内核数量错误: " + kernels.Count);
            Assert(kernels[0].ShortVersion == "32.0", "第一个应为 32.0: " + kernels[0].ShortVersion);
            Assert(kernels[1].ShortVersion == "11.4", "第二个应为 11.4: " + kernels[1].ShortVersion);
            Assert(kernels[0].FileName == "flash-32.0-sa.exe", "32.0 文件名错误: " + kernels[0].FileName);
            Assert(kernels[1].FileName == "flash-11.4-sa.exe", "11.4 文件名错误: " + kernels[1].FileName);
            Assert(kernels[0].DisplayName.Contains("32.0"), "显示名缺少版本");
            Assert(File.Exists(kernels[0].Path) && File.Exists(kernels[1].Path), "缓存文件未释放");

            long size32 = new FileInfo(kernels[0].Path).Length;
            long size114 = new FileInfo(kernels[1].Path).Length;
            Assert(size32 == 15469112, "32.0 内核长度错误: " + size32);
            Assert(size114 == 8872368, "11.4 内核长度错误: " + size114);

            List<KernelInfo> again = KernelCatalog.BuiltIn();
            Assert(again[0].Path == kernels[0].Path && again[1].Path == kernels[1].Path, "重复调用未复用缓存路径");
            Assert(KernelCatalog.IndexOf(kernels, kernels[0].Path) == 0, "内置路径匹配错误");
            Assert(KernelCatalog.IndexOf(kernels, kernels[1].Path) == 1, "内置路径匹配错误");
            Assert(KernelCatalog.IndexOf(kernels, Path(_work, "旧的 Lib", "SA.exe")) == 1, "旧 11.4 路径未迁移");
            Assert(KernelCatalog.IndexOf(kernels, Path(_work, "旧的 Lib", "flashplayer_sa.exe")) == 0, "旧 32.0 路径未迁移");
            Assert(KernelCatalog.IndexOf(kernels, Path(_work, "不存在.exe")) == -1, "未知路径应无匹配");
            Assert(KernelCatalog.IndexOf(kernels, "") == -1, "空路径应无匹配");
        }

        private static void DeleteTree(string path)
        {
            string full = PathUtil.Extended(path);
            foreach (string file in Directory.GetFiles(full))
            {
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);
            }
            foreach (string child in Directory.GetDirectories(full)) DeleteTree(child);
            Directory.Delete(full, false);
        }

        private static void LongPath()
        {
            string dir = Path(_work, "long");
            for (int i = 0; i < 14; i++)
                dir = Path(dir, "很长的目录名称0123456789");
            Directory.CreateDirectory(PathUtil.Extended(dir));
            Assert(dir.Length > 260, "测试路径未超过 260: " + dir.Length);

            string swf = Path(dir, "长路径 影片.swf");
            File.Copy(Path(_root, "FileEG.swf"), PathUtil.Extended(swf));
            string target = Path(dir, "长路径 影片.exe");
            ConvertSimple(swf, target);
            Assert(Sha256(target) == Sha256(Path(_root, "Output", "FileEG.exe")), "长路径输出不一致");
        }
    }
}
