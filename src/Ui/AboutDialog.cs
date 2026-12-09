using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SwfToExe.Ui
{
    // 关于窗口：左侧分类，右侧滚动内容
    public sealed class AboutDialog : Form
    {
        private readonly AboutTabList _tabs;
        private readonly Panel _host;
        private readonly ModernButton _close;
        private readonly Font _headingFont;
        private readonly Font _subFont;
        private readonly Font _mono;
        private readonly AboutPage[] _pages;

        public AboutDialog()
        {
            Palette p = Theme.P;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            KeyPreview = true;
            BackColor = p.Background;
            ForeColor = p.Text;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            ClientSize = new Size(UiMetrics.S(820), UiMetrics.S(640));

            _headingFont = new Font(UiFonts.Family, UiMetrics.SF(14f), FontStyle.Bold);
            _subFont = UiFonts.Small;
            _mono = new Font("Consolas", UiMetrics.SF(9.5f), FontStyle.Regular);

            _tabs = new AboutTabList();
            _tabs.AddItem(L.T("nav.overview"));
            _tabs.AddItem(L.T("nav.format"));
            _tabs.AddItem(L.T("nav.kernels"));
            _tabs.AddItem(L.T("nav.files"));
            _tabs.AddItem(L.T("nav.keys"));
            _tabs.AddItem(L.T("nav.about"));
            _tabs.SelectedIndexChanged += delegate { ShowPage(_tabs.SelectedIndex); };
            Controls.Add(_tabs);

            _host = new Panel();
            _host.AutoScroll = true;
            _host.BackColor = p.Background;
            _host.BorderStyle = BorderStyle.None;
            Controls.Add(_host);

            _pages = new AboutPage[6];
            _pages[0] = BuildOverview();
            _pages[1] = BuildFormat();
            _pages[2] = BuildKernels();
            _pages[3] = BuildFiles();
            _pages[4] = BuildKeys();
            _pages[5] = BuildAbout();

            _close = new ModernButton();
            _close.Kind = ButtonKind.Primary;
            _close.Text = L.T("about.close");
            _close.Font = UiFonts.Body;
            _close.Height = UiMetrics.S(38);
            _close.Width = UiMetrics.S(104);
            _close.Click += delegate { Close(); };
            Controls.Add(_close);

            _tabs.SelectedIndex = 0;
        }

        private AboutPage NewPage(string title)
        {
            return new AboutPage(title, _subFont, _mono);
        }

        private AboutPage BuildOverview()
        {
            AboutPage page = NewPage(L.T("nav.overview"));
            page.AddBody(L.T("about.overviewLead"));
            page.AddBody(L.T("about.overviewBody"));
            page.AddBody(L.T("about.overviewBullets"));
            page.AddSection(L.T("about.kernelTitle"));
            page.AddBody(L.T("about.overviewKernel"));
            return page;
        }

        private AboutPage BuildFormat()
        {
            AboutPage page = NewPage(L.T("nav.format"));
            page.AddCode(L.T("about.format"));
            page.AddBody(L.T("about.formatHow"));
            page.AddBody(L.T("about.formatCompat"));
            return page;
        }

        private AboutPage BuildKernels()
        {
            AboutPage page = NewPage(L.T("nav.kernels"));
            page.AddSection(L.T("about.kernel11Name"));
            page.AddBody(L.T("about.kernel11"));
            page.AddSection(L.T("about.kernel32Name"));
            page.AddBody(L.T("about.kernel32"));
            page.AddSection(L.T("about.kernelCustomName"));
            page.AddBody(L.T("about.kernelCustom"));
            page.AddDivider();
            page.AddBody(L.T("about.recommend"));
            return page;
        }

        private AboutPage BuildFiles()
        {
            AboutPage page = NewPage(L.T("nav.files"));
            page.AddBody(L.T("about.files1"));
            page.AddBody(L.T("about.files2"));
            page.AddBody(L.T("about.files3"));
            page.AddBody(L.T("about.files4"));
            return page;
        }

        private AboutPage BuildKeys()
        {
            AboutPage page = NewPage(L.T("nav.keys"));
            page.AddBody(L.T("about.keys"));
            page.AddDivider();
            page.AddBody(L.T("about.keysNote"));
            return page;
        }

        private AboutPage BuildAbout()
        {
            AboutPage page = NewPage(L.T("nav.about"));
            page.AddSection(L.T("about.projectName"));
            page.AddBody(L.T("about.originBody"));
            page.AddDivider();
            page.AddBody(L.T("about.originOrigin"));
            page.AddBody(L.T("about.originAuthor"));
            page.AddBody(L.T("about.originFile"));
            page.AddBody(L.T("about.originCopyright"));
            page.AddDivider();
            page.AddBody(L.T("about.originNote"));
            return page;
        }

        private void ShowPage(int index)
        {
            if (index < 0 || index >= _pages.Length) return;
            _host.SuspendLayout();
            _host.Controls.Clear();
            AboutPage page = _pages[index];
            _host.Controls.Add(page);
            _host.ResumeLayout();
            LayoutPage();
            _host.AutoScrollPosition = new Point(0, 0);
        }

        private void LayoutPage()
        {
            if (_host.Controls.Count == 0) return;
            AboutPage page = _host.Controls[0] as AboutPage;
            if (page == null) return;
            int width = _host.ClientSize.Width;
            if (_host.VerticalScroll.Visible) width -= SystemInformation.VerticalScrollBarWidth;
            page.SetWidth(Math.Max(UiMetrics.S(360), width));
            page.Left = 0;
            page.Top = 0;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_tabs == null || _host == null || _close == null) return;
            int header = UiMetrics.S(64);
            int side = UiMetrics.S(184);
            int footer = UiMetrics.S(60);
            _tabs.Bounds = new Rectangle(0, header, side, ClientSize.Height - header - footer);
            _host.Bounds = new Rectangle(side, header, ClientSize.Width - side, ClientSize.Height - header - footer);
            _close.Bounds = new Rectangle(ClientSize.Width - UiMetrics.S(22) - _close.Width,
                ClientSize.Height - footer + UiMetrics.S(10), _close.Width, _close.Height);
            LayoutPage();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.P.Background);

            int pad = UiMetrics.S(24);
            int header = UiMetrics.S(64);

            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
                g.DrawString(L.T("about.title"), _headingFont, brush, pad, UiMetrics.S(16));
            string version = L.F("about.version", "1.0.0");
            int titleHeight = TextRenderer.MeasureText(L.T("about.title"), _headingFont).Height;
            TextRenderer.DrawText(g, version, _subFont, new Rectangle(pad, UiMetrics.S(16), ClientSize.Width - pad * 2, titleHeight), Theme.P.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            using (Pen pen = new Pen(Theme.P.Border))
            {
                g.DrawLine(pen, 0, header - 1, ClientSize.Width, header - 1);
                g.DrawLine(pen, UiMetrics.S(184), header, UiMetrics.S(184), ClientSize.Height - UiMetrics.S(60));
                g.DrawLine(pen, 0, ClientSize.Height - UiMetrics.S(60), ClientSize.Width, ClientSize.Height - UiMetrics.S(60));
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x0084;
            const int HTCLIENT = 1;
            const int HTCAPTION = 2;
            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if ((int)m.Result == HTCLIENT)
                {
                    Point screen = new Point(m.LParam.ToInt32());
                    Point client = PointToClient(new Point(screen.X & 0xFFFF, screen.Y >> 16));
                    if (client.Y < UiMetrics.S(60)) m.Result = (IntPtr)HTCAPTION;
                }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _headingFont.Dispose();
                _mono.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // 左侧分类栏
    internal sealed class AboutTabList : Control
    {
        private readonly List<string> _texts = new List<string>();
        private readonly Font _textFont;
        private int _selected = -1;
        private int _hover = -1;

        public event EventHandler SelectedIndexChanged;

        public AboutTabList()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.P.Background;
            _textFont = UiFonts.Body;
        }

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                int next = value;
                if (next < -1 || next >= _texts.Count) return;
                if (_selected == next) return;
                _selected = next;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public void AddItem(string text)
        {
            _texts.Add(text);
            Invalidate();
        }

        private int ItemHeight
        {
            get { return UiMetrics.S(42); }
        }

        private int TopPadding
        {
            get { return UiMetrics.S(10); }
        }

        private int ItemAt(Point point)
        {
            int index = (point.Y - TopPadding) / ItemHeight;
            if (index < 0 || index >= _texts.Count) return -1;
            if ((point.Y - TopPadding) % ItemHeight > ItemHeight - UiMetrics.S(4)) return -1;
            return index;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = ItemAt(e.Location);
            if (index != _hover)
            {
                _hover = index;
                Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int index = ItemAt(e.Location);
            if (index >= 0) SelectedIndex = index;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && _selected < _texts.Count - 1) SelectedIndex = _selected + 1;
            else if (e.KeyCode == Keys.Up && _selected > 0) SelectedIndex = _selected - 1;
            else base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.P.Background);
            int pad = UiMetrics.S(12);
            int height = ItemHeight;
            for (int i = 0; i < _texts.Count; i++)
            {
                Rectangle row = new Rectangle(UiMetrics.S(10), TopPadding + i * height, Width - UiMetrics.S(20), height - UiMetrics.S(4));
                bool selected = i == _selected;
                bool hover = i == _hover;

                if (selected || hover)
                {
                    using (GraphicsPath path = ModernButton.RoundedRect(row, UiMetrics.S(8)))
                    using (SolidBrush brush = new SolidBrush(selected ? Theme.P.Selected : Theme.P.Hover))
                        g.FillPath(brush, path);
                }

                Color color = selected ? Theme.P.Accent : (hover ? Theme.P.Text : Theme.P.TextMuted);
                DrawIcon(g, i, new Rectangle(row.Left + pad, row.Top + (row.Height - UiMetrics.S(16)) / 2, UiMetrics.S(16), UiMetrics.S(16)), color);
                TextRenderer.DrawText(g, _texts[i], _textFont,
                    new Rectangle(row.Left + pad + UiMetrics.S(26), row.Top, row.Width - pad - UiMetrics.S(26), row.Height),
                    color, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        private static void DrawIcon(Graphics g, int index, Rectangle box, Color color)
        {
            using (Pen pen = new Pen(color, Math.Max(1f, UiMetrics.SF(1.2f))))
            using (SolidBrush brush = new SolidBrush(color))
            {
                switch (index)
                {
                    case 0:
                        g.DrawEllipse(pen, box.Left + 1, box.Top + 1, box.Width - 2, box.Height - 2);
                        g.FillEllipse(brush, box.Left + box.Width / 2 - 1, box.Top + 4, 2, 2);
                        g.DrawLine(pen, box.Left + box.Width / 2, box.Top + 7, box.Left + box.Width / 2, box.Top + box.Height - 5);
                        break;
                    case 1:
                        g.DrawRectangle(pen, box.Left + 2, box.Top + 1, box.Width - 5, box.Height - 3);
                        g.DrawLine(pen, box.Left + 5, box.Top + 5, box.Right - 5, box.Top + 5);
                        g.DrawLine(pen, box.Left + 5, box.Top + 8, box.Right - 7, box.Top + 8);
                        break;
                    case 2:
                        g.DrawRectangle(pen, box.Left + 1, box.Top + 3, box.Width - 4, box.Height - 6);
                        g.DrawRectangle(pen, box.Left + 4, box.Top + 7, box.Width - 4, box.Height - 6);
                        break;
                    case 3:
                        g.DrawLine(pen, box.Left + 1, box.Top + 5, box.Left + 6, box.Top + 2);
                        g.DrawLine(pen, box.Left + 6, box.Top + 2, box.Right - 3, box.Top + 2);
                        g.DrawLine(pen, box.Left + 1, box.Top + 5, box.Right - 4, box.Top + 5);
                        g.DrawRectangle(pen, box.Left + 1, box.Top + 5, box.Width - 2, box.Height - 8);
                        break;
                    case 5:
                        g.DrawEllipse(pen, box.Left + 1, box.Top + 1, box.Width - 2, box.Height - 2);
                        g.FillEllipse(brush, box.Left + box.Width / 2 - 1, box.Top + 4, 2, 2);
                        g.DrawLine(pen, box.Left + box.Width / 2, box.Top + 7, box.Left + box.Width / 2, box.Top + box.Height - 5);
                        break;
                    default:
                        g.DrawRectangle(pen, box.Left + 1, box.Top + 4, box.Width - 2, box.Height - 7);
                        for (int row = 0; row < 2; row++)
                            for (int column = 0; column < 3; column++)
                                g.FillRectangle(brush, box.Left + 4 + column * 4, box.Top + 7 + row * 3, 2, 1);
                        break;
                }
            }
        }
    }

    // 一页内容：按块测量并在需要时滚动
    internal sealed class AboutPage : Control
    {
        private enum Kind
        {
            Title,
            Section,
            Body,
            Code,
            Divider
        }

        private sealed class Block
        {
            public Kind Kind;
            public string Text;
            public int Gap;
            public int Top;
            public int Height;
        }

        private readonly List<Block> _blocks = new List<Block>();
        private readonly Font _titleFont;
        private readonly Font _sectionFont;
        private readonly Font _bodyFont;
        private readonly Font _smallFont;
        private readonly Font _monoFont;
        private readonly int _pad;

        public AboutPage(string title, Font smallFont, Font monoFont)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.P.Background;
            _titleFont = new Font(UiFonts.Family, UiMetrics.SF(13.5f), FontStyle.Bold);
            _sectionFont = UiFonts.Strong;
            _bodyFont = UiFonts.Body;
            _smallFont = smallFont;
            _monoFont = monoFont;
            _pad = UiMetrics.S(34);
            Add(Kind.Title, title, 0);
        }

        public void AddSection(string text)
        {
            Add(Kind.Section, text, 18);
        }

        public void AddBody(string text)
        {
            Add(Kind.Body, text, 6);
        }

        public void AddCode(string text)
        {
            Add(Kind.Code, text, 12);
        }

        public void AddDivider()
        {
            Add(Kind.Divider, "", 16);
        }

        private void Add(Kind kind, string text, int gap)
        {
            Block block = new Block();
            block.Kind = kind;
            block.Text = text ?? "";
            block.Gap = UiMetrics.S(gap);
            _blocks.Add(block);
        }

        public void SetWidth(int width)
        {
            Width = width;
            Measure();
            Height = _requiredHeight;
            Invalidate();
        }

        private int _requiredHeight;

        private void Measure()
        {
            int width = Math.Max(UiMetrics.S(200), Width - _pad * 2);
            int y = _pad;
            foreach (Block block in _blocks)
            {
                switch (block.Kind)
                {
                    case Kind.Title:
                        block.Height = TextRenderer.MeasureText(block.Text, _titleFont, new Size(width, int.MaxValue),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
                        break;
                    case Kind.Section:
                        block.Height = TextRenderer.MeasureText(block.Text, _sectionFont, new Size(width, int.MaxValue),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
                        break;
                    case Kind.Body:
                        int bodyWidth = width - (block.Text.StartsWith("•") ? UiMetrics.S(12) : 0);
                        block.Height = TextRenderer.MeasureText(block.Text, _bodyFont, new Size(bodyWidth, int.MaxValue),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl).Height;
                        break;
                    case Kind.Code:
                        block.Height = TextRenderer.MeasureText(block.Text, _monoFont, new Size(width - UiMetrics.S(24), int.MaxValue),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + UiMetrics.S(20);
                        break;
                    default:
                        block.Height = 1;
                        break;
                }
                block.Top = y + block.Gap;
                y = block.Top + block.Height;
            }
            _requiredHeight = y + _pad;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.P.Background);
            int width = Math.Max(UiMetrics.S(200), Width - _pad * 2);
            foreach (Block block in _blocks)
            {
                Rectangle rect = new Rectangle(_pad, block.Top, width, block.Height);
                switch (block.Kind)
                {
                    case Kind.Title:
                        TextRenderer.DrawText(g, block.Text, _titleFont, rect, Theme.P.Text,
                            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                        break;
                    case Kind.Section:
                        TextRenderer.DrawText(g, block.Text, _sectionFont, rect, Theme.P.Accent,
                            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                        break;
                    case Kind.Body:
                        int indent = block.Text.StartsWith("•") ? UiMetrics.S(12) : 0;
                        TextRenderer.DrawText(g, block.Text, _bodyFont,
                            new Rectangle(rect.Left + indent, rect.Top, rect.Width - indent, rect.Height), Theme.P.TextMuted,
                            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                        break;
                    case Kind.Code:
                        using (GraphicsPath path = ModernButton.RoundedRect(rect, UiMetrics.S(8)))
                        using (SolidBrush brush = new SolidBrush(Theme.P.SurfaceAlt))
                            g.FillPath(brush, path);
                        TextRenderer.DrawText(g, block.Text, _monoFont,
                            new Rectangle(rect.Left + UiMetrics.S(12), rect.Top + UiMetrics.S(10), rect.Width - UiMetrics.S(24), rect.Height - UiMetrics.S(20)),
                            Theme.P.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                        break;
                    default:
                        using (Pen pen = new Pen(Theme.P.Border))
                            g.DrawLine(pen, rect.Left, rect.Top, rect.Right, rect.Top);
                        break;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _titleFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
