using System;
using System.Collections.Generic;
using System.Globalization;

namespace SwfToExe
{
    // 三语字符串表；新增语言只需在 T() 里加一列
    public static class L
    {
        public static readonly string[] Codes = new string[] { "zh-CN", "zh-TW", "en-US" };

        private static readonly Dictionary<string, string>[] Maps =
            new Dictionary<string, string>[] { new Dictionary<string, string>(), new Dictionary<string, string>(), new Dictionary<string, string>() };

        private static string _current = "zh-CN";

        static L()
        {
            Build();
        }

        public static string Current
        {
            get { return _current; }
        }

        public static bool IsChinese
        {
            get { return _current != "en-US"; }
        }

        public static void Set(string code)
        {
            if (string.IsNullOrEmpty(code)) return;
            foreach (string c in Codes)
            {
                if (string.Equals(c, code, StringComparison.OrdinalIgnoreCase))
                {
                    _current = c;
                    return;
                }
            }
        }

        public static int IndexOf(string code)
        {
            for (int i = 0; i < Codes.Length; i++)
                if (string.Equals(Codes[i], code, StringComparison.OrdinalIgnoreCase)) return i;
            return 0;
        }

        public static string T(string key)
        {
            string text;
            if (Maps[IndexOf(_current)].TryGetValue(key, out text)) return text;
            if (Maps[2].TryGetValue(key, out text)) return text;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, T(key), args);
        }

        private static void T(string key, string zhCN, string zhTW, string en)
        {
            Maps[0][key] = zhCN;
            Maps[1][key] = zhTW;
            Maps[2][key] = en;
        }

        public static string LanguageDisplay(string code)
        {
            if (code == "zh-TW") return "繁體中文";
            if (code == "en-US") return "English";
            return "简体中文";
        }

        private static void Build()
        {
            T("app.title", "SWF 转 EXE 转换器", "SWF 轉 EXE 轉換器", "SWF to EXE Converter");
            T("app.subtitle", "把 Flash ( swf ) 打包成可独立运行的程序 ( exe )", "把 Flash ( swf ) 打包成可獨立執行的程式 ( exe )", "Pack a Flash (swf) into a standalone program (exe)");

            T("btn.addFiles", "添加文件", "加入檔案", "Add files");
            T("btn.addFolder", "添加文件夹", "加入資料夾", "Add folder");
            T("btn.openProject", "打开项目", "開啟專案", "Open project");
            T("btn.saveProject", "保存项目", "儲存專案", "Save project");
            T("btn.clear", "清空列表", "清空清單", "Clear list");
            T("btn.convert", "开始转换", "開始轉換", "Convert");
            T("btn.cancel", "取消", "取消", "Cancel");
            T("btn.browse", "浏览…", "瀏覽…", "Browse…");
            T("btn.openOutput", "打开", "開啟", "Open");
            T("btn.close", "关闭", "關閉", "Close");
            T("btn.ok", "确定", "確定", "OK");
            T("btn.overwrite", "覆盖", "覆寫", "Overwrite");
            T("btn.skip", "跳过", "略過", "Skip");
            T("btn.autoRename", "自动编号", "自動編號", "Auto rename");
            T("btn.applyAll", "应用到全部", "套用到全部", "Apply to all");
            T("btn.chooseKernel", "选择…", "選擇…", "Choose…");
            T("btn.retry", "重试", "重試", "Retry");

            T("list.name", "文件", "檔案", "File");
            T("list.size", "大小", "大小", "Size");
            T("list.status", "状态", "狀態", "Status");

            T("empty.title", "把 SWF 拖到这里", "將 SWF 拖到此處", "Drop SWF files here");
            T("empty.hint", "或者点击「添加文件」，支持多选与整个文件夹", "或點擊「加入檔案」，支援多選與整個資料夾", "or click “Add files” — multi-select and folders supported");
            T("empty.formats", "支持 .swf（FWS / CWS / ZWS）", "支援 .swf（FWS / CWS / ZWS）", "Supports .swf (FWS / CWS / ZWS)");

            T("label.output", "输出目录", "輸出目錄", "Output folder");
            T("label.kernel", "播放器内核", "播放器核心", "Player kernel");
            T("label.recursive", "包含子文件夹", "包含子資料夾", "Include subfolders");
            T("label.overwrite", "同名文件", "同名檔案", "Name conflicts");
            T("label.language", "语言", "語言", "Language");

            T("overwrite.ask", "每次询问", "每次詢問", "Ask every time");
            T("overwrite.overwrite", "直接覆盖", "直接覆寫", "Overwrite");
            T("overwrite.skip", "跳过", "略過", "Skip");
            T("overwrite.auto", "自动编号", "自動編號", "Auto rename");

            T("theme.tooltip", "切换深色 / 浅色（Ctrl+T）", "切換深色 / 淺色（Ctrl+T）", "Toggle dark / light (Ctrl+T)");
            T("theme.light", "浅色模式", "淺色模式", "Light mode");
            T("theme.dark", "深色模式", "深色模式", "Dark mode");
            T("row.source", "源", "來源", "From");
            T("row.target", "目标", "目標", "To");
            T("row.path", "源 {0} → 目标 {1}", "來源 {0} → 目標 {1}", "from {0} → to {1}");
            T("lang.tooltip", "界面语言", "介面語言", "Interface language");
            T("about.tooltip", "关于", "關於", "About");
            T("tip.addFolder", "选择文件夹，列出其中的 SWF 文件", "選擇資料夾，列出其中的 SWF 檔案", "Pick a folder and list the SWF files inside");
            T("tip.openProject", "打开之前保存的转换列表与设置", "開啟之前儲存的轉換清單與設定", "Open a saved file list and settings");
            T("tip.saveProject", "把当前文件列表、输出目录与内核保存为工程", "把目前檔案清單、輸出目錄與核心儲存為專案", "Save the current file list, output folder and kernel as a project");
            T("tip.clear", "从列表移除全部文件（不删除硬盘上的文件）", "從清單移除全部檔案（不刪除硬碟上的檔案）", "Remove every file from the list (nothing is deleted from disk)");
            T("tip.convert", "按当前列表逐个生成 EXE（F5）", "依目前清單逐個產生 EXE（F5）", "Build one EXE per file in the list (F5)");
            T("tip.recursive", "添加文件夹或拖入文件夹时包含子文件夹", "加入資料夾或拖入資料夾時包含子資料夾", "Include subfolders when adding a folder");
            T("tip.overwrite", "目标文件已存在时的处理方式", "目標檔案已存在時的處理方式", "What to do when the target file exists");
            T("tip.kernel", "打包使用的 Flash 播放器，不同内核对影片的兼容性不同", "封裝使用的 Flash 播放器，不同核心對影片的相容性不同", "Flash player used for packaging; kernels differ in compatibility");

            T("status.ready", "就绪", "就緒", "Ready");
            T("status.items", "{0} 个文件 · {1}", "{0} 個檔案 · {1}", "{0} files · {1}");
            T("status.summary", "共 {0} 个文件 · {1} · 待转换 {2}", "共 {0} 個檔案 · {1} · 待轉換 {2}", "{0} files · {1} · {2} waiting");
            T("status.pending", "{0} 个待处理", "{0} 個待處理", "{0} pending");
            T("status.allDone", "全部完成", "全部完成", "All done");
            T("status.selected", "已选 {0} 个", "已選 {0} 個", "{0} selected");
            T("status.skipped", "已跳过 {0} 个", "已略過 {0} 個", "{0} skipped");
            T("status.kernel", "播放器内核：{0}", "播放器核心：{0}", "Player kernel: {0}");
            T("status.clipboardBusy", "剪贴板正被其他程序占用，请稍后重试。", "剪貼簿正被其他程式占用，請稍後重試。", "The clipboard is busy. Try again in a moment.");
            T("status.converting", "正在转换 {0}/{1}", "正在轉換 {0}/{1}", "Converting {0}/{1}");
            T("status.done", "已完成 {0} 个", "已完成 {0} 個", "Converted {0}");
            T("status.doneErrors", "完成 {0} 个，失败 {1} 个", "完成 {0} 個，失敗 {1} 個", "Converted {0}, failed {1}");
            T("status.cancelled", "已取消", "已取消", "Cancelled");
            T("status.dropHint", "松开鼠标即可添加", "放開滑鼠即可加入", "Release to add files");

            T("state.waiting", "等待", "等待", "Waiting");
            T("state.converting", "转换中", "轉換中", "Converting");
            T("state.done", "完成", "完成", "Done");
            T("state.failed", "失败", "失敗", "Failed");
            T("state.skipped", "已跳过", "已略過", "Skipped");
            T("state.cancelled", "已取消", "已取消", "Cancelled");

            T("dialog.error", "错误", "錯誤", "Error");
            T("dialog.info", "提示", "提示", "Notice");
            T("dialog.confirm", "确认", "確認", "Confirm");
            T("dialog.overwriteTitle", "文件已存在", "檔案已存在", "File already exists");
            T("dialog.overwriteMessage", "目标文件已存在：\n{0}\n\n要如何处理？", "目標檔案已存在：\n{0}\n\n要如何處理？", "The target file already exists:\n{0}\n\nHow do you want to continue?");

            T("msg.noFiles", "请先添加 SWF 文件。", "請先加入 SWF 檔案。", "Add at least one SWF file first.");
            T("msg.folderNoRecursive", "文件夹本身没有 SWF。勾选「包含子文件夹」可递归查找子文件夹里的影片。", "資料夾本身沒有 SWF。勾選「包含子資料夾」可遞迴尋找子資料夾裡的影片。", "No SWF in that folder. Enable “Include subfolders” to search inside its subfolders.");
            T("msg.done", "转换完成：成功 {0} 个，失败 {1} 个。", "轉換完成：成功 {0} 個，失敗 {1} 個。", "Conversion finished: {0} succeeded, {1} failed.");
            T("msg.doneOpen", "是否打开输出目录？", "是否開啟輸出目錄？", "Open the output folder?");
            T("msg.ignored", "已忽略 {0} 个非 SWF 文件。", "已忽略 {0} 個非 SWF 檔案。", "Ignored {0} non-SWF file(s).");
            T("msg.missing", "有 {0} 个路径不存在，已忽略。", "有 {0} 個路徑不存在，已忽略。", "{0} path(s) no longer exist and were ignored.");
            T("msg.failedItem", "{0}：{1}", "{0}：{1}", "{0}: {1}");
            T("msg.kernelMissing", "未找到播放器内核。请把播放器放在程序目录的 Lib 文件夹，或手动选择。", "找不到播放器核心。請把播放器放在程式目錄的 Lib 資料夾，或手動選擇。", "Player kernel not found. Put a player into the Lib folder next to this app, or choose one manually.");
            T("msg.kernelNoSupport", "该文件可能不是 Flash 独立播放器（未找到内嵌 SWF 标记），生成结果可能无法播放。仍要使用吗？", "該檔案可能不是 Flash 獨立播放器（找不到內嵌 SWF 標記），產生結果可能無法播放。仍要使用嗎？", "This file may not be a Flash standalone player (embedded-SWF marker not found). The result may not play. Use it anyway?");
            T("msg.notSwf", "所选文件不是 SWF，已忽略。", "所選檔案不是 SWF，已忽略。", "The selected file is not a SWF and was ignored.");
            T("msg.outputMissing", "请先选择输出目录。", "請先選擇輸出目錄。", "Choose an output folder first.");
            T("msg.confirmClear", "清空列表中的 {0} 个文件？", "清空清單中的 {0} 個檔案？", "Remove all {0} files from the list?");
            T("msg.confirmExit", "正在转换，确定要退出吗？未完成的文件会被取消。", "正在轉換，確定要退出嗎？未完成的檔案會被取消。", "A conversion is running. Exit anyway?");

            T("about.title", "关于", "關於", "About");
            T("about.version", "版本 {0}", "版本 {0}", "Version {0}");
            T("about.formatTitle", "输出格式", "輸出格式", "Output format");
            T("about.format", "[播放器 EXE] + [SWF 原始字节] + [0xFA123456] + [SWF 长度]",
                "[播放器 EXE] + [SWF 原始位元組] + [0xFA123456] + [SWF 長度]",
                "[player EXE] + [raw SWF bytes] + [0xFA123456] + [SWF length]");
            T("about.kernelTitle", "内核区别", "核心區別", "Player kernels");
            T("about.kernel11", "8.9 MB · 2012 年发布\n适合老游戏和老式 AS3 内容，生成文件更小、启动更快。",
                "8.9 MB · 2012 年發布\n適合老遊戲與舊式 AS3 內容，產生檔案較小、啟動較快。",
                "8.9 MB · released 2012\nBest for old games and legacy AS3 content; smaller output and faster startup.");
            T("about.kernel32", "15.5 MB · 2020 年最终版\n支持较新的 AS3 API、H.264 视频和安全修复，生成文件约大 6.6 MB。",
                "15.5 MB · 2020 年最終版\n支援較新的 AS3 API、H.264 視訊與安全修正，產生檔案約大 6.6 MB。",
                "15.5 MB · 2020 final build\nSupports newer AS3 APIs, H.264 video and security fixes; output is about 6.6 MB larger.");
            T("about.kernelCustom", "选择任意 Flash 独立播放器 EXE。程序会检查文件末尾是否带 0xFA123456 标记。",
                "選擇任意 Flash 獨立播放器 EXE。程式會檢查檔案末尾是否帶 0xFA123456 標記。",
                "Pick any standalone Flash player EXE. The app checks for the 0xFA123456 trailer marker.");

            T("nav.overview", "概览", "概覽", "Overview");
            T("nav.format", "输出格式", "輸出格式", "Output");
            T("nav.kernels", "内核区别", "核心區別", "Kernels");
            T("nav.files", "文件位置", "檔案位置", "Files");
            T("nav.keys", "快捷键", "快速鍵", "Shortcuts");
            T("nav.about", "关于本项目", "關於本專案", "About this project");

            T("about.overviewLead", "把 SWF 影片和 Flash 播放器拼成一个双击即可运行的 EXE，不需要安装 Flash Player。",
                "把 SWF 影片和 Flash 播放器拼成一個雙擊即可執行的 EXE，不需要安裝 Flash Player。",
                "Combines a SWF movie and a Flash player into one EXE you can double-click — no Flash Player installation needed.");
            T("about.overviewBody", "SWF 原样嵌入，播放器不做修改，生成结果与旧版工具逐字节一致。",
                "SWF 原樣嵌入，播放器不做修改，產生結果與舊版工具逐位元組一致。",
                "The SWF is embedded as-is and the player is untouched, so the output is byte-identical to the legacy tool.");
            T("about.overviewBullets", "• 拖入文件或文件夹即可批量添加\n• 自动编号，默认不覆盖已有文件\n• 支持中文路径和超过 260 字符的长路径",
                "• 拖入檔案或資料夾即可批量加入\n• 自動編號，預設不覆寫既有檔案\n• 支援中文路徑和超過 260 字元的長路徑",
                "• Drop files or folders to add in bulk\n• Auto-renaming keeps existing files safe\n• Chinese paths and paths over 260 characters supported");
            T("about.overviewKernel", "内置 11.4 和 32.0 两种播放器。内核决定兼容性和生成文件大小，详见「内核区别」。",
                "內建 11.4 和 32.0 兩種播放器。核心決定相容性和產生檔案大小，詳見「核心區別」。",
                "Ships with players 11.4 and 32.0. The kernel affects compatibility and output size — see Kernels.");
            T("about.formatHow", "播放器启动时读取末尾 8 个字节：先校验 0xFA123456，再按长度定位前面的 SWF 并播放。",
                "播放器啟動時讀取末尾 8 個位元組：先驗證 0xFA123456，再按長度定位前面的 SWF 並播放。",
                "At startup the player reads the last 8 bytes: it checks 0xFA123456, then locates and plays the SWF that precedes it.");
            T("about.formatCompat", "生成文件可以脱离本程序和 Flash 独立运行。换播放器只需重新选择内核，SWF 不需要处理。",
                "產生檔案可以脫離本程式和 Flash 獨立執行。換播放器只需重新選擇核心，SWF 不需要處理。",
                "The result runs without this app or Flash. To change players, just pick another kernel; the SWF stays untouched.");
            T("about.kernel11Name", "Flash Player 11.4 · kernels\\flash-11.4-sa.exe", "Flash Player 11.4 · kernels\\flash-11.4-sa.exe", "Flash Player 11.4 · kernels\\flash-11.4-sa.exe");
            T("about.kernel32Name", "Flash Player 32.0 · kernels\\flash-32.0-sa.exe", "Flash Player 32.0 · kernels\\flash-32.0-sa.exe", "Flash Player 32.0 · kernels\\flash-32.0-sa.exe");
            T("about.kernelCustomName", "自定义播放器", "自訂播放器", "Custom player");
            T("about.recommend", "先用 32.0；如果影片黑屏、按钮失灵或声音异常，再换 11.4。切换内核不需要重新添加文件。",
                "先用 32.0；如果影片黑屏、按鈕失靈或聲音異常，再換 11.4。切換核心不需要重新加入檔案。",
                "Start with 32.0; if a movie shows a black screen, dead buttons or broken audio, switch to 11.4. No need to re-add files.");
            T("about.keysNote", "列表获得焦点时可用方向键移动、Shift 连选、Ctrl 多选；双击一行可在资源管理器中定位。",
                "清單取得焦點時可用方向鍵移動、Shift 連選、Ctrl 多選；雙擊一列可在檔案總管中定位。",
                "With the list focused: arrow keys move, Shift extends, Ctrl toggles. Double-click a row to reveal it in Explorer.");
            T("about.filesTitle", "文件位置", "檔案位置", "Files");
            T("about.files1", "程序：swf2exe_rebuild.exe，与 kernels、Output 位于同一目录",
                "程式：swf2exe_rebuild.exe，與 kernels、Output 位於同一目錄",
                "App: swf2exe_rebuild.exe, next to kernels and Output");
            T("about.files2", "设置：%LOCALAPPDATA%\\SwfToExe\\settings.ini", "設定：%LOCALAPPDATA%\\SwfToExe\\settings.ini", "Settings: %LOCALAPPDATA%\\SwfToExe\\settings.ini");
            T("about.files3", "输出：默认写入程序目录下的 Output 文件夹", "輸出：預設寫入程式目錄下的 Output 資料夾", "Output: the Output folder next to the app by default");
            T("about.files4", "内核：kernels\\flash-11.4-sa.exe（11.4）、kernels\\flash-32.0-sa.exe（32.0）",
                "核心：kernels\\flash-11.4-sa.exe（11.4）、kernels\\flash-32.0-sa.exe（32.0）",
                "Kernels: kernels\\flash-11.4-sa.exe (11.4), kernels\\flash-32.0-sa.exe (32.0)");
            T("about.keysTitle", "快捷键", "快速鍵", "Shortcuts");
            T("about.keys", "Ctrl+O　　添加文件\nCtrl+Shift+O　　添加文件夹\nCtrl+V　　粘贴路径或文件\nCtrl+A　　全选\nDelete　　移除所选\nF5　　开始转换\nEsc　　取消转换\nCtrl+T　　切换深色 / 浅色",
                "Ctrl+O　　加入檔案\nCtrl+Shift+O　　加入資料夾\nCtrl+V　　貼上路徑或檔案\nCtrl+A　　全選\nDelete　　移除所選\nF5　　開始轉換\nEsc　　取消轉換\nCtrl+T　　切換深色 / 淺色",
                "Ctrl+O    Add files\nCtrl+Shift+O    Add folder\nCtrl+V    Paste paths or files\nCtrl+A    Select all\nDelete    Remove selected\nF5    Convert\nEsc    Cancel conversion\nCtrl+T    Toggle light / dark");
            T("about.projectName", "swf2exe_rebuild", "swf2exe_rebuild", "swf2exe_rebuild");
            T("about.originBody", "本项目是 sWf2eXe.exe 的重写版：保留原来的输出格式和转换方式，界面、代码与交互全部重写。",
                "本專案是 sWf2eXe.exe 的重寫版：保留原來的輸出格式和轉換方式，介面、程式碼與互動全部重寫。",
                "This project is a rewrite of sWf2eXe.exe: it keeps the original output format and workflow; the UI, code and interactions are new.");
            T("about.originOrigin", "原程序：Trong SWF to EXE Converter", "原程式：Trong SWF to EXE Converter", "Original: Trong SWF to EXE Converter");
            T("about.originAuthor", "作者署名：Trong® Corporation；界面语言：越南语",
                "作者署名：Trong® Corporation；介面語言：越南語",
                "Credited to Trong® Corporation; original UI language: Vietnamese");
            T("about.originFile", "原始文件：sWf2eXe.exe；网站：wWw.Trong.Tk（已无法访问）",
                "原始檔案：sWf2eXe.exe；網站：wWw.Trong.Tk（已無法存取）",
                "Original file: sWf2eXe.exe; website: wWw.Trong.Tk (no longer reachable)");
            T("about.originCopyright", "版权：© Trong® Corporation. All rights reserved.",
                "版權：© Trong® Corporation. All rights reserved.",
                "Copyright: © Trong® Corporation. All rights reserved.");
            T("about.originNote", "原始程序的版权归其作者所有。重写版仅复用公开的文件格式和工作方式，不包含原程序的代码。",
                "原始程式的版權歸其作者所有。重寫版僅重用公開的檔案格式和工作方式，不包含原程式的程式碼。",
                "The original program remains the property of its author. This rewrite reuses only the public file format and workflow, not the original code.");
            T("about.close", "关闭", "關閉", "Close");

            T("err.stubMissing", "找不到播放器内核：{0}", "找不到播放器核心：{0}", "Player kernel not found: {0}");
            T("err.stubInvalid", "播放器内核无效：{0}", "播放器核心無效：{0}", "Invalid player kernel: {0}");
            T("err.notSwf", "不是有效的 SWF 文件：{0}", "不是有效的 SWF 檔案：{0}", "Not a valid SWF file: {0}");
            T("err.swfTooShort", "文件太小，不是有效的 SWF：{0}", "檔案太小，不是有效的 SWF：{0}", "File is too small to be a SWF: {0}");
            T("err.swfTooLarge", "SWF 超过 4 GB，无法打包：{0}", "SWF 超過 4 GB，無法封裝：{0}", "SWF exceeds 4 GB and cannot be packaged: {0}");
            T("err.targetExists", "目标文件已存在：{0}", "目標檔案已存在：{0}", "Target file already exists: {0}");
            T("err.targetLocked", "目标文件被占用，可能正在播放：{0}", "目標檔案被占用，可能正在播放：{0}", "Target file is in use (it may be playing): {0}");
            T("err.readFailed", "读取失败：{0}", "讀取失敗：{0}", "Read failed: {0}");
            T("err.writeFailed", "写入失败：{0}", "寫入失敗：{0}", "Write failed: {0}");
            T("err.outDir", "无法创建输出目录：{0}", "無法建立輸出目錄：{0}", "Cannot create the output folder: {0}");
            T("err.fileMissing", "文件不存在：{0}", "檔案不存在：{0}", "File not found: {0}");
            T("err.invalidPath", "无效的路径：{0}", "無效的路徑：{0}", "Invalid path: {0}");
            T("err.cancelled", "已取消", "已取消", "Cancelled");
            T("err.unknown", "发生未知错误", "發生未知錯誤", "An unknown error occurred");

            T("filedlg.swf", "Flash 影片 (*.swf)", "Flash 影片 (*.swf)", "Flash movies (*.swf)");
            T("filedlg.exe", "程序 (*.exe)", "程式 (*.exe)", "Programs (*.exe)");
            T("filedlg.all", "所有文件 (*.*)", "所有檔案 (*.*)", "All files (*.*)");
            T("filedlg.pickFiles", "选择 SWF 文件", "選擇 SWF 檔案", "Select SWF files");
            T("filedlg.pickFolder", "选择文件夹", "選擇資料夾", "Select a folder");
            T("filedlg.outputFolder", "选择输出目录", "選擇輸出目錄", "Select the output folder");
            T("filedlg.kernel", "选择播放器内核", "選擇播放器核心", "Select a player kernel");
            T("filedlg.projectOpen", "打开项目", "開啟專案", "Open project");
            T("filedlg.projectSave", "保存项目", "儲存專案", "Save project");
            T("filedlg.projectFilter", "SWF 转 EXE 项目 (*.swf2exe)", "SWF 轉 EXE 專案 (*.swf2exe)", "SWF to EXE project (*.swf2exe)");

            T("menu.convertSelected", "转换所选", "轉換所選", "Convert selected");
            T("menu.reveal", "在资源管理器中显示", "在檔案總管中顯示", "Show in Explorer");
            T("menu.copyPath", "复制路径", "複製路徑", "Copy path");
            T("menu.remove", "移除", "移除", "Remove");

            T("kernel.custom", "自定义…", "自訂…", "Custom…");
            T("kernel.none", "未找到播放器内核", "找不到播放器核心", "No player kernel found");
            T("kernel.item", "{0} · {1}", "{0} · {1}", "{0} · {1}");

            T("project.empty", "项目中没有可用的 SWF 文件。", "專案中沒有可用的 SWF 檔案。", "The project contains no SWF files.");
            T("project.loadFailed", "无法读取项目：{0}", "無法讀取專案：{0}", "Cannot read the project: {0}");
            T("project.saveFailed", "无法保存项目：{0}", "無法儲存專案：{0}", "Cannot save the project: {0}");
            T("project.saved", "项目已保存。", "專案已儲存。", "Project saved.");
            T("project.loaded", "项目已打开。", "專案已開啟。", "Project opened.");

            T("progress.idle", "", "", "");
            T("tooltip.path", "路径", "路徑", "Path");
            T("tooltip.remove", "移除", "移除", "Remove");
        }
    }
}
