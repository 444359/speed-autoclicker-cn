using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClickerCn
{
    /// <summary>瞄准命中的可视化框：置顶、鼠标穿透、不可交互。</summary>
    internal sealed class AimOverlay : Form
    {
        private Rectangle target = Rectangle.Empty;
        private int margin = 5;

        public AimOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            Size = new Size(10, 10);
            Visible = false;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000020;   // WS_EX_TRANSPARENT
                cp.ExStyle |= 0x00080000;   // WS_EX_LAYERED
                cp.ExStyle |= 0x08000000;   // WS_EX_NOACTIVATE
                return cp;
            }
        }

        /// <summary>显示一个框（屏幕坐标）。rect 为空则隐藏。</summary>
        public void ShowAt(Rectangle rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                HideFrame();
                return;
            }

            target = rect;
            Bounds = new Rectangle(
                rect.X - margin,
                rect.Y - margin,
                rect.Width + margin * 2,
                rect.Height + margin * 2);

            if (!Visible) Show();
            Invalidate();
        }

        public void HideFrame()
        {
            target = Rectangle.Empty;
            if (Visible) Hide();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (target.Width <= 0 || target.Height <= 0) return;

            Rectangle local = new Rectangle(
                margin,
                margin,
                ClientSize.Width - margin * 2,
                ClientSize.Height - margin * 2);

            using (Pen pen = new Pen(Color.FromArgb(59, 130, 246), 3f))
            {
                e.Graphics.DrawRectangle(pen, local.X, local.Y, local.Width - 1, local.Height - 1);
            }
        }
    }
}
