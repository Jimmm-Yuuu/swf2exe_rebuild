using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using SwfToExe.Core;
using SwfToExe.Native;

namespace SwfToExe.Ui
{
    public class MainForm : Form
    {
        private sealed class Job
        {
            public int Index;
            public string Source;
            public string Target;
            public long Size;
            public bool Skip;
            public string SkipReason;
        }

        private readonly Settings _settings;
        private readonly List<KernelInfo> _kernels = new List<KernelInfo>();
        private readonly HashSet<string> _paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly ToolTip _tip = new ToolTip();
        private readonly ContextMenuStrip _listMenu = new ContextMenuStrip();

        private ModernButton _addFiles;
        private ModernButton _addFolder;
        private ModernButton _clear;
        private ModernButton _convert;
        private ModernButton _cancel;
        private ModernSelect _language;
        private ModernSelect _kernel;
        private ModernSelect _overwrite;
        private ModernButton _themeButton;
        private IconButton _aboutButton;
        private IconButton _browseOutput;
        private IconButton _openOutput;
        private CardPanel _listCard;
        private CardPanel _outputCard;
        private FileListView _list;
        private EmptyState _empty;
        private TextBox _outputBox;
        private Label _outputLabel;
        private Label _overwriteLabel;
        private ModernCheckBox _recursive;
        private Label _status;
        private ModernProgressBar _progress;

        private Font _fontTitle;
        private Font _fontSubtitle;
        private Font _fontBody;
        private Font _fontSmall;
        private readonly List<Font> _retiredFonts = new List<Font>();

        private bool _running;
        private CancellationTokenSource _cts;        private bool _suppressLanguage;
        private bool _suppressKernel;
        private bool _suppressOverwrite;

        public MainForm(Settings settings)
        {
            _settings = settings ?? new Settings();
            BuildUi();
            LoadKernels();
            ApplySettingsToUi();
            ApplyLanguage();
            ApplyTheme();
            UpdateEmptyState();
            SetStatus("");
            RebuildListMenuItems();
        }

        private void BuildUi()
        {
            Text = L.T("app.title");
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(UiMetrics.S(980), UiMetrics.S(620));
            ClientSize = new Size(UiMetrics.S(1000), UiMetrics.S(700));
            BackColor = Theme.P.Background;
            ForeColor = Theme.P.Text;
            Font = UiFonts.Body;
            AutoScaleMode = AutoScaleMode.None;
            AllowDrop = true;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);

            _fontBody = UiFonts.Body;
            _fontSmall = UiFonts.Small;
            _fontTitle = UiFonts.Title;
            _fontSubtitle = UiFonts.Subtitle;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { }

            _tip.InitialDelay = 400;
            _tip.AutoPopDelay = 10000;

            _language = new ModernSelect();
            _language.Font = _fontBody;
            _language.Width = UiMetrics.S(140);
            _language.SelectedIndexChanged += OnLanguageChanged;
            Controls.Add(_language);

            _themeButton = new ModernButton();
            _themeButton.Kind = ButtonKind.Secondary;
            _themeButton.Width = UiMetrics.S(104);
            _themeButton.Height = UiMetrics.S(34);
            _themeButton.Font = _fontSmall;
            _themeButton.Click += delegate { ToggleTheme(); };
            Controls.Add(_themeButton);

            _aboutButton = new IconButton();
            _aboutButton.Glyph = "\uE946";
            _aboutButton.Width = UiMetrics.S(32);
            _aboutButton.Height = UiMetrics.S(32);
            _aboutButton.Click += delegate { ShowAbout(); };
            Controls.Add(_aboutButton);

            _addFiles = MakeButton("btn.addFiles", ButtonKind.Secondary);
            _addFiles.Click += delegate { PickFiles(); };
            _addFolder = MakeButton("btn.addFolder", ButtonKind.Secondary);
            _addFolder.Click += delegate { PickFolder(); };
            _clear = MakeButton("btn.clear", ButtonKind.Secondary);
            _clear.Click += delegate { ClearAll(); };

            _listCard = new CardPanel();
            _listCard.Radius = 10;
            Controls.Add(_listCard);

            _list = new FileListView();
            _list.SelectionChanged += delegate { UpdateStatus(); };
            _list.RevealRequested += delegate { RevealSelected(); };
            _list.RemoveRequested += delegate { RemoveSelected(); };
            _list.RowRemoveRequested += delegate(int index) { RemoveAt(index); };
            _list.ContextMenuStrip = _listMenu;
            _listCard.Controls.Add(_list);

            _empty = new EmptyState();
            _empty.AddRequested += delegate { PickFiles(); };
            _listCard.Controls.Add(_empty);

            _outputCard = new CardPanel();
            _outputCard.Radius = 10;
            Controls.Add(_outputCard);

            _outputLabel = MakeLabel("label.output");
            _outputLabel.Parent = _outputCard;

            _outputBox = new TextBox();
            _outputBox.BorderStyle = BorderStyle.None;
            _outputBox.Font = _fontBody;
            _outputBox.BackColor = Theme.P.Surface;
            _outputBox.ForeColor = Theme.P.Text;
            _outputBox.TextChanged += delegate { RefreshTargets(); };
            _outputCard.Controls.Add(_outputBox);

            _browseOutput = new IconButton();
            _browseOutput.Glyph = "\uE838";
            _browseOutput.Click += delegate { PickOutputFolder(); };
            _outputCard.Controls.Add(_browseOutput);

            _openOutput = new IconButton();
            _openOutput.Glyph = "\uE8A7";
            _openOutput.Click += delegate { OpenOutputFolder(); };
            _outputCard.Controls.Add(_openOutput);

            _kernel = new ModernSelect();
            _kernel.Font = _fontBody;
            _kernel.Width = UiMetrics.S(250);
            _kernel.SelectedIndexChanged += OnKernelChanged;
            Controls.Add(_kernel);

            _recursive = new ModernCheckBox();
            _recursive.Font = _fontBody;
            _recursive.Height = UiMetrics.S(26);
            _recursive.Width = UiMetrics.S(140);
            _recursive.CheckedChanged += delegate
            {
                _settings.Recursive = _recursive.Checked;
            };
            Controls.Add(_recursive);

            _overwriteLabel = MakeLabel("label.overwrite");
            Controls.Add(_overwriteLabel);

            _overwrite = new ModernSelect();
            _overwrite.Font = _fontBody;
            _overwrite.Width = UiMetrics.S(156);
            _overwrite.SelectedIndexChanged += delegate
            {
                if (!_suppressOverwrite) _settings.Overwrite = OverwriteSettingFromCombo();
            };
            Controls.Add(_overwrite);

            _status = new Label();
            _status.AutoSize = false;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            _status.BackColor = Color.Transparent;
            _status.ForeColor = Theme.P.TextMuted;
            _status.Font = _fontBody;
            _status.UseMnemonic = false;
            Controls.Add(_status);

            _progress = new ModernProgressBar();
            _progress.Height = UiMetrics.S(6);
            Controls.Add(_progress);

            _convert = MakeButton("btn.convert", ButtonKind.Primary);
            _convert.Click += delegate { StartConversion(); };
            _cancel = MakeButton("btn.cancel", ButtonKind.Secondary);
            _cancel.Click += delegate { CancelConversion(); };
            _cancel.Visible = false;

            AttachDrop(this);
            AttachDrop(_listCard);
            AttachDrop(_list);
            AttachDrop(_empty);

            _listMenu.Opening += delegate { RebuildListMenuItems(); };

            RefreshTooltips();
        }

        private void RefreshTooltips()
        {
            _tip.SetToolTip(_themeButton, L.T("theme.tooltip"));
            _tip.SetToolTip(_aboutButton, L.T("about.tooltip"));
            _tip.SetToolTip(_language, L.T("lang.tooltip"));
            _tip.SetToolTip(_addFolder, L.T("tip.addFolder"));
            _tip.SetToolTip(_clear, L.T("tip.clear"));
            _tip.SetToolTip(_convert, L.T("tip.convert"));
            _tip.SetToolTip(_recursive, L.T("tip.recursive"));
            _tip.SetToolTip(_overwrite, L.T("tip.overwrite"));
            _tip.SetToolTip(_kernel, L.T("tip.kernel"));
            _tip.SetToolTip(_browseOutput, L.T("btn.browse"));
            _tip.SetToolTip(_openOutput, L.T("btn.openOutput"));
        }

        private void RefreshThemeButton()
        {
            if (_themeButton == null) return;
            // 按钮文字表示点击后切换到的外观，避免“当前浅色却写着浅色模式”的歧义
            _themeButton.Text = Theme.Mode == ThemeMode.Dark ? L.T("theme.light") : L.T("theme.dark");
        }

        private ModernButton MakeButton(string key, ButtonKind kind)
        {
            ModernButton button = new ModernButton();
            button.Kind = kind;
            button.Text = L.T(key);
            button.Tag = key;
            button.Height = UiMetrics.S(38);
            button.Font = _fontBody;
            Controls.Add(button);
            return button;
        }

        private Label MakeLabel(string key)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Text = L.T(key);
            label.Tag = key;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.BackColor = Color.Transparent;
            label.ForeColor = Theme.P.TextMuted;
            label.Font = _fontBody;
            label.UseMnemonic = false;
            return label;
        }

        private void AttachDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += OnDragEnter;
            control.DragOver += OnDragOver;
            control.DragLeave += OnDragLeave;
            control.DragDrop += OnDragDrop;
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (_running) return;
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            e.Effect = DragDropEffects.Copy;
            _list.DragActive = true;
            SetStatus(L.T("status.dropHint"));
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            if (_running) return;
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void OnDragLeave(object sender, EventArgs e)
        {
            _list.DragActive = false;
            UpdateStatus();
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            _list.DragActive = false;
            if (_running) return;
            string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped == null || dropped.Length == 0) return;
            AddPaths(dropped, _recursive.Checked);
        }

        private void LayoutUi()
        {
            int m = UiMetrics.S(22);
            int gap = UiMetrics.S(8);
            int w = ClientSize.Width;
            int h = ClientSize.Height;

            // 顶部：标题层右侧依次是内核、语言、主题、关于
            int headerY = UiMetrics.S(20);
            int controlHeight = UiMetrics.S(34);
            int aboutSize = UiMetrics.S(32);
            _aboutButton.Bounds = new Rectangle(w - m - aboutSize, headerY + UiMetrics.S(1), aboutSize, aboutSize);
            _themeButton.Bounds = new Rectangle(_aboutButton.Left - gap - _themeButton.Width, headerY, _themeButton.Width, controlHeight);
            _language.Bounds = new Rectangle(_themeButton.Left - gap - _language.Width, headerY, _language.Width, controlHeight);
            _kernel.Bounds = new Rectangle(_language.Left - gap - _kernel.Width, headerY, _kernel.Width, controlHeight);

            // 工具行：三个按钮，右侧是包含子文件夹与同名策略
            int toolbarY = UiMetrics.S(80);
            int bh = UiMetrics.S(38);
            int x = m;
            _addFiles.Bounds = new Rectangle(x, toolbarY, UiMetrics.S(112), bh);
            x += UiMetrics.S(112) + gap;
            _addFolder.Bounds = new Rectangle(x, toolbarY, UiMetrics.S(124), bh);
            x += UiMetrics.S(124) + gap;
            _clear.Bounds = new Rectangle(x, toolbarY, UiMetrics.S(92), bh);

            _recursive.Bounds = new Rectangle(_clear.Right + UiMetrics.S(14), toolbarY + (bh - _recursive.Height) / 2, UiMetrics.S(140), _recursive.Height);
            _overwrite.Bounds = new Rectangle(w - m - _overwrite.Width, toolbarY + (bh - controlHeight) / 2, _overwrite.Width, controlHeight);
            _overwriteLabel.Bounds = new Rectangle(_overwrite.Left - UiMetrics.S(96) - UiMetrics.S(6), toolbarY, UiMetrics.S(96), bh);

            // 底部：状态与进度在上，输出目录与转换按钮同一行
            int convertWidth = UiMetrics.S(150);
            int convertHeight = UiMetrics.S(44);
            int rowHeight = UiMetrics.S(62);
            int bottomTop = h - m - rowHeight;
            _convert.Bounds = new Rectangle(w - m - convertWidth, bottomTop + (rowHeight - convertHeight) / 2, convertWidth, convertHeight);
            _cancel.Bounds = _convert.Bounds;

            int progressHeight = UiMetrics.S(6);
            _progress.Bounds = new Rectangle(m, bottomTop - UiMetrics.S(12) - progressHeight, w - 2 * m, progressHeight);

            _status.Bounds = new Rectangle(m, _progress.Top - UiMetrics.S(8) - UiMetrics.S(20), w - 2 * m, UiMetrics.S(20));

            _outputCard.Bounds = new Rectangle(m, bottomTop, w - 2 * m - convertWidth - UiMetrics.S(10), rowHeight);

            int listTop = toolbarY + bh + UiMetrics.S(14);
            _listCard.Bounds = new Rectangle(m, listTop, w - 2 * m, Math.Max(UiMetrics.S(160), _status.Top - UiMetrics.S(12) - listTop));

            Rectangle listArea = new Rectangle(UiMetrics.S(6), UiMetrics.S(4), _listCard.Width - UiMetrics.S(12), _listCard.Height - UiMetrics.S(8));
            _list.Bounds = listArea;
            _empty.Bounds = listArea;

            int inset = UiMetrics.S(14);
            int iconSize = UiMetrics.S(30);
            _outputLabel.Bounds = new Rectangle(inset, 0, UiMetrics.S(104), _outputCard.Height);
            int outputLeft = _outputLabel.Right + UiMetrics.S(8);
            int outputRight = _outputCard.Width - inset - iconSize * 2 - UiMetrics.S(10);
            _outputBox.Bounds = new Rectangle(outputLeft, (_outputCard.Height - UiMetrics.S(22)) / 2, Math.Max(UiMetrics.S(80), outputRight - outputLeft), UiMetrics.S(22));
            _openOutput.Bounds = new Rectangle(_outputCard.Width - inset - iconSize, (_outputCard.Height - iconSize) / 2, iconSize, iconSize);
            _browseOutput.Bounds = new Rectangle(_openOutput.Left - UiMetrics.S(6) - iconSize, (_outputCard.Height - iconSize) / 2, iconSize, iconSize);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 启动时不把焦点放在任何输入控件上，避免下拉框出现选中高亮
            ActiveControl = null;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_list == null) return;
            LayoutUi();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Palette p = Theme.P;
            int titleWidth = Math.Max(UiMetrics.S(200), _kernel.Left - UiMetrics.S(30));
            TextRenderer.DrawText(e.Graphics, L.T("app.title"), _fontTitle,
                new Rectangle(UiMetrics.S(22), UiMetrics.S(14), titleWidth, UiMetrics.S(32)), p.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, L.T("app.subtitle"), _fontSubtitle,
                new Rectangle(UiMetrics.S(22), UiMetrics.S(46), titleWidth, UiMetrics.S(22)), p.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            LayoutUi();
            Win32.SetDarkTitleBar(Handle, Theme.Mode == ThemeMode.Dark);
        }

        private void ApplySettingsToUi()
        {
            string output = _settings.OutputDir;
            if (string.IsNullOrEmpty(output)) output = DefaultOutputDir();
            _outputBox.Text = output;

            _suppressOverwrite = true;
            _overwrite.ClearItems();
            _overwrite.AddItem(L.T("overwrite.auto"));
            _overwrite.AddItem(L.T("overwrite.ask"));
            _overwrite.AddItem(L.T("overwrite.overwrite"));
            _overwrite.AddItem(L.T("overwrite.skip"));
            _overwrite.SelectedIndex = OverwriteIndexFromSetting(_settings.Overwrite);
            _suppressOverwrite = false;

            _recursive.Checked = _settings.Recursive;

            int languageIndex = Array.IndexOf(L.Codes, L.Current);
            if (languageIndex < 0) languageIndex = 0;
            RebuildLanguageItems();
            _suppressLanguage = true;
            _language.SelectedIndex = languageIndex;
            _suppressLanguage = false;

            RefreshThemeButton();
        }

        private void RebuildLanguageItems()
        {
            _language.ClearItems();
            foreach (string code in L.Codes) _language.AddItem(L.LanguageDisplay(code));
        }

        private void LoadKernels()
        {
            _kernels.Clear();
            _kernels.AddRange(KernelCatalog.Discover(AppDomain.CurrentDomain.BaseDirectory));

            string wanted = _settings.KernelPath;
            int index = -1;
            for (int i = 0; i < _kernels.Count; i++)
            {
                if (string.Equals(_kernels[i].Path, wanted, StringComparison.OrdinalIgnoreCase)) { index = i; break; }
            }
            if (index < 0 && !string.IsNullOrEmpty(wanted) && PathUtil.FileExists(wanted))
            {
                try
                {
                    _kernels.Add(KernelCatalog.Inspect(wanted));
                    index = _kernels.Count - 1;
                }
                catch (AppError)
                {
                    index = -1;
                }
            }
            // 旧版路径失效时按原文件名迁移到对应版本的内核
            if (index < 0 && !string.IsNullOrEmpty(wanted))
            {
                string wantedName = PathUtil.FileNameOf(wanted);
                string prefer = null;
                if (string.Equals(wantedName, "flashplayer_sa.exe", StringComparison.OrdinalIgnoreCase)) prefer = "32.0";
                else if (string.Equals(wantedName, "SA.exe", StringComparison.OrdinalIgnoreCase)) prefer = "11.4";
                if (prefer != null)
                {
                    for (int i = 0; i < _kernels.Count; i++)
                    {
                        if (string.Equals(_kernels[i].ShortVersion, prefer, StringComparison.Ordinal))
                        {
                            index = i;
                            break;
                        }
                    }
                }
            }

            RebuildKernelItems();
            _suppressKernel = true;
            if (index >= 0) _kernel.SelectedIndex = index;
            else if (_kernels.Count > 0) _kernel.SelectedIndex = 0;
            _suppressKernel = false;

            if (_kernel.SelectedIndex >= 0 && _kernel.SelectedIndex < _kernels.Count)
                _settings.KernelPath = _kernels[_kernel.SelectedIndex].Path;
        }

        private void RebuildKernelItems()
        {
            _kernel.ClearItems();
            foreach (KernelInfo info in _kernels) _kernel.AddItem(info.DisplayName);
            _kernel.AddItem(L.T("kernel.custom"));
            if (_kernels.Count == 0)
            {
                _kernel.InsertItem(0, L.T("kernel.none"));
            }
        }

        private void OnKernelChanged(object sender, EventArgs e)
        {
            if (_suppressKernel) return;
            int index = _kernel.SelectedIndex;
            if (index < 0) return;
            if (index == _kernel.ItemCount - 1)
            {
                ChooseCustomKernel();
                return;
            }
            int offset = _kernels.Count == 0 ? 1 : 0;
            int real = index - offset;
            if (real >= 0 && real < _kernels.Count)
            {
                _settings.KernelPath = _kernels[real].Path;
            }
        }

        private void ChooseCustomKernel()
        {
            string[] files = FileDialogs.OpenFiles(Handle, L.T("filedlg.kernel"), L.T("filedlg.exe"), "*.exe", "");
            if (files == null || files.Length == 0)
            {
                RestoreKernelSelection();
                return;
            }
            try
            {
                KernelInfo info = KernelCatalog.Inspect(files[0]);
                _kernels.Add(info);
                _suppressKernel = true;
                RebuildKernelItems();
                _kernel.SelectedIndex = _kernels.Count - 1;
                _settings.KernelPath = info.Path;
            }
            catch (AppError ex)
            {
                ShowError(ex);
                RestoreKernelSelection();
            }
            finally
            {
                _suppressKernel = false;
            }
        }

        private void RestoreKernelSelection()
        {
            _suppressKernel = true;
            int index = 0;
            for (int i = 0; i < _kernels.Count; i++)
            {
                if (string.Equals(_kernels[i].Path, _settings.KernelPath, StringComparison.OrdinalIgnoreCase)) { index = i; break; }
            }
            int offset = _kernels.Count == 0 ? 1 : 0;
            _kernel.SelectedIndex = Math.Min(index + offset, _kernel.ItemCount - 1);
            _suppressKernel = false;
        }

        private KernelInfo SelectedKernel()
        {
            int index = _kernel.SelectedIndex;
            int offset = _kernels.Count == 0 ? 1 : 0;
            int real = index - offset;
            if (real < 0 || real >= _kernels.Count) return null;
            return _kernels[real];
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (_suppressLanguage) return;
            int index = _language.SelectedIndex;
            if (index < 0 || index >= L.Codes.Length) return;
            L.Set(L.Codes[index]);
            _settings.Language = L.Current;
            ApplyLanguage();
            UpdateStatus();
        }

        private void ApplyLanguage()
        {
            Text = L.T("app.title");
            foreach (Control control in Controls)
            {
                ModernButton button = control as ModernButton;
                if (button != null && button.Tag is string)
                {
                    button.Text = L.T((string)button.Tag);
                    continue;
                }
                Label label = control as Label;
                if (label != null && label.Tag is string) label.Text = L.T((string)label.Tag);
            }
            foreach (Control control in _outputCard.Controls)
            {
                Label label = control as Label;
                if (label != null && label.Tag is string) label.Text = L.T((string)label.Tag);
            }

            _recursive.Text = L.T("label.recursive");

            int overwriteIndex = _overwrite.SelectedIndex;
            _suppressOverwrite = true;
            _overwrite.ClearItems();
            _overwrite.AddItem(L.T("overwrite.auto"));
            _overwrite.AddItem(L.T("overwrite.ask"));
            _overwrite.AddItem(L.T("overwrite.overwrite"));
            _overwrite.AddItem(L.T("overwrite.skip"));
            _overwrite.SelectedIndex = overwriteIndex < 0 ? 0 : overwriteIndex;
            _suppressOverwrite = false;

            int kernelIndex = _kernel.SelectedIndex;
            RebuildKernelItems();
            _suppressKernel = true;
            _kernel.SelectedIndex = Math.Min(kernelIndex, _kernel.ItemCount - 1);
            _suppressKernel = false;

            RefreshTooltips();
            RefreshThemeButton();

            RefreshFonts();
            RebuildListMenuItems();
            Invalidate(true);
            _empty.Invalidate();
        }

        private void RefreshFonts()
        {
            if (_fontBody != null) _retiredFonts.Add(_fontBody);
            if (_fontSmall != null) _retiredFonts.Add(_fontSmall);
            if (_fontTitle != null) _retiredFonts.Add(_fontTitle);
            if (_fontSubtitle != null) _retiredFonts.Add(_fontSubtitle);
            _fontBody = UiFonts.Body;
            _fontSmall = UiFonts.Small;
            _fontTitle = UiFonts.Title;
            _fontSubtitle = UiFonts.Subtitle;
            Font = _fontBody;
            foreach (Control control in AllControls(this))
            {
                if (control is ModernButton || control is ModernCheckBox || control is ModernSelect || control is Label || control is TextBox)
                    control.Font = _fontBody;
            }
            _list.RefreshFonts();
            _empty.RefreshFonts();
        }

        private static IEnumerable<Control> AllControls(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;
                foreach (Control grand in AllControls(child)) yield return grand;
            }
        }

        private void ApplyTheme()
        {
            Theme.Apply(ResolveThemeMode(_settings));
            BackColor = Theme.P.Background;
            ForeColor = Theme.P.Text;

            _listCard.FillColor = Theme.P.Surface;
            _listCard.BorderColor = Theme.P.Border;
            _outputCard.FillColor = Theme.P.Surface;
            _outputCard.BorderColor = Theme.P.Border;

            _outputBox.BackColor = Theme.P.Surface;
            _outputBox.ForeColor = Theme.P.Text;
            _recursive.BackColor = Theme.P.Background;
            _status.ForeColor = Theme.P.TextMuted;
            _browseOutput.BackColor = Theme.P.Surface;
            _openOutput.BackColor = Theme.P.Surface;
            _themeButton.BackColor = Theme.P.Background;

            foreach (Control control in Controls)
            {
                Label label = control as Label;
                if (label != null) label.ForeColor = Theme.P.TextMuted;
            }
            _outputLabel.ForeColor = Theme.P.TextMuted;
            _overwriteLabel.ForeColor = Theme.P.TextMuted;

            RefreshThemeButton();
            _aboutButton.BackColor = Theme.P.Background;
            RefreshTooltips();

            if (IsHandleCreated) Win32.SetDarkTitleBar(Handle, Theme.Mode == ThemeMode.Dark);
            Invalidate(true);
        }

        internal static ThemeMode ResolveThemeMode(Settings settings)
        {
            if (string.Equals(settings.Theme, "dark", StringComparison.OrdinalIgnoreCase)) return ThemeMode.Dark;
            if (string.Equals(settings.Theme, "light", StringComparison.OrdinalIgnoreCase)) return ThemeMode.Light;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    if (value is int && (int)value == 0) return ThemeMode.Dark;
                }
            }
            catch (Exception)
            {
                // 读不到系统主题时使用浅色
            }
            return ThemeMode.Light;
        }

        private void ToggleTheme()
        {
            _settings.Theme = Theme.Mode == ThemeMode.Dark ? "light" : "dark";
            ApplyTheme();
            _settings.Save();
        }

        private void ShowAbout()
        {
            using (AboutDialog dialog = new AboutDialog())
                dialog.ShowDialog(this);
        }

        private void RefreshTargets()
        {
            string output = PathUtil.Clean(_outputBox.Text);
            if (string.IsNullOrEmpty(output)) output = DefaultOutputDir();
            for (int i = 0; i < _list.Count; i++)
                _list.SetTarget(i, Converter.DefaultTarget(_list[i].Path, output));
        }

        private string DefaultOutputDir()
        {
            return PathUtil.Combine(AppDomain.CurrentDomain.BaseDirectory, "Output");
        }

        private string CurrentInputDir()
        {
            if (PathUtil.DirExists(_settings.LastInputDir)) return _settings.LastInputDir;
            string output = PathUtil.Clean(_outputBox.Text);
            if (PathUtil.DirExists(output)) return output;
            return "";
        }

        private void PickFiles()
        {
            if (_running) return;
            string[] files = FileDialogs.OpenFiles(Handle, L.T("filedlg.pickFiles"), L.T("filedlg.swf"), "*.swf", CurrentInputDir());
            if (files == null || files.Length == 0) return;
            _settings.LastInputDir = PathUtil.DirectoryOf(files[0]);
            AddPaths(files, _recursive.Checked);
        }

        private void PickFolder()
        {
            if (_running) return;
            string folder = FileDialogs.OpenFolder(Handle, L.T("filedlg.pickFolder"), CurrentInputDir());
            if (string.IsNullOrEmpty(folder)) return;
            _settings.LastInputDir = folder;
            AddPaths(new string[] { folder }, _recursive.Checked);
        }

        private void PickOutputFolder()
        {
            if (_running) return;
            string folder = FileDialogs.OpenFolder(Handle, L.T("filedlg.outputFolder"), PathUtil.Clean(_outputBox.Text));
            if (!string.IsNullOrEmpty(folder)) _outputBox.Text = folder;
        }

        private void OpenOutputFolder()
        {
            string output = PathUtil.Clean(_outputBox.Text);
            if (string.IsNullOrEmpty(output)) return;
            try
            {
                PathUtil.EnsureDirectory(output);
                Win32.OpenFolder(output);
            }
            catch (AppError ex)
            {
                ShowError(ex);
            }
        }

        private void AddPaths(IEnumerable<string> paths, bool recursive)
        {
            List<string> input = new List<string>(paths);
            bool folderInput = false;
            foreach (string item in input)
                if (Directory.Exists(PathUtil.Extended(item))) folderInput = true;

            CollectResult result = FileDropCollector.Collect(input, recursive);
            int added = 0;
            foreach (string file in result.Files)
            {
                if (_paths.Contains(file)) continue;
                long size = 0;
                try
                {
                    using (FileStream stream = new FileStream(PathUtil.Extended(file), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        size = stream.Length;
                }
                catch (IOException)
                {
                    size = 0;
                }
                catch (UnauthorizedAccessException)
                {
                    size = 0;
                }
                int index = _list.AddFile(file, size);
                _list.SetState(index, ItemState.Waiting, "");
                _paths.Add(file);
                added++;
            }
            RefreshTargets();
            UpdateEmptyState();
            UpdateStatus();

            List<string> notices = new List<string>();
            if (result.Missing > 0) notices.Add(L.F("msg.missing", result.Missing));
            if (result.Ignored > 0) notices.Add(L.F("msg.ignored", result.Ignored));
            if (notices.Count > 0 && _list.Count > 0)
                SetStatus(_status.Text + " · " + string.Join(" · ", notices.ToArray()));
            if (added == 0)
            {
                if (folderInput && !recursive) SetStatus(L.T("msg.folderNoRecursive"));
                else if (notices.Count == 0) SetStatus(L.T("msg.noFiles"));
            }
        }

        private void PastePaths()
        {
            List<string> paths = new List<string>();
            try
            {
                if (Clipboard.ContainsFileDropList())
                {
                    foreach (string item in Clipboard.GetFileDropList()) paths.Add(item);
                }
                else if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText();
                    foreach (string line in text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string path = line.Trim().Trim('"');
                        if (path.Length > 0) paths.Add(path);
                    }
                }
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                SetStatus(L.T("status.clipboardBusy"));
                return;
            }
            if (paths.Count > 0) AddPaths(paths, _recursive.Checked);
        }

        private void ClearAll()
        {
            if (_running || _list.Count == 0) return;
            if (!MessageDialog.Confirm(Handle, DialogIcon.Warning, L.T("dialog.confirm"), L.F("msg.confirmClear", _list.Count), L.T("btn.ok"))) return;
            _list.ClearItems();
            _paths.Clear();
            _progress.Value = 0;
            UpdateEmptyState();
            UpdateStatus();
        }

        private void RemoveSelected()
        {
            if (_running) return;
            int[] selected = _list.SelectedIndexes();
            if (selected.Length == 0) return;
            for (int i = selected.Length - 1; i >= 0; i--)
            {
                _paths.Remove(_list[selected[i]].Path);
                _list.RemoveAt(selected[i]);
            }
            UpdateEmptyState();
            UpdateStatus();
        }

        private void RemoveAt(int index)
        {
            if (_running || index < 0 || index >= _list.Count) return;
            _paths.Remove(_list[index].Path);
            _list.RemoveAt(index);
            UpdateEmptyState();
            UpdateStatus();
        }

        private void RevealSelected()
        {
            int[] selected = _list.SelectedIndexes();
            if (selected.Length == 0) return;
            FileEntry entry = _list[selected[0]];
            string target = string.IsNullOrEmpty(entry.TargetPath) ? entry.Path : entry.TargetPath;
            if (!PathUtil.FileExists(target)) target = entry.Path;
            if (PathUtil.FileExists(target)) Win32.RevealInExplorer(target);
        }

        private void CopySelectedPaths()
        {
            int[] selected = _list.SelectedIndexes();
            if (selected.Length == 0) return;
            List<string> lines = new List<string>();
            foreach (int index in selected) lines.Add(_list[index].Path);
            try { Clipboard.SetText(string.Join(Environment.NewLine, lines.ToArray())); }
            catch (System.Runtime.InteropServices.ExternalException) { SetStatus(L.T("status.clipboardBusy")); }
        }

        private void RebuildListMenuItems()
        {
            _listMenu.Items.Clear();
            int count = _list == null ? 0 : _list.SelectedCount;

            ToolStripMenuItem convertItem = new ToolStripMenuItem(L.T("menu.convertSelected"));
            convertItem.Enabled = count > 0 && !_running;
            convertItem.Click += delegate { ConvertSelected(); };
            _listMenu.Items.Add(convertItem);

            ToolStripSeparator separator = new ToolStripSeparator();
            _listMenu.Items.Add(separator);

            ToolStripMenuItem revealItem = new ToolStripMenuItem(L.T("menu.reveal"));
            revealItem.Enabled = count > 0;
            revealItem.Click += delegate { RevealSelected(); };
            _listMenu.Items.Add(revealItem);

            ToolStripMenuItem copyItem = new ToolStripMenuItem(L.T("menu.copyPath"));
            copyItem.Enabled = count > 0;
            copyItem.Click += delegate { CopySelectedPaths(); };
            _listMenu.Items.Add(copyItem);

            ToolStripMenuItem removeItem = new ToolStripMenuItem(L.T("menu.remove"));
            removeItem.Enabled = count > 0 && !_running;
            removeItem.Click += delegate { RemoveSelected(); };
            _listMenu.Items.Add(removeItem);
        }

        private void UpdateEmptyState()
        {
            bool empty = _list.Count == 0;
            _empty.Visible = empty;
            _list.Visible = !empty;
            _empty.BringToFront();
        }

        private int OverwriteIndexFromSetting(string value)
        {
            if (string.Equals(value, "ask", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(value, "overwrite", StringComparison.OrdinalIgnoreCase)) return 2;
            if (string.Equals(value, "skip", StringComparison.OrdinalIgnoreCase)) return 3;
            return 0;
        }

        private string OverwriteSettingFromCombo()
        {
            switch (_overwrite.SelectedIndex)
            {
                case 1: return "ask";
                case 2: return "overwrite";
                case 3: return "skip";
                default: return "auto";
            }
        }

        private OverwriteAction? StrategyFromCombo()
        {
            switch (_overwrite.SelectedIndex)
            {
                case 0: return OverwriteAction.AutoRename;
                case 2: return OverwriteAction.Overwrite;
                case 3: return OverwriteAction.Skip;
                default: return null;
            }
        }

        private void UpdateStatus()
        {
            if (_running) return;
            if (_list.Count == 0)
            {
                SetStatus("");
                return;
            }
            int pending = 0;
            for (int i = 0; i < _list.Count; i++)
            {
                ItemState state = _list[i].State;
                if (state != ItemState.Done && state != ItemState.Skipped) pending++;
            }
            SetStatus(pending > 0 ? L.F("status.pending", pending) : L.T("status.allDone"));
        }

        private void SetStatus(string text)
        {
            _status.Text = text ?? "";
        }

        private void StartConversion()
        {
            if (_running) return;
            ConvertIndexes(null);
        }

        private void ConvertSelected()
        {
            if (_running) return;
            int[] selected = _list.SelectedIndexes();
            if (selected.Length == 0) return;
            ConvertIndexes(selected);
        }

        private void ConvertIndexes(int[] only)
        {
            if (_running) return;
            if (_list.Count == 0)
            {
                MessageDialog.ShowMessage(Handle, DialogIcon.Info, L.T("dialog.info"), L.T("msg.noFiles"));
                return;
            }

            KernelInfo kernel = SelectedKernel();
            string stub = kernel == null ? "" : kernel.Path;
            if (string.IsNullOrEmpty(stub) || !PathUtil.FileExists(stub))
            {
                ShowError(new AppError("err.stubMissing", stub));
                return;
            }
            if (!KernelCatalog.HasProjectorMarker(stub))
            {
                if (!MessageDialog.Confirm(Handle, DialogIcon.Warning, L.T("dialog.confirm"), L.T("msg.kernelNoSupport"), L.T("btn.ok"))) return;
            }

            string outputDir = PathUtil.Clean(_outputBox.Text);
            if (string.IsNullOrEmpty(outputDir)) outputDir = DefaultOutputDir();
            try
            {
                PathUtil.EnsureDirectory(outputDir);
            }
            catch (AppError ex)
            {
                ShowError(ex);
                return;
            }
            _outputBox.Text = outputDir;
            _settings.OutputDir = outputDir;

            List<int> indexes = new List<int>();
            if (only == null)
            {
                for (int i = 0; i < _list.Count; i++)
                {
                    if (_list[i].State != ItemState.Done) indexes.Add(i);
                }
                if (indexes.Count == 0)
                    for (int i = 0; i < _list.Count; i++) indexes.Add(i);
            }
            else
            {
                foreach (int i in only) indexes.Add(i);
            }

            List<Job> jobs = BuildJobs(indexes, outputDir);
            if (jobs.Count == 0) return;

            long totalBytes = 0;
            foreach (Job job in jobs)
            {
                if (!job.Skip) totalBytes += job.Size;
            }
            if (totalBytes <= 0) totalBytes = 1;

            _running = true;
            _cts = new CancellationTokenSource();
            SetRunningUi(true);
            _progress.Value = 0;

            List<Job> localJobs = jobs;
            string stubPath = stub;
            long total = totalBytes;
            CancellationToken token = _cts.Token;
            SetStatus(L.F("status.converting", 0, localJobs.Count));

            Task.Run(delegate { RunJob(localJobs, stubPath, total, token); });
        }

        private List<Job> BuildJobs(List<int> indexes, string outputDir)
        {
            List<Job> jobs = new List<Job>();
            HashSet<string> planned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            OverwriteAction? strategy = StrategyFromCombo();
            bool strategyFixed = strategy.HasValue;

            foreach (int index in indexes)
            {
                if (_running) break;
                FileEntry entry = _list[index];
                Job job = new Job();
                job.Index = index;
                job.Source = entry.Path;

                if (!PathUtil.FileExists(job.Source))
                {
                    job.Skip = true;
                    job.SkipReason = L.F("err.fileMissing", job.Source);
                    jobs.Add(job);
                    continue;
                }

                try
                {
                    using (FileStream stream = new FileStream(PathUtil.Extended(job.Source), FileMode.Open, FileAccess.Read, FileShare.Read))
                        job.Size = stream.Length;
                }
                catch (IOException ex)
                {
                    job.Skip = true;
                    job.SkipReason = ex.Message;
                    jobs.Add(job);
                    continue;
                }

                string target = Converter.DefaultTarget(job.Source, outputDir);
                bool occupied = PathUtil.FileExists(target) || planned.Contains(target);
                OverwriteAction action = strategy.HasValue ? strategy.Value : OverwriteAction.Overwrite;

                if (occupied && !strategyFixed)
                {
                    OverwriteChoice choice = MessageDialog.AskOverwrite(Handle, target);
                    action = choice.Action;
                    if (choice.ApplyToAll)
                    {
                        strategy = choice.Action;
                        strategyFixed = true;
                    }
                }

                if (occupied && action == OverwriteAction.Skip)
                {
                    job.Skip = true;
                    job.SkipReason = L.T("state.skipped");
                    jobs.Add(job);
                    continue;
                }
                if (occupied && action == OverwriteAction.AutoRename)
                    target = NextFree(target, planned);
                if (planned.Contains(target))
                    target = NextFree(target, planned);

                planned.Add(target);
                job.Target = target;
                jobs.Add(job);
            }

            if (jobs.Count == 0) MessageDialog.ShowMessage(Handle, DialogIcon.Info, L.T("dialog.info"), L.T("msg.noFiles"));
            return jobs;
        }

        private string NextFree(string target, HashSet<string> planned)
        {
            string candidate = target;
            int guard = 0;
            while ((PathUtil.FileExists(candidate) || planned.Contains(candidate)) && guard < 10000)
            {
                candidate = Naming.NextAvailable(candidate);
                guard++;
            }
            return candidate;
        }

        private void RunJob(List<Job> jobs, string stub, long totalBytes, CancellationToken token)
        {
            int ok = 0;
            int failed = 0;
            int skipped = 0;
            int processed = 0;
            long doneBytes = 0;
            string firstError = null;

            foreach (Job job in jobs)
            {
                if (token.IsCancellationRequested) break;

                int index = job.Index;
                if (job.Skip)
                {
                    string reason = job.SkipReason;
                    Post(delegate { _list.SetState(index, ItemState.Skipped, reason); });
                    skipped++;
                    continue;
                }

                processed++;
                int current = processed;
                Post(delegate { _list.SetState(index, ItemState.Converting, ""); });
                Post(delegate { SetStatus(L.F("status.converting", current, jobs.Count)); });

                long baseBytes = doneBytes;
                string source = job.Source;
                string target = job.Target;
                long size = job.Size;
                int lastPercent = -1;

                try
                {
                    Converter.ConvertFile(source, stub, target, delegate(long copied)
                    {
                        long now = baseBytes + copied;
                        int percent = totalBytes <= 0 ? 0 : (int)Math.Min(100, now * 100 / totalBytes);
                        if (percent == lastPercent) return;
                        lastPercent = percent;
                        Post(delegate { _progress.Value = percent; });
                    }, token);

                    ok++;
                    doneBytes += size;
                    Post(delegate { _list.SetState(index, ItemState.Done, target); _list.SetTarget(index, target); });
                }
                catch (OperationCanceledException)
                {
                    Post(delegate { _list.SetState(index, ItemState.Cancelled, ""); });
                    break;
                }
                catch (AppError error)
                {
                    string message = L.F(error.Key, error.Args);
                    if (firstError == null) firstError = L.F("msg.failedItem", source, message);
                    Post(delegate { _list.SetState(index, ItemState.Failed, message); });
                    failed++;
                    doneBytes += size;
                }
                catch (Exception error)
                {
                    string message = error.Message;
                    if (firstError == null) firstError = L.F("msg.failedItem", source, message);
                    Post(delegate { _list.SetState(index, ItemState.Failed, message); });
                    failed++;
                    doneBytes += size;
                }
            }

            bool cancelled = token.IsCancellationRequested;
            int finalOk = ok;
            int finalFailed = failed;
            int finalSkipped = skipped;
            string finalError = firstError;
            Post(delegate { FinishRun(finalOk, finalFailed, finalSkipped, finalError, cancelled); });
        }

        private void FinishRun(int ok, int failed, int skipped, string firstError, bool cancelled)
        {
            _running = false;
            if (_cts != null)
            {
                _cts.Dispose();
                _cts = null;
            }
            SetRunningUi(false);
            UpdateEmptyState();

            if (cancelled)
            {
                SetStatus(L.T("status.cancelled"));
                return;
            }

            if (failed > 0)
            {
                _progress.Value = 100;
                SetStatus(L.F("status.doneErrors", ok, failed));
                if (!string.IsNullOrEmpty(firstError))
                    MessageDialog.ShowMessage(Handle, DialogIcon.Error, L.T("dialog.error"), firstError);
                return;
            }

            _progress.Value = 100;
            string text = L.F("status.done", ok);
            if (skipped > 0) text += " · " + L.F("status.skipped", skipped);
            SetStatus(text);
        }

        private void SetRunningUi(bool running)
        {
            _convert.Visible = !running;
            _cancel.Visible = running;
            _cancel.Enabled = running;
            _addFiles.Enabled = !running;
            _addFolder.Enabled = !running;
            _clear.Enabled = !running;
            _outputBox.Enabled = !running;
            _browseOutput.Enabled = !running;
            _openOutput.Enabled = !running;
            _kernel.Enabled = !running;
            _recursive.Enabled = !running;
            _overwrite.Enabled = !running;
            _language.Enabled = !running;
            _themeButton.Enabled = !running;
            if (running) SetStatus(L.F("status.converting", 0, _list.Count));
            else UpdateStatus();
        }

        private void CancelConversion()
        {
            if (!_running || _cts == null) return;
            _cancel.Enabled = false;
            _cts.Cancel();
            SetStatus(L.T("status.cancelled"));
        }

        private void Post(Action action)
        {
            if (action == null) return;
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { }
        }

        private void ShowError(AppError error)
        {
            MessageDialog.ShowMessage(Handle, DialogIcon.Error, L.T("dialog.error"), L.F(error.Key, error.Args));
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.O))
            {
                PickFiles();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.O))
            {
                PickFolder();
                return true;
            }
            if (keyData == (Keys.Control | Keys.V) && ActiveControl != _outputBox)
            {
                PastePaths();
                return true;
            }
            if (keyData == (Keys.Control | Keys.A) && ActiveControl != _outputBox)
            {
                _list.SelectAll();
                return true;
            }
            if (keyData == (Keys.Control | Keys.T))
            {
                if (!_running) ToggleTheme();
                return true;
            }
            if (keyData == Keys.F5)
            {
                StartConversion();
                return true;
            }
            if (keyData == Keys.Escape && _running)
            {
                CancelConversion();
                return true;
            }
            if (keyData == Keys.Delete && ActiveControl != _outputBox)
            {
                RemoveSelected();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_running && _cts != null)
            {
                bool cancel = MessageDialog.Confirm(Handle, DialogIcon.Warning, L.T("dialog.confirm"), L.T("msg.confirmExit"), L.T("btn.ok"));
                if (!cancel)
                {
                    e.Cancel = true;
                    return;
                }
                _cts.Cancel();
            }

            _settings.OutputDir = PathUtil.Clean(_outputBox.Text);
            _settings.Recursive = _recursive.Checked;
            _settings.Overwrite = OverwriteSettingFromCombo();
            KernelInfo kernel = SelectedKernel();
            if (kernel != null) _settings.KernelPath = kernel.Path;
            _settings.Language = L.Current;
            _settings.Theme = Theme.Mode == ThemeMode.Dark ? "dark" : "light";
            _settings.Save();

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_cts != null) { _cts.Dispose(); _cts = null; }
                _tip.Dispose();
                _listMenu.Dispose();
                foreach (Font font in _retiredFonts) font.Dispose();
                _retiredFonts.Clear();
                if (_fontBody != null) _fontBody.Dispose();
                if (_fontSmall != null) _fontSmall.Dispose();
                if (_fontTitle != null) _fontTitle.Dispose();
                if (_fontSubtitle != null) _fontSubtitle.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
