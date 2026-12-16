using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using SwfToExe;
using SwfToExe.Core;
using SwfToExe.Ui;

internal static class UiFlow
{
    private const string ExpectedHash = "D3870261A026889E2823901DDDE90981DC527074DFBCB418E199FFB3FBBE33D1";
    private static int _failures;

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    [STAThread]
    private static int Main()
    {
        AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);
        AppContext.SetSwitch("Switch.System.IO.BlockLongPaths", false);
        try
        {
            Run();
        }
        catch (Exception ex)
        {
            Console.WriteLine("FATAL " + ex);
            _failures++;
        }
        Console.WriteLine(_failures == 0 ? "ALL FLOW TESTS PASSED" : _failures + " FAILURE(S)");
        return _failures == 0 ? 0 : 1;
    }

    private static void Run()
    {
        string root = Path.Combine(Path.GetDirectoryName(typeof(UiFlow).Assembly.Location), "flow");
        if (Directory.Exists(root)) DeleteTree(root);
        Directory.CreateDirectory(root);
        string gameDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
        string swf = Path.Combine(root, "中文 空格.swf");
        File.Copy(Path.Combine(gameDir, "FileEG.swf"), swf);
        File.SetAttributes(swf, FileAttributes.Normal);
        string outputDir = Path.Combine(root, "输出 目录");
        Directory.CreateDirectory(outputDir);
        Settings.StorageDirectory = Path.Combine(root, "appdata");

        Application.EnableVisualStyles();
        Settings settings = new Settings();
        settings.OutputDir = outputDir;
        settings.KernelPath = Path.Combine(gameDir, "Lib", "SA.exe");
        settings.Overwrite = "overwrite";
        settings.Language = "zh-CN";
        L.Set(settings.Language);
        Theme.Apply(ThemeMode.Light);
        UiMetrics.Init();

        using (MainForm form = new MainForm(settings))
        {
            form.Show();
            Application.DoEvents();

            System.Windows.Forms.Timer closer = new System.Windows.Forms.Timer();
            closer.Interval = 150;
            closer.Tick += delegate
            {
                Form[] open = Application.OpenForms.Cast<Form>().ToArray();
                foreach (Form window in open)
                {
                    if (window != form && window.GetType().Name == "MessageDialog") window.Close();
                }
            };
            closer.Start();

            List<KernelInfo> kernels = (List<KernelInfo>)Field(form, "_kernels");
            Check(kernels.Count == 2, "内核下拉应只有两个内置项，实际 " + kernels.Count);
            Check(kernels[0].ShortVersion == "32.0" && kernels[1].ShortVersion == "11.4", "内置内核顺序或版本错误");
            Check(File.Exists(kernels[0].Path) && File.Exists(kernels[1].Path), "内置内核未释放到缓存目录");
            ModernSelect kernelSelect = (ModernSelect)Field(form, "_kernel");
            Check(kernelSelect.SelectedIndex == 1, "旧 Lib\\SA.exe 应迁移到内置 11.4，实际索引 " + kernelSelect.SelectedIndex);
            Check(kernelSelect.SelectedText.Contains("内置"), "内核下拉应标明内置，实际 " + kernelSelect.SelectedText);

            FileListView list = (FileListView)Field(form, "_list");
            MethodInfo addPaths = Method(form, "AddPaths");
            MethodInfo convert = Method(form, "ConvertIndexes");
            addPaths.Invoke(form, new object[] { new string[] { swf }, false });
            Application.DoEvents();
            Check(list.Count == 1, "拖入一个文件后列表应有一条记录，实际 " + list.Count);
            Check(list[0].FileName == "中文 空格.swf", "列表应显示中文文件名，实际 " + list[0].FileName);

            addPaths.Invoke(form, new object[] { new string[] { swf, Path.Combine(root, "不存在.swf") }, false });
            Application.DoEvents();
            Check(list.Count == 1, "重复文件应去重，列表仍为 1 条，实际 " + list.Count);

            convert.Invoke(form, new object[] { null });
            Check(PumpUntil(delegate { return !(bool)Field(form, "_running") && File.Exists(Path.Combine(outputDir, "中文 空格.exe")); }, 30000),
                "首次转换未在 30 秒内完成");
            Check(list[0].State == ItemState.Done, "转换后行状态应为 Done，实际 " + list[0].State);
            Check(Hash(Path.Combine(outputDir, "中文 空格.exe")) == ExpectedHash, "输出文件哈希与旧版不一致");

            ModernSelect overwrite = (ModernSelect)Field(form, "_overwrite");
            overwrite.SelectedIndex = 0;
            convert.Invoke(form, new object[] { null });
            Check(PumpUntil(delegate { return File.Exists(Path.Combine(outputDir, "中文 空格 (2).exe")); }, 30000),
                "同名自动编号未生成第二条输出");
            Check(Hash(Path.Combine(outputDir, "中文 空格 (2).exe")) == ExpectedHash, "自动编号输出哈希不一致");

            string before = form.Text;
            L.Set("en-US");
            Method(form, "ApplyLanguage").Invoke(form, null);
            Application.DoEvents();
            Check(L.Current == "en-US", "语言未切换");
            Check(overwrite.ItemCount == 4 && overwrite.SelectedText.Length > 0, "语言切换后下拉框应保留 4 项");
            Check(list.Count == 1, "语言切换不应清空列表");
            L.Set("zh-CN");
            Method(form, "ApplyLanguage").Invoke(form, null);
            Application.DoEvents();
            Check(form.Text.Length > 0, "语言切换后标题不应为空");

            closer.Stop();
            closer.Dispose();

            string shot = Path.Combine(Path.GetDirectoryName(typeof(UiFlow).Assembly.Location), "flow-window.png");
            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                IntPtr hdc = graphics.GetHdc();
                PrintWindow(form.Handle, hdc, 2);
                graphics.ReleaseHdc(hdc);
                bitmap.Save(shot);
            }
            form.Close();
        }
        if (_failures == 0) DeleteTree(root);
    }

    private static void DeleteTree(string path)
    {
        foreach (string file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(path, true);
    }

    private static bool PumpUntil(Func<bool> condition, int timeout)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < timeout)
        {
            Application.DoEvents();
            if (condition()) return true;
            Thread.Sleep(30);
        }
        return condition();
    }

    private static object Field(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) throw new InvalidOperationException("找不到字段 " + name);
        return field.GetValue(target);
    }

    private static MethodInfo Method(object target, string name)
    {
        MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null) throw new InvalidOperationException("找不到方法 " + name);
        return method;
    }

    private static string Hash(string path)
    {
        using (SHA256 sha = SHA256.Create())
        using (FileStream stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            Console.WriteLine("PASS " + message);
            return;
        }
        Console.WriteLine("FAIL " + message);
        _failures++;
    }
}
