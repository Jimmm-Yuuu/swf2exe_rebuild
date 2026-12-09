using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SwfToExe.Ui
{
    public class EmptyState : Control
    {
        public event EventHandler AddRequested;

        private Font _titleFont;
        private Font _hintFont;
        private Font _smallFont;

        public EmptyState()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            RefreshFonts();
        }

        public void RefreshFonts()
        {
            DisposeFonts();
            _titleFont = UiFonts.Strong;
            _hintFont = UiFonts.Body;
            _smallFont = UiFonts.Small;
            Invalidate();
        }

        private void DisposeFonts()
        {
            if (_titleFont != null) _titleFont.Dispose();
            if (_hintFont != null) _hintFont.Dispose();
            if (_smallFont != null) _smallFont.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(p.Surface);

            int centerX = Width / 2;
            int iconSize = UiMetrics.S(58);
            int totalHeight = iconSize + UiMetrics.S(18) + UiMetrics.S(26) + UiMetrics.S(10) + UiMetrics.S(22);
            int top = Math.Max(UiMetrics.S(16), (Height - totalHeight) / 2);

            Rectangle icon = new Rectangle(centerX - iconSize / 2, top, iconSize, iconSize);
            using (GraphicsPath path = ModernButton.RoundedRect(icon, iconSize / 2))
            {
                using (SolidBrush brush = new SolidBrush(Theme.Mix(p.Surface, p.Accent, 0.12)))
                    g.FillPath(brush, path);
                using (Pen pen = new Pen(Theme.Mix(p.Surface, p.Accent, 0.35)))
                    g.DrawPath(pen, path);
            }

            Point[] play = new Point[]
            {
                new Point(icon.Left + iconSize / 2 - UiMetrics.S(5), icon.Top + iconSize / 2 - UiMetrics.S(9)),
                new Point(icon.Left + iconSize / 2 - UiMetrics.S(5), icon.Top + iconSize / 2 + UiMetrics.S(9)),
                new Point(icon.Left + iconSize / 2 + UiMetrics.S(9), icon.Top + iconSize / 2)
            };
            using (SolidBrush brush = new SolidBrush(p.Accent)) g.FillPolygon(brush, play);

            int titleTop = icon.Bottom + UiMetrics.S(18);
            TextRenderer.DrawText(g, L.T("empty.title"), _titleFont, new Rectangle(0, titleTop, Width, UiMetrics.S(26)), p.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, L.T("empty.hint"), _hintFont, new Rectangle(UiMetrics.S(40), titleTop + UiMetrics.S(28), Width - UiMetrics.S(80), UiMetrics.S(24)), p.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, L.T("empty.formats"), _smallFont, new Rectangle(UiMetrics.S(40), titleTop + UiMetrics.S(54), Width - UiMetrics.S(80), UiMetrics.S(20)), p.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && AddRequested != null) AddRequested(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DisposeFonts();
            base.Dispose(disposing);
        }
    }
}
