using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SwfToExe.Ui
{
    public enum ItemState
    {
        Waiting,
        Converting,
        Done,
        Failed,
        Skipped,
        Cancelled
    }

    public sealed class FileEntry
    {
        public string Path;
        public string FileName;
        public long Size;
        public string TargetPath;
        public ItemState State = ItemState.Waiting;
        public string Message = "";
    }

    public class FileListView : Control
    {
        private readonly List<FileEntry> _items = new List<FileEntry>();
        private readonly List<int> _selection = new List<int>();
        private readonly VScrollBar _scrollbar;
        private readonly ToolTip _tip;
        private int _anchor = -1;
        private int _hover = -1;
        private bool _dragActive;
        private Font _fontBody;
        private Font _fontSmall;
        private Font _fontStrong;

        public event EventHandler SelectionChanged;
        public event EventHandler RemoveRequested;
        public event EventHandler RevealRequested;
        public event Action<int> RowRemoveRequested;

        public FileListView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            RefreshFonts();

            _scrollbar = new VScrollBar();
            _scrollbar.Visible = false;
            _scrollbar.ValueChanged += delegate
            {
                Invalidate();
            };
            Controls.Add(_scrollbar);

            _tip = new ToolTip();
            _tip.InitialDelay = 350;
            _tip.ReshowDelay = 80;
            _tip.AutoPopDelay = 12000;
            _tip.ShowAlways = true;
        }

        public void RefreshFonts()
        {
            Font body = UiFonts.Body;
            Font small = UiFonts.Small;
            Font strong = UiFonts.Strong;
            if (_fontBody != null) _fontBody.Dispose();
            if (_fontSmall != null) _fontSmall.Dispose();
            if (_fontStrong != null) _fontStrong.Dispose();
            _fontBody = body;
            _fontSmall = small;
            _fontStrong = strong;
            Invalidate();
        }

        public IList<FileEntry> Items
        {
            get { return _items; }
        }

        public int Count
        {
            get { return _items.Count; }
        }

        public FileEntry this[int index]
        {
            get { return _items[index]; }
        }

        public bool DragActive
        {
            get { return _dragActive; }
            set
            {
                if (_dragActive == value) return;
                _dragActive = value;
                Invalidate();
            }
        }

        public int[] SelectedIndexes()
        {
            _selection.Sort();
            return _selection.ToArray();
        }

        public int SelectedCount
        {
            get { return _selection.Count; }
        }

        private int HeaderHeight
        {
            get { return UiMetrics.S(34); }
        }

        private int RowHeight
        {
            get { return UiMetrics.S(76); }
        }

        private int ScrollbarWidth
        {
            get { return _scrollbar.Visible ? UiMetrics.S(16) : 0; }
        }

        public int AddFile(string path, long size)
        {
            FileEntry entry = new FileEntry();
            entry.Path = path;
            entry.FileName = System.IO.Path.GetFileName(path);
            entry.Size = size;
            _items.Add(entry);
            UpdateScrollbar();
            Invalidate();
            return _items.Count - 1;
        }

        public void ClearItems()
        {
            _items.Clear();
            _selection.Clear();
            _anchor = -1;
            _hover = -1;
            UpdateScrollbar();
            Invalidate();
            RaiseSelectionChanged();
        }

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            _items.RemoveAt(index);
            List<int> keep = new List<int>();
            foreach (int i in _selection)
            {
                if (i < index) keep.Add(i);
                else if (i > index) keep.Add(i - 1);
            }
            _selection.Clear();
            _selection.AddRange(keep);
            if (_anchor >= _items.Count) _anchor = _items.Count - 1;
            if (_hover >= _items.Count) _hover = _items.Count - 1;
            UpdateScrollbar();
            Invalidate();
            RaiseSelectionChanged();
        }

        public void SetState(int index, ItemState state, string message)
        {
            if (index < 0 || index >= _items.Count) return;
            _items[index].State = state;
            _items[index].Message = message ?? "";
            InvalidateRow(index);
        }

        public void SetTarget(int index, string target)
        {
            if (index < 0 || index >= _items.Count) return;
            _items[index].TargetPath = target;
        }

        public void InvalidateRow(int index)
        {
            int top = HeaderHeight + index * RowHeight - ScrollOffset;
            Rectangle rect = new Rectangle(0, top, Width, RowHeight);
            Invalidate(rect);
        }

        public void SelectAll()
        {
            _selection.Clear();
            for (int i = 0; i < _items.Count; i++) _selection.Add(i);
            Invalidate();
            RaiseSelectionChanged();
        }

        public void SelectNone()
        {
            _selection.Clear();
            Invalidate();
            RaiseSelectionChanged();
        }

        private int ScrollOffset
        {
            get { return _scrollbar.Visible ? _scrollbar.Value : 0; }
        }

        private void UpdateScrollbar()
        {
            int viewHeight = Height - HeaderHeight;
            int content = _items.Count * RowHeight;
            bool need = content > viewHeight && viewHeight > 0;
            if (need)
            {
                _scrollbar.Bounds = new Rectangle(Width - UiMetrics.S(15), HeaderHeight, UiMetrics.S(14), viewHeight);
                _scrollbar.Minimum = 0;
                _scrollbar.Maximum = Math.Max(0, content - 1);
                _scrollbar.LargeChange = Math.Max(1, viewHeight);
                _scrollbar.SmallChange = RowHeight;
                _scrollbar.Visible = true;
                int max = Math.Max(0, content - viewHeight);
                if (_scrollbar.Value > max) _scrollbar.Value = max;
            }
            else
            {
                _scrollbar.Visible = false;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScrollbar();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.P;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(p.Surface);

            int header = HeaderHeight;
            int pad = UiMetrics.S(16);
            int statusWidth = UiMetrics.S(92);
            int sizeWidth = UiMetrics.S(92);
            int scrollW = ScrollbarWidth;
            int removeWidth = UiMetrics.S(34);
            int nameLeft = pad + UiMetrics.S(42);
            int nameWidth = Math.Max(UiMetrics.S(80), Width - nameLeft - sizeWidth - statusWidth - removeWidth - scrollW - pad);

            int top = header;
            int viewHeight = Height - header;
            g.SetClip(new Rectangle(0, top, Width, viewHeight));
            int offset = ScrollOffset;
            int first = Math.Max(0, offset / RowHeight);
            int last = Math.Min(_items.Count - 1, (offset + viewHeight) / RowHeight + 1);

            for (int i = first; i <= last; i++)
            {
                Rectangle row = new Rectangle(0, top + i * RowHeight - offset, Width - scrollW, RowHeight);
                DrawRow(g, i, row, pad, sizeWidth, statusWidth, removeWidth, nameLeft, nameWidth);
            }
            g.ResetClip();

            if (_dragActive)
            {
                Rectangle banner = new Rectangle(pad, header + UiMetrics.S(8), Width - scrollW - pad * 2, UiMetrics.S(40));
                using (GraphicsPath path = ModernButton.RoundedRect(banner, UiMetrics.S(8)))
                using (SolidBrush brush = new SolidBrush(Theme.Mix(p.Surface, p.Accent, 0.10)))
                using (Pen pen = new Pen(p.Accent) { DashStyle = DashStyle.Dash })
                {
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }
                TextRenderer.DrawText(g, L.T("status.dropHint"), _fontStrong, banner, p.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            // 表头最后绘制并填充背景，避免滚动时行文字压到表头上
            using (SolidBrush headerBrush = new SolidBrush(p.Surface))
                g.FillRectangle(headerBrush, 0, 0, Width, header);
            TextRenderer.DrawText(g, L.T("list.name"), _fontSmall, new Rectangle(nameLeft, 0, nameWidth, header), p.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, L.T("list.size"), _fontSmall, new Rectangle(Width - scrollW - removeWidth - statusWidth - sizeWidth, 0, sizeWidth - pad / 2, header), p.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, L.T("list.status"), _fontSmall, new Rectangle(Width - scrollW - removeWidth - statusWidth, 0, statusWidth - pad, header), p.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            using (Pen pen = new Pen(p.Border))
                g.DrawLine(pen, 0, header - 1, Width - scrollW, header - 1);
        }

        private void DrawRow(Graphics g, int index, Rectangle row, int pad, int sizeWidth, int statusWidth, int removeWidth, int nameLeft, int nameWidth)
        {
            Palette p = Theme.P;
            FileEntry entry = _items[index];
            bool selected = _selection.Contains(index);
            bool hover = _hover == index;

            if (selected)
            {
                Rectangle fill = new Rectangle(row.Left + UiMetrics.S(6), row.Top + UiMetrics.S(3), row.Width - UiMetrics.S(12), row.Height - UiMetrics.S(6));
                using (GraphicsPath path = ModernButton.RoundedRect(fill, UiMetrics.S(6)))
                using (SolidBrush brush = new SolidBrush(p.Selected)) g.FillPath(brush, path);
                using (GraphicsPath path = ModernButton.RoundedRect(new Rectangle(fill.Left + UiMetrics.S(2), fill.Top + UiMetrics.S(10), UiMetrics.S(3), fill.Height - UiMetrics.S(20)), UiMetrics.S(2)))
                using (SolidBrush brush = new SolidBrush(p.Accent)) g.FillPath(brush, path);
            }
            else if (hover)
            {
                Rectangle fill = new Rectangle(row.Left + UiMetrics.S(6), row.Top + UiMetrics.S(3), row.Width - UiMetrics.S(12), row.Height - UiMetrics.S(6));
                using (GraphicsPath path = ModernButton.RoundedRect(fill, UiMetrics.S(6)))
                using (SolidBrush brush = new SolidBrush(p.Hover)) g.FillPath(brush, path);
            }

            // 文件图标与两行路径
            int iconSize = UiMetrics.S(30);
            Rectangle icon = new Rectangle(row.Left + pad, row.Top + UiMetrics.S(9), iconSize, iconSize);
            using (GraphicsPath path = ModernButton.RoundedRect(icon, UiMetrics.S(8)))
            using (SolidBrush brush = new SolidBrush(Theme.Mix(p.Surface, p.Accent, selected ? 0.18 : 0.10)))
                g.FillPath(brush, path);
            Point[] play = new Point[]
            {
                new Point(icon.Left + UiMetrics.S(11), icon.Top + UiMetrics.S(9)),
                new Point(icon.Left + UiMetrics.S(11), icon.Bottom - UiMetrics.S(9)),
                new Point(icon.Right - UiMetrics.S(8), icon.Top + iconSize / 2)
            };
            using (SolidBrush brush = new SolidBrush(p.Accent)) g.FillPolygon(brush, play);

            int nameTop = row.Top + UiMetrics.S(7);
            TextRenderer.DrawText(g, entry.FileName, _fontStrong,
                new Rectangle(nameLeft, nameTop, nameWidth, UiMetrics.S(22)), p.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            string sourceLabel = L.T("row.source");
            string targetLabel = L.T("row.target");
            int labelWidth = 0;
            labelWidth = Math.Max(labelWidth, TextRenderer.MeasureText(sourceLabel, _fontSmall).Width);
            labelWidth = Math.Max(labelWidth, TextRenderer.MeasureText(targetLabel, _fontSmall).Width);
            labelWidth += UiMetrics.S(6);

            DrawPathLine(g, nameLeft, nameTop + UiMetrics.S(25), nameWidth, labelWidth, sourceLabel,
                string.IsNullOrEmpty(entry.Path) ? "—" : entry.Path, p.TextMuted, p.TextMuted);
            DrawPathLine(g, nameLeft, nameTop + UiMetrics.S(44), nameWidth, labelWidth, targetLabel,
                string.IsNullOrEmpty(entry.TargetPath) ? "—" : entry.TargetPath, p.TextMuted, p.Text);

            int centerTop = row.Top + (row.Height - UiMetrics.S(20)) / 2;
            string size = FormatSize(entry.Size);
            int statusLeft = row.Right - removeWidth - statusWidth;
            TextRenderer.DrawText(g, size, _fontBody, new Rectangle(statusLeft - sizeWidth, centerTop, sizeWidth - UiMetrics.S(10), UiMetrics.S(20)), p.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            string status = L.T(StateKey(entry.State));
            Color statusColor = StateColor(entry.State);
            TextRenderer.DrawText(g, status, _fontBody, new Rectangle(statusLeft, centerTop, statusWidth - pad, UiMetrics.S(20)), statusColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // 每行右侧独立的移除按钮
            Rectangle removeRect = RowRemoveBounds(row, removeWidth);
            Color removeColor = hover ? p.Danger : p.TextMuted;
            int cross = UiMetrics.S(4);
            using (Pen pen = new Pen(removeColor))
            {
                g.DrawLine(pen, removeRect.Left + cross, removeRect.Top + cross, removeRect.Right - cross, removeRect.Bottom - cross);
                g.DrawLine(pen, removeRect.Right - cross, removeRect.Top + cross, removeRect.Left + cross, removeRect.Bottom - cross);
            }

            using (Pen pen = new Pen(p.Border))
                g.DrawLine(pen, row.Left + pad, row.Bottom - 1, row.Right - pad, row.Bottom - 1);
        }

        private void DrawPathLine(Graphics g, int left, int top, int width, int labelWidth, string label, string text, Color labelColor, Color textColor)
        {
            Rectangle labelRect = new Rectangle(left, top, labelWidth, UiMetrics.S(17));
            TextRenderer.DrawText(g, label, _fontSmall, labelRect, labelColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, text, _fontSmall,
                new Rectangle(left + labelWidth, top, Math.Max(UiMetrics.S(40), width - labelWidth), UiMetrics.S(17)), textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        private Rectangle RowRemoveBounds(Rectangle row, int removeWidth)
        {
            int size = UiMetrics.S(14);
            return new Rectangle(row.Right - removeWidth + (removeWidth - size) / 2, row.Top + (row.Height - size) / 2, size, size);
        }

        public static string StateKey(ItemState state)
        {
            switch (state)
            {
                case ItemState.Converting: return "state.converting";
                case ItemState.Done: return "state.done";
                case ItemState.Failed: return "state.failed";
                case ItemState.Skipped: return "state.skipped";
                case ItemState.Cancelled: return "state.cancelled";
                default: return "state.waiting";
            }
        }

        private Color StateColor(ItemState state)
        {
            Palette p = Theme.P;
            switch (state)
            {
                case ItemState.Converting: return p.Accent;
                case ItemState.Done: return p.Success;
                case ItemState.Failed: return p.Danger;
                case ItemState.Skipped: return p.Warning;
                case ItemState.Cancelled: return p.TextMuted;
                default: return p.TextMuted;
            }
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            double kb = bytes / 1024.0;
            if (kb < 1024) return kb.ToString("0.#") + " KB";
            double mb = kb / 1024.0;
            if (mb < 1024) return mb.ToString("0.##") + " MB";
            return (mb / 1024.0).ToString("0.##") + " GB";
        }

        private int IndexAt(Point location)
        {
            if (location.Y < HeaderHeight) return -1;
            int offset = ScrollOffset;
            int index = (location.Y - HeaderHeight + offset) / RowHeight;
            if (index < 0 || index >= _items.Count) return -1;
            return index;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int index = IndexAt(e.Location);
            if (index >= 0)
            {
                if (e.Button == MouseButtons.Left)
                {
                    Rectangle row = new Rectangle(0, HeaderHeight + index * RowHeight - ScrollOffset, Width - ScrollbarWidth, RowHeight);
                    if (RowRemoveBounds(row, UiMetrics.S(34)).Contains(e.Location))
                    {
                        if (RowRemoveRequested != null) RowRemoveRequested(index);
                        return;
                    }

                    bool ctrl = (ModifierKeys & Keys.Control) == Keys.Control;
                    bool shift = (ModifierKeys & Keys.Shift) == Keys.Shift;
                    if (shift && _anchor >= 0)
                    {
                        SelectRange(_anchor, index, ctrl);
                    }
                    else if (ctrl)
                    {
                        if (_selection.Contains(index)) _selection.Remove(index);
                        else _selection.Add(index);
                        _anchor = index;
                        RaiseSelectionChanged();
                    }
                    else
                    {
                        _selection.Clear();
                        _selection.Add(index);
                        _anchor = index;
                        RaiseSelectionChanged();
                    }
                    Invalidate();
                }
                else if (e.Button == MouseButtons.Right && !_selection.Contains(index))
                {
                    _selection.Clear();
                    _selection.Add(index);
                    _anchor = index;
                    RaiseSelectionChanged();
                    Invalidate();
                }
            }
            base.OnMouseDown(e);
        }

        private void SelectRange(int from, int to, bool additive)
        {
            if (!additive) _selection.Clear();
            int start = Math.Min(from, to);
            int end = Math.Max(from, to);
            for (int i = start; i <= end; i++)
                if (!_selection.Contains(i)) _selection.Add(i);
            RaiseSelectionChanged();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = IndexAt(e.Location);
            if (index != _hover)
            {
                _hover = index;
                Invalidate();
                if (index >= 0)
                {
                    FileEntry entry = _items[index];
                    string text = L.T("row.source") + "  " + entry.Path + Environment.NewLine +
                                  L.T("row.target") + "  " + (string.IsNullOrEmpty(entry.TargetPath) ? "—" : entry.TargetPath);
                    if (!string.IsNullOrEmpty(entry.Message)) text += Environment.NewLine + entry.Message;
                    _tip.SetToolTip(this, text);
                }
                else
                {
                    _tip.SetToolTip(this, "");
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            int index = IndexAt(e.Location);
            if (index >= 0 && e.Button == MouseButtons.Left && RevealRequested != null)
                RevealRequested(this, EventArgs.Empty);
            base.OnMouseDoubleClick(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_scrollbar.Visible)
            {
                int delta = -Math.Sign(e.Delta) * RowHeight * 3;
                int next = _scrollbar.Value + delta;
                next = Math.Max(_scrollbar.Minimum, Math.Min(_scrollbar.Maximum - _scrollbar.LargeChange + 1, next));
                _scrollbar.Value = Math.Max(_scrollbar.Minimum, Math.Min(_scrollbar.Maximum - _scrollbar.LargeChange + 1, next));
                Invalidate();
            }
            base.OnMouseWheel(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_items.Count > 0)
            {
                if (e.Control && e.KeyCode == Keys.A)
                {
                    SelectAll();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Delete)
                {
                    if (RemoveRequested != null) RemoveRequested(this, EventArgs.Empty);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Up)
                {
                    MoveCurrent(-1);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Down)
                {
                    MoveCurrent(1);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Home)
                {
                    SetCurrent(0);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.End)
                {
                    SetCurrent(_items.Count - 1);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    if (RevealRequested != null) RevealRequested(this, EventArgs.Empty);
                    e.Handled = true;
                }
            }
            base.OnKeyDown(e);
        }

        private void MoveCurrent(int direction)
        {
            int current = _selection.Count > 0 ? _selection[_selection.Count - 1] : -1;
            SetCurrent(current + direction);
        }

        private void SetCurrent(int index)
        {
            if (index < 0) index = 0;
            if (index >= _items.Count) index = _items.Count - 1;
            _selection.Clear();
            _selection.Add(index);
            _anchor = index;
            EnsureVisible(index);
            RaiseSelectionChanged();
            Invalidate();
        }

        private void EnsureVisible(int index)
        {
            if (!_scrollbar.Visible) return;
            int viewHeight = Height - HeaderHeight;
            int top = index * RowHeight;
            int bottom = top + RowHeight;
            if (top < _scrollbar.Value) _scrollbar.Value = top;
            else if (bottom > _scrollbar.Value + viewHeight) _scrollbar.Value = Math.Min(_scrollbar.Maximum - _scrollbar.LargeChange + 1, bottom - viewHeight);
        }

        private void RaiseSelectionChanged()
        {
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Home || keyData == Keys.End) return true;
            return base.IsInputKey(keyData);
        }
    }
}
