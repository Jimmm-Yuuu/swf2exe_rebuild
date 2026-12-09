using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SwfToExe.Ui
{
    // 轻量下拉选择：自绘外观，避免系统 ComboBox 在深色主题和高 DPI 下样式不一致
    public class ModernSelect : Control
    {
        private readonly List<string> _items = new List<string>();
        private int _selectedIndex = -1;
        private bool _hover;
        private SelectPopup _popup;

        public event EventHandler SelectedIndexChanged;

        public ModernSelect()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = UiFonts.Body;
            Height = UiMetrics.S(34);
        }

        public int ItemCount
        {
            get { return _items.Count; }
        }

        public IList<string> Items
        {
            get { return _items; }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int index = value < -1 ? -1 : (value >= _items.Count ? _items.Count - 1 : value);
                if (index == _selectedIndex) return;
                _selectedIndex = index;
                Invalidate();
                OnSelectedIndexChanged(EventArgs.Empty);
            }
        }

        public string SelectedText
        {
            get { return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : ""; }
        }

        public void ClearItems()
        {
            _items.Clear();
            _selectedIndex = -1;
            Invalidate();
        }

        public void AddItem(string text)
        {
            _items.Add(text ?? "");
            if (_selectedIndex < 0) _selectedIndex = 0;
            Invalidate();
        }

        public void InsertItem(int index, string text)
        {
            if (index < 0 || index > _items.Count) index = _items.Count;
            _items.Insert(index, text ?? "");
            if (_selectedIndex < 0) _selectedIndex = 0;
            else if (index <= _selectedIndex) _selectedIndex++;
            Invalidate();
        }

        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            if (SelectedIndexChanged != null) SelectedIndexChanged(this, e);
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled) TogglePopup();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
            {
                MoveSelection(e.KeyCode == Keys.Down ? 1 : -1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                TogglePopup();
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

        private void MoveSelection(int delta)
        {
            if (_items.Count == 0) return;
            int index = _selectedIndex + delta;
            if (index < 0) index = 0;
            if (index >= _items.Count) index = _items.Count - 1;
            SelectedIndex = index;
        }

        private void TogglePopup()
        {
            if (_items.Count == 0) return;
            if (_popup != null)
            {
                ClosePopup();
                return;
            }
            _popup = new SelectPopup(this, _items, _selectedIndex);
            _popup.FormClosed += delegate { _popup = null; Invalidate(); };
            _popup.Show(this);
            _popup.SelectIndex(_selectedIndex);
        }

        private void ClosePopup()
        {
            if (_popup == null) return;
            SelectPopup popup = _popup;
            _popup = null;
            popup.Close();
        }

        internal void CommitSelection(int index)
        {
            _popup = null;
            SelectedIndex = index;
            Focus();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : p.Surface);

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = ModernButton.RoundedRect(rect, UiMetrics.S(6)))
            {
                using (SolidBrush brush = new SolidBrush(_hover && Enabled ? Theme.Mix(p.SurfaceAlt, p.Border, 0.25) : p.SurfaceAlt))
                    g.FillPath(brush, path);
                using (Pen pen = new Pen(Focused ? p.Accent : p.BorderStrong))
                    g.DrawPath(pen, path);
            }

            int arrowWidth = UiMetrics.S(28);
            Rectangle arrowRect = new Rectangle(Width - arrowWidth, 0, arrowWidth, Height);
            using (Font iconFont = new Font("Segoe MDL2 Assets", UiMetrics.SF(9f), FontStyle.Regular, GraphicsUnit.Point))
            {
                TextRenderer.DrawText(g, "\uE70D", iconFont, arrowRect, p.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            Rectangle textRect = new Rectangle(UiMetrics.S(12), 0, Width - arrowWidth - UiMetrics.S(16), Height);
            TextRenderer.DrawText(g, SelectedText, Font, textRect, p.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClosePopup();
            base.Dispose(disposing);
        }

        private sealed class SelectPopup : Form
        {
            private readonly ModernSelect _owner;
            private readonly List<string> _items;
            private int _hover;
            private readonly int _rowHeight;
            private readonly int _pad;

            public SelectPopup(ModernSelect owner, List<string> items, int selected)
            {
                _owner = owner;
                _items = items;
                _hover = selected;
                _rowHeight = UiMetrics.S(34);
                _pad = UiMetrics.S(4);

                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = Theme.P.Surface;
                DoubleBuffered = true;
                KeyPreview = true;
                AutoScaleMode = AutoScaleMode.None;

                int width = Math.Max(owner.Width, UiMetrics.S(160));
                int height = Math.Min(_items.Count * _rowHeight + _pad * 2, UiMetrics.S(320));
                Point origin = owner.PointToScreen(new Point(0, owner.Height + UiMetrics.S(2)));
                Rectangle working = Screen.FromControl(owner).WorkingArea;
                if (origin.Y + height > working.Bottom) origin.Y = owner.PointToScreen(Point.Empty).Y - height - UiMetrics.S(2);
                if (origin.X + width > working.Right) origin.X = working.Right - width;
                if (origin.X < working.Left) origin.X = working.Left;
                Bounds = new Rectangle(origin, new Size(width, height));
            }

            public void SelectIndex(int index)
            {
                if (index >= 0 && index < _items.Count) _hover = index;
                Invalidate();
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                Activate();
            }

            protected override void OnDeactivate(EventArgs e)
            {
                base.OnDeactivate(e);
                Close();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Palette p = Theme.P;
                Graphics g = e.Graphics;
                g.Clear(p.Surface);
                for (int i = 0; i < _items.Count; i++)
                {
                    Rectangle row = new Rectangle(_pad, _pad + i * _rowHeight, ClientSize.Width - _pad * 2, _rowHeight);
                    if (i == _hover)
                    {
                        using (GraphicsPath path = ModernButton.RoundedRect(row, UiMetrics.S(6)))
                        using (SolidBrush brush = new SolidBrush(p.Selected)) g.FillPath(brush, path);
                    }
                    Color color = i == _owner.SelectedIndex ? p.Accent : p.Text;
                    TextRenderer.DrawText(g, _items[i], _owner.Font, new Rectangle(row.Left + UiMetrics.S(10), row.Top, row.Width - UiMetrics.S(16), row.Height), color,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                }
                using (Pen pen = new Pen(p.BorderStrong)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                int index = (e.Y - _pad) / _rowHeight;
                if (index < 0 || index >= _items.Count) index = -1;
                if (index != _hover)
                {
                    _hover = index;
                    Invalidate();
                }
                base.OnMouseMove(e);
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                int index = (e.Y - _pad) / _rowHeight;
                if (index >= 0 && index < _items.Count)
                {
                    _owner.CommitSelection(index);
                    Close();
                }
                base.OnMouseClick(e);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Down) { if (_hover < _items.Count - 1) _hover++; Invalidate(); e.Handled = true; }
                else if (e.KeyCode == Keys.Up) { if (_hover > 0) _hover--; Invalidate(); e.Handled = true; }
                else if (e.KeyCode == Keys.Enter)
                {
                    if (_hover >= 0) _owner.CommitSelection(_hover);
                    Close();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    Close();
                    e.Handled = true;
                }
                base.OnKeyDown(e);
            }
        }
    }
}
