using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ClickerCn
{
    internal static class Draw
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>圆角卡片：填充 + 细边框 + 顶部高光。</summary>
    internal sealed class UiCard : Panel
    {
        public Color Fill = Color.FromArgb(17, 26, 46);
        public Color BorderColor = Color.FromArgb(36, 52, 79);
        public int Radius = 12;

        public UiCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(11, 18, 32);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Draw.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, path);
                using (Pen p = new Pen(BorderColor)) g.DrawPath(p, path);
            }

            using (Pen hi = new Pen(Color.FromArgb(22, 255, 255, 255)))
            {
                g.DrawLine(hi, Radius, 1, Width - Radius - 1, 1);
            }
        }
    }

    /// <summary>圆角按钮：支持纯色/渐变、选中态、禁用态。</summary>
    internal sealed class UiButton : Button
    {
        public Color Normal = Color.FromArgb(37, 99, 235);
        public Color Normal2 = Color.FromArgb(59, 130, 246);
        public Color Hover = Color.FromArgb(59, 130, 246);
        public Color Pressed = Color.FromArgb(29, 78, 216);
        public Color Disabled = Color.FromArgb(26, 34, 51);
        public Color TextColor = Color.White;
        public Color DisabledText = Color.FromArgb(110, 124, 148);
        public bool Gradient = true;
        public int Radius = 10;
        public bool Selected;

        private bool over;
        private bool down;

        public UiButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            UseVisualStyleBackColor = false;
            SetStyle(ControlStyles.Selectable, true);
        }

        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color c1;
            Color c2 = Color.Empty;

            if (!Enabled)
            {
                c1 = Disabled;
            }
            else if (Selected)
            {
                c1 = Color.FromArgb(37, 99, 235);
                c2 = Color.FromArgb(59, 130, 246);
            }
            else if (down)
            {
                c1 = Pressed;
            }
            else if (over)
            {
                c1 = Hover;
            }
            else
            {
                c1 = Normal;
                if (Gradient) c2 = Normal2;
            }

            using (GraphicsPath path = Draw.Round(r, Radius))
            {
                if (c2 != Color.Empty && !c1.Equals(c2))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(
                        new Rectangle(0, 0, 1, Math.Max(1, Height)), c1, c2, LinearGradientMode.Vertical))
                    {
                        g.FillPath(b, path);
                    }
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(c1)) g.FillPath(b, path);
                }
            }

            Color fg = !Enabled ? DisabledText : (Selected ? Color.White : TextColor);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>圆角输入框：外层画圆角底和边框，内部是无边框 TextBox。</summary>
    internal sealed class UiField : Panel
    {
        public TextBox Box;
        public Color Fill = Color.FromArgb(13, 22, 42);
        public Color BorderColor = Color.FromArgb(42, 58, 86);
        public Color FocusColor = Color.FromArgb(59, 130, 246);
        public int Radius = 8;

        public UiField()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(17, 26, 46);

            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Fill;
            Box.ForeColor = Color.FromArgb(234, 240, 255);
            Controls.Add(Box);

            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            Box.EnabledChanged += delegate { Invalidate(); };
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Box == null) return;
            int pad = Math.Max(5, Height / 5);
            int h = Box.PreferredHeight;
            Box.SetBounds(pad, Math.Max(0, (Height - h) / 2), Math.Max(10, Width - pad * 2), h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);

            bool on = Box != null && Box.Enabled;
            bool focused = Box != null && Box.Focused && on;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill = on ? Fill : Color.FromArgb(19, 26, 42);
            Color border = !on ? Color.FromArgb(32, 44, 66) : (focused ? FocusColor : BorderColor);

            using (GraphicsPath path = Draw.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = new Pen(border)) g.DrawPath(p, path);
            }
        }
    }

    /// <summary>自绘滑块：渐变填充 + 圆形滑块。</summary>
    internal sealed class UiSlider : Control
    {
        public Color TrackColor = Color.FromArgb(30, 41, 59);
        public Color FillStart = Color.FromArgb(37, 99, 235);
        public Color FillEnd = Color.FromArgb(96, 165, 250);
        public Color ThumbColor = Color.White;
        public Color ThumbRing = Color.FromArgb(59, 130, 246);
        public int SmallChange = 1;
        public int LargeChange = 10;

        private int min = 1;
        private int max = 100;
        private int val = 1;
        private bool dragging;

        public event EventHandler ValueChanged;

        public UiSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Height = 32;
        }

        public int Minimum
        {
            get { return min; }
            set
            {
                min = value;
                if (val < min) Value = min;
                Invalidate();
            }
        }

        public int Maximum
        {
            get { return max; }
            set
            {
                max = Math.Max(value, min + 1);
                if (val > max) Value = max;
                Invalidate();
            }
        }

        public int Value
        {
            get { return val; }
            set
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v == val) return;
                val = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        private int ThumbRadius { get { return Math.Max(7, Height / 4); } }
        private int TrackHeight { get { return Math.Max(4, Height / 8); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);

            int r = ThumbRadius;
            int th = TrackHeight;
            int cy = Height / 2;
            int left = r;
            int right = Width - r;
            if (right <= left) return;

            double p = max > min ? (double)(val - min) / (max - min) : 0;
            int tx = left + (int)Math.Round((right - left) * p);

            Rectangle groove = new Rectangle(left, cy - th / 2, right - left, th);
            using (GraphicsPath path = Draw.Round(groove, th))
            using (SolidBrush b = new SolidBrush(Enabled ? TrackColor : Color.FromArgb(24, 32, 48)))
            {
                g.FillPath(b, path);
            }

            if (tx > left + 1)
            {
                Rectangle fill = new Rectangle(left, cy - th / 2, tx - left, th);
                using (GraphicsPath path = Draw.Round(fill, th))
                using (LinearGradientBrush b = new LinearGradientBrush(
                    new Rectangle(left, cy - th, Math.Max(1, tx - left), th * 2), FillStart, FillEnd,
                    LinearGradientMode.Horizontal))
                {
                    g.FillPath(b, path);
                }
            }

            using (SolidBrush b = new SolidBrush(Enabled ? ThumbRing : Color.FromArgb(60, 74, 100)))
            {
                g.FillEllipse(b, tx - r, cy - r, r * 2, r * 2);
            }
            int inner = Math.Max(3, r - 4);
            using (SolidBrush b = new SolidBrush(Enabled ? ThumbColor : Color.FromArgb(140, 150, 170)))
            {
                g.FillEllipse(b, tx - inner, cy - inner, inner * 2, inner * 2);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (!Enabled) return;
            dragging = true;
            SetFromX(e.X);
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) SetFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (!Enabled) return;
            Value += e.Delta > 0 ? SmallChange : -SmallChange;
            base.OnMouseWheel(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled)
            {
                if (e.KeyCode == Keys.Left) Value -= SmallChange;
                else if (e.KeyCode == Keys.Right) Value += SmallChange;
            }
            base.OnKeyDown(e);
        }

        private void SetFromX(int x)
        {
            int r = ThumbRadius;
            int left = r;
            int right = Width - r;
            if (right <= left) return;
            double p = (double)(x - left) / (right - left);
            if (p < 0) p = 0;
            if (p > 1) p = 1;
            Value = min + (int)Math.Round(p * (max - min));
        }
    }
}
