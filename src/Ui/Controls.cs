using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SwfToExe.Ui
{
    public enum ButtonKind
    {
        Primary,
        Secondary,
        Ghost,
        Danger
    }

    public class ModernButton : Control, IButtonControl
    {
        private bool _hover;
        private bool _down;
        private ButtonKind _kind = ButtonKind.Secondary;
        private DialogResult _dialogResult = DialogResult.None;

        public DialogResult DialogResult
        {
            get { return _dialogResult; }
            set { _dialogResult = value; }
        }

        public void NotifyDefault(bool value)
        {
            Invalidate();
        }

        public void PerformClick()
        {
            if (Enabled) OnClick(EventArgs.Empty);
        }

        public ButtonKind Kind
        {
            get { return _kind; }
            set { _kind = value; Invalidate(); }
        }

        public int Radius = 6;
        public Color ChipColor = Color.Empty;

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = UiFonts.Body;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _down = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            // Click 由 Control 的标准点击处理触发，这里不能再手动调用，否则一次点击会触发两次
            _down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill = p.Surface;
            Color border = p.BorderStrong;
            Color text = p.Text;

            switch (Kind)
            {
                case ButtonKind.Primary:
                    fill = _down ? p.AccentPressed : (_hover ? p.AccentHover : p.Accent);
                    border = fill;
                    text = p.OnAccent;
                    break;
                case ButtonKind.Danger:
                    fill = _down ? Theme.Mix(p.Danger, Color.Black, 0.15) : (_hover ? Theme.Mix(p.Danger, Color.Black, 0.08) : p.Danger);
                    border = fill;
                    text = Color.White;
                    break;
                case ButtonKind.Ghost:
                    fill = _hover ? p.Hover : (ChipColor.IsEmpty ? p.Surface : ChipColor);
                    border = _hover ? p.Border : (ChipColor.IsEmpty ? p.Surface : ChipColor);
                    text = p.TextMuted;
                    break;
                default:
                    fill = _hover ? p.Hover : p.Surface;
                    border = _hover ? p.BorderStrong : p.Border;
                    text = p.Text;
                    break;
            }

            if (!Enabled)
            {
                fill = Kind == ButtonKind.Ghost ? (ChipColor.IsEmpty ? p.Surface : ChipColor) : Theme.Mix(p.Surface, p.Border, 0.35);
                border = Theme.Mix(p.Border, p.Surface, 0.3);
                text = p.TextMuted;
            }

            using (GraphicsPath path = RoundedRect(rect, UiMetrics.S(Radius)))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            if (Focused && Enabled && Kind == ButtonKind.Ghost)
            {
                using (GraphicsPath path = RoundedRect(rect, UiMetrics.S(Radius)))
                using (Pen pen = new Pen(p.Accent) { DashStyle = DashStyle.Dot })
                    g.DrawPath(pen, path);
            }

            int pad = UiMetrics.S(10);
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(pad, 0, Width - pad * 2, Height), text, flags);
        }

        internal static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class IconButton : Control
    {
        private bool _hover;
        private bool _down;
        public string Glyph = "\uE706";

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _down = true;
            Focus();
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            if (_hover || _down)
            {
                using (GraphicsPath path = ModernButton.RoundedRect(rect, UiMetrics.S(6)))
                using (SolidBrush brush = new SolidBrush(_down ? p.Border : p.Hover))
                    g.FillPath(brush, path);
            }
            using (Font font = new Font("Segoe MDL2 Assets", 11f, FontStyle.Regular, GraphicsUnit.Point))
            {
                TextRenderer.DrawText(g, Glyph, font, ClientRectangle, p.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }
    }

    public class ModernCheckBox : Control
    {
        private bool _checked;
        private bool _hover;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                OnCheckedChanged(EventArgs.Empty);
            }
        }

        public event EventHandler CheckedChanged;

        public ModernCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = UiFonts.Body;
            Height = UiMetrics.S(26);
        }

        protected virtual void OnCheckedChanged(EventArgs e)
        {
            if (CheckedChanged != null) CheckedChanged(this, e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled) Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int box = UiMetrics.S(18);
            int top = (Height - box) / 2;
            Rectangle boxRect = new Rectangle(UiMetrics.S(2), top, box, box);

            Color fill = Checked ? p.Accent : (_hover ? p.Hover : p.Surface);
            Color border = Checked ? p.Accent : p.BorderStrong;
            using (GraphicsPath path = ModernButton.RoundedRect(boxRect, UiMetrics.S(4)))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            if (Checked)
            {
                using (Pen pen = new Pen(p.OnAccent, UiMetrics.SF(1.8f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    Point[] pts = new Point[]
                    {
                        new Point(boxRect.Left + UiMetrics.S(4), boxRect.Top + UiMetrics.S(9)),
                        new Point(boxRect.Left + UiMetrics.S(8), boxRect.Top + UiMetrics.S(13)),
                        new Point(boxRect.Left + UiMetrics.S(14), boxRect.Top + UiMetrics.S(5))
                    };
                    g.DrawLines(pen, pts);
                }
            }

            int textLeft = boxRect.Right + UiMetrics.S(8);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(textLeft, 0, Width - textLeft, Height), p.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    public class ModernProgressBar : Control
    {
        private double _value;
        public bool ShowText = false;

        public double Value
        {
            get { return _value; }
            set
            {
                double v = Math.Max(0, Math.Min(100, value));
                if (Math.Abs(v - _value) < 0.01) return;
                _value = v;
                Invalidate();
            }
        }

        public ModernProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = UiMetrics.S(6);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Height / 2;
            using (GraphicsPath path = ModernButton.RoundedRect(rect, radius))
            using (SolidBrush brush = new SolidBrush(p.Track))
                g.FillPath(brush, path);

            int fillWidth = (int)Math.Round((Width - 1) * _value / 100.0);
            if (fillWidth > 0)
            {
                if (fillWidth < Height) fillWidth = Height;
                Rectangle fillRect = new Rectangle(0, 0, fillWidth, Height - 1);
                using (GraphicsPath path = ModernButton.RoundedRect(fillRect, radius))
                using (SolidBrush brush = new SolidBrush(p.Accent))
                    g.FillPath(brush, path);
            }

            if (ShowText && Height >= UiMetrics.S(16))
            {
                TextRenderer.DrawText(g, ((int)Math.Round(_value)) + "%", UiFonts.Small, ClientRectangle, p.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    public class CardPanel : Panel
    {
        public int Radius = 10;
        public Color FillColor = Color.Empty;
        public Color BorderColor = Color.Empty;
        public bool DrawBorder = true;

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = FillColor.IsEmpty ? p.Surface : FillColor;
            using (GraphicsPath path = ModernButton.RoundedRect(rect, UiMetrics.S(Radius)))
            using (SolidBrush brush = new SolidBrush(fill))
                g.FillPath(brush, path);

            if (DrawBorder)
            {
                using (GraphicsPath path = ModernButton.RoundedRect(rect, UiMetrics.S(Radius)))
                using (Pen pen = new Pen(BorderColor.IsEmpty ? p.Border : BorderColor))
                    g.DrawPath(pen, path);
            }
        }
    }
}
