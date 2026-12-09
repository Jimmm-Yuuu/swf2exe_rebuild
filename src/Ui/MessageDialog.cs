using System;
using System.Drawing;
using System.Windows.Forms;

namespace SwfToExe.Ui
{
    public enum DialogIcon
    {
        Info,
        Success,
        Warning,
        Error
    }

    public enum OverwriteAction
    {
        Overwrite,
        Skip,
        AutoRename
    }

    public sealed class OverwriteChoice
    {
        public OverwriteAction Action;
        public bool ApplyToAll;
    }

    public sealed class MessageDialog : Form
    {
        private enum DialogMode
        {
            Message,
            Confirm,
            Overwrite
        }

        private readonly DialogMode _mode;
        private readonly DialogIcon _icon;
        private readonly string _title;
        private readonly string _message;
        private readonly ModernCheckBox _applyAll;
        private readonly ModernButton _primary;
        private readonly ModernButton _secondary;
        private readonly ModernButton _tertiary;
        private readonly Font _titleFont;
        private readonly Font _bodyFont;
        private readonly Font _glyphFont;

        private MessageDialog(DialogMode mode, DialogIcon icon, string title, string message, string primaryText, string secondaryText, string tertiaryText)
        {
            _mode = mode;
            _icon = icon;
            _title = title ?? "";
            _message = message ?? "";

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

            int width = UiMetrics.S(540);
            int pad = UiMetrics.S(26);
            int iconSize = UiMetrics.S(40);
            int textLeft = pad + iconSize + UiMetrics.S(16);
            int textWidth = width - textLeft - pad;
            _titleFont = UiFonts.Strong;
            _bodyFont = UiFonts.Body;
            _glyphFont = new Font("Segoe MDL2 Assets", UiMetrics.SF(15f), FontStyle.Regular);
            Size measured = TextRenderer.MeasureText(_message, _bodyFont, new Size(textWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            int messageHeight = Math.Max(UiMetrics.S(30), measured.Height);

            int titleTop = UiMetrics.S(24);
            int messageTop = titleTop + UiMetrics.S(30);
            int buttonHeight = UiMetrics.S(38);
            int buttonTop = messageTop + messageHeight + UiMetrics.S(26);

            _primary = new ModernButton();
            _primary.Text = primaryText;
            _primary.Kind = mode == DialogMode.Overwrite ? ButtonKind.Secondary : ButtonKind.Primary;
            _primary.Height = buttonHeight;
            _primary.Click += delegate { Finish(mode == DialogMode.Message ? DialogResult.OK : DialogResult.Yes); };
            Controls.Add(_primary);

            _secondary = null;
            _tertiary = null;
            if (secondaryText != null)
            {
                _secondary = new ModernButton();
                _secondary.Text = secondaryText;
                _secondary.Kind = ButtonKind.Secondary;
                _secondary.Height = buttonHeight;
                _secondary.Click += delegate { Finish(mode == DialogMode.Message ? DialogResult.OK : DialogResult.No); };
                Controls.Add(_secondary);
            }
            if (tertiaryText != null)
            {
                _tertiary = new ModernButton();
                _tertiary.Text = tertiaryText;
                _tertiary.Kind = ButtonKind.Secondary;
                _tertiary.Height = buttonHeight;
                _tertiary.Click += delegate { Finish(DialogResult.Retry); };
                Controls.Add(_tertiary);
            }

            _applyAll = null;
            int buttonBottom = buttonTop + buttonHeight;
            if (mode == DialogMode.Overwrite)
            {
                _applyAll = new ModernCheckBox();
                _applyAll.Text = L.T("btn.applyAll");
                _applyAll.Width = UiMetrics.S(150);
                _applyAll.Height = UiMetrics.S(24);
                _applyAll.Location = new Point(pad, buttonTop + (buttonHeight - _applyAll.Height) / 2);
                Controls.Add(_applyAll);

                int total = UiMetrics.S(96) + UiMetrics.S(96) + UiMetrics.S(120) + UiMetrics.S(10) * 2;
                int x = width - pad - total;
                _tertiary.Location = new Point(x, buttonTop);
                _tertiary.Width = UiMetrics.S(120);
                _secondary.Location = new Point(x + UiMetrics.S(120) + UiMetrics.S(10), buttonTop);
                _secondary.Width = UiMetrics.S(96);
                _primary.Location = new Point(x + UiMetrics.S(120) + UiMetrics.S(96) + UiMetrics.S(20), buttonTop);
                _primary.Width = UiMetrics.S(96);
            }
            else
            {
                int primaryWidth = UiMetrics.S(104);
                int secondaryWidth = UiMetrics.S(104);
                int x = width - pad - primaryWidth - (secondaryText != null ? secondaryWidth + UiMetrics.S(10) : 0);
                if (_secondary != null)
                {
                    _secondary.Location = new Point(x, buttonTop);
                    _secondary.Width = secondaryWidth;
                    x += secondaryWidth + UiMetrics.S(10);
                }
                _primary.Location = new Point(x, buttonTop);
                _primary.Width = primaryWidth;
            }

            ClientSize = new Size(width, buttonBottom + UiMetrics.S(24));
            AcceptButton = _primary;
            CancelButton = _secondary;
            KeyDown += OnDialogKeyDown;

            _titleTop = titleTop;
            _iconSize = iconSize;
            _textLeft = textLeft;
            _textWidth = textWidth;
            _messageTop = messageTop;
            _messageHeight = messageHeight;
            _pad = pad;
        }

        private readonly int _titleTop;
        private readonly int _iconSize;
        private readonly int _textLeft;
        private readonly int _textWidth;
        private readonly int _messageTop;
        private readonly int _messageHeight;
        private readonly int _pad;

        public static void ShowMessage(IntPtr owner, DialogIcon icon, string title, string message)
        {
            using (MessageDialog dialog = new MessageDialog(DialogMode.Message, icon, title, message, L.T("btn.ok"), null, null))
                dialog.ShowDialog(OwnerOf(owner));
        }

        public static bool Confirm(IntPtr owner, DialogIcon icon, string title, string message, string yesText)
        {
            using (MessageDialog dialog = new MessageDialog(DialogMode.Confirm, icon, title, message, yesText, L.T("btn.cancel"), null))
                return dialog.ShowDialog(OwnerOf(owner)) == DialogResult.Yes;
        }

        public static OverwriteChoice AskOverwrite(IntPtr owner, string fileLabel)
        {
            using (MessageDialog dialog = new MessageDialog(DialogMode.Overwrite, DialogIcon.Warning,
                L.T("dialog.overwriteTitle"), L.F("dialog.overwriteMessage", fileLabel),
                L.T("btn.overwrite"), L.T("btn.skip"), L.T("btn.autoRename")))
            {
                DialogResult result = dialog.ShowDialog(OwnerOf(owner));
                if (result == DialogResult.Yes) return new OverwriteChoice { Action = OverwriteAction.Overwrite, ApplyToAll = dialog.ApplyAll };
                if (result == DialogResult.Retry) return new OverwriteChoice { Action = OverwriteAction.AutoRename, ApplyToAll = dialog.ApplyAll };
                return new OverwriteChoice { Action = OverwriteAction.Skip, ApplyToAll = dialog.ApplyAll };
            }
        }

        private bool ApplyAll
        {
            get { return _applyAll != null && _applyAll.Checked; }
        }

        private static Control OwnerOf(IntPtr handle)
        {
            if (handle == IntPtr.Zero) return null;
            Control control = Control.FromHandle(handle);
            return control;
        }

        private void Finish(DialogResult result)
        {
            DialogResult = result;
            Close();
        }

        private void OnDialogKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Finish(_mode == DialogMode.Message ? DialogResult.OK : DialogResult.Cancel);
                e.Handled = true;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _bodyFont.Dispose();
                _glyphFont.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Palette p = Theme.P;
            using (Pen pen = new Pen(p.BorderStrong))
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

            int iconSize = _iconSize;
            int iconTop = _titleTop - UiMetrics.S(4);
            Rectangle icon = new Rectangle(_pad, iconTop, iconSize, iconSize);
            Color color = IconColor(p);
            using (SolidBrush brush = new SolidBrush(Theme.Mix(p.Background, color, 0.12)))
                e.Graphics.FillEllipse(brush, icon);

            string glyph = IconGlyph();
            TextRenderer.DrawText(e.Graphics, glyph, _glyphFont, icon, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(e.Graphics, _title, _titleFont, new Rectangle(_textLeft, _titleTop, _textWidth, UiMetrics.S(26)), p.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, _message, _bodyFont, new Rectangle(_textLeft, _messageTop, _textWidth, _messageHeight), p.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        private string IconGlyph()
        {
            switch (_icon)
            {
                case DialogIcon.Success: return "\uE73E";
                case DialogIcon.Warning: return "\uE7BA";
                case DialogIcon.Error: return "\uEA39";
                default: return "\uE946";
            }
        }

        private Color IconColor(Palette p)
        {
            switch (_icon)
            {
                case DialogIcon.Success: return p.Success;
                case DialogIcon.Warning: return p.Warning;
                case DialogIcon.Error: return p.Danger;
                default: return p.Accent;
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            const int HTCLIENT = 1;
            const int HTCAPTION = 2;
            base.WndProc(ref m);
            if (m.Msg == WM_NCHITTEST && m.Result.ToInt32() == HTCLIENT)
            {
                Point screen = new Point(m.LParam.ToInt32() & 0xFFFF, (m.LParam.ToInt32() >> 16) & 0xFFFF);
                Point client = PointToClient(screen);
                if (client.Y < _titleTop + UiMetrics.S(20)) m.Result = (IntPtr)HTCAPTION;
            }
        }
    }
}
