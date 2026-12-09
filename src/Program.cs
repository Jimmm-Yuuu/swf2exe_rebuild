using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using SwfToExe.Core;
using SwfToExe.Native;
using SwfToExe.Ui;

namespace SwfToExe
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // .NET Framework 4.8 默认拒绝 \\?\ 前缀，长路径需要显式打开
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);
            AppContext.SetSwitch("Switch.System.IO.BlockLongPaths", false);

            Settings settings = Settings.Load();
            UiMetrics.Init();
            L.Set(settings.Language);
            Theme.Apply(MainForm.ResolveThemeMode(settings));

            if (args.Length > 0)
            {
                int code = Cli.Run(args, settings);
                if (code >= 0) return code;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e) { LogCrash(e.Exception); };
            try
            {
                Application.Run(new MainForm(settings));
            }
            catch (Exception ex)
            {
                LogCrash(ex);
                throw;
            }
            return 0;
        }

        private static void LogCrash(Exception ex)
        {
            try
            {
                System.IO.Directory.CreateDirectory(Settings.StorageDirectory);
                System.IO.File.AppendAllText(System.IO.Path.Combine(Settings.StorageDirectory, "crash.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine + ex + Environment.NewLine + Environment.NewLine);
            }
            catch (Exception)
            {
            }
        }
    }

    // 无界面模式：SwfToExe.exe --out <目录> [--stub <播放器>] [--recursive] <swf|文件夹>...
    internal static class Cli
    {
        public static int Run(string[] args, Settings settings)
        {
            List<string> inputs = new List<string>();
            string outputDir = settings.OutputDir;
            string kernelPath = settings.KernelPath;
            bool recursive = settings.Recursive;

            if (args.Length > 0 && IsHelp(args[0]))
            {
                Win32.AttachParentConsole();
                PrintUsage();
                return 0;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg.Equals("--out", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length) return UsageError("--out 缺少目录参数");
                    outputDir = args[++i];
                    continue;
                }
                if (arg.Equals("--stub", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length) return UsageError("--stub 缺少播放器路径");
                    kernelPath = args[++i];
                    continue;
                }
                if (arg.Equals("--recursive", StringComparison.OrdinalIgnoreCase))
                {
                    recursive = true;
                    continue;
                }
                if (arg.StartsWith("-", StringComparison.Ordinal)) return UsageError("未知选项：" + arg);
                inputs.Add(arg);
            }

            if (inputs.Count == 0)
            {
                if (args.Length == 0) return -1;
                return UsageError("没有指定 SWF 文件或文件夹");
            }

            Win32.AttachParentConsole();
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (string.IsNullOrEmpty(outputDir)) outputDir = PathUtil.Combine(baseDir, "Output");
            if (string.IsNullOrEmpty(kernelPath))
            {
                List<KernelInfo> kernels = KernelCatalog.Discover(baseDir);
                if (kernels.Count == 0)
                {
                    Console.Error.WriteLine(L.T("msg.kernelMissing"));
                    return 2;
                }
                kernelPath = kernels[0].Path;
            }

            CollectResult collected = FileDropCollector.Collect(inputs, recursive);
            if (collected.Files.Count == 0)
            {
                Console.Error.WriteLine(L.T("msg.noFiles"));
                return 2;
            }

            int failed = 0;
            foreach (string file in collected.Files)
            {
                string target = Converter.DefaultTarget(file, outputDir);
                if (PathUtil.FileExists(target)) target = Naming.NextAvailable(target);
                try
                {
                    Converter.ConvertFile(file, kernelPath, target, null, CancellationToken.None);
                    Console.Out.WriteLine("OK   " + target);
                }
                catch (AppError error)
                {
                    failed++;
                    Console.Error.WriteLine("FAIL " + file + ": " + L.F(error.Key, error.Args));
                }
            }

            Console.Out.WriteLine("Done: " + (collected.Files.Count - failed) + " OK, " + failed + " failed.");
            return failed == 0 ? 0 : 1;
        }

        private static bool IsHelp(string arg)
        {
            return arg == "-h" || arg == "--help" || arg == "/?" || arg == "-?";
        }

        private static int UsageError(string message)
        {
            Win32.AttachParentConsole();
            Console.Error.WriteLine(message);
            PrintUsage();
            return 1;
        }

        private static void PrintUsage()
        {
            Console.Out.WriteLine("SwfToExe 1.0 - 把 SWF 打包成独立 EXE");
            Console.Out.WriteLine("用法：");
            Console.Out.WriteLine("  swf2exe_rebuild.exe                       打开图形界面");
            Console.Out.WriteLine("  swf2exe_rebuild.exe [选项] <文件或文件夹>...");
            Console.Out.WriteLine("选项：");
            Console.Out.WriteLine("  --out <目录>     输出目录，默认 <程序目录>\\Output");
            Console.Out.WriteLine("  --stub <exe>     播放器内核，默认 kernels\\flash-32.0-sa.exe");
            Console.Out.WriteLine("  --recursive      递归处理文件夹中的 SWF");
            Console.Out.WriteLine("  -h, --help       显示本帮助");
            Console.Out.WriteLine("同名输出文件存在时自动编号，不覆盖。");
        }
    }
}
