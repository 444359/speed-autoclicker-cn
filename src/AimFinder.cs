using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ClickerCn
{
    /// <summary>
    /// 图像瞄准：抓屏 + 模板匹配（粗搜在 1/4 缩略图上，命中后再到原分辨率精修）。
    /// 只比较灰度，够用且快。
    /// </summary>
    internal sealed class AimFinder
    {
        private byte[] tplFull;
        private int tplW;
        private int tplH;
        private byte[] tplSmall;
        private int tplSW;
        private int tplSH;

        public string TemplatePath = "";
        public double Threshold = 0.85;
        public string LastError = "";
        public double LastScore;
        public long LastMs;

        public bool HasTemplate { get { return tplFull != null; } }

        public int TemplateWidth { get { return tplW; } }

        public int TemplateHeight { get { return tplH; } }

        public void Clear()
        {
            tplFull = null;
            tplSmall = null;
            TemplatePath = "";
            LastError = "";
        }

        public string Load(string path)
        {
            try
            {
                using (Bitmap src = new Bitmap(path))
                {
                    if (src.Width < 8 || src.Height < 8) return "图片太小（至少 8×8）";
                    if (src.Width > 900 || src.Height > 900) return "图片太大（建议不超过 900×900）";
                    tplW = src.Width;
                    tplH = src.Height;
                    tplFull = ToGray(src);
                    BuildSmall();
                    TemplatePath = path;
                    LastError = "";
                    return null;
                }
            }
            catch (Exception ex)
            {
                tplFull = null;
                LastError = ex.Message;
                return ex.Message;
            }
        }

        private void BuildSmall()
        {
            tplSW = Math.Max(2, tplW / 4);
            tplSH = Math.Max(2, tplH / 4);
            tplSmall = Downscale(tplFull, tplW, tplH, 4, tplSW, tplSH);
        }

        /// <summary>在 area 里找模板；返回是否达到阈值。</summary>
        public bool Find(Rectangle area, out int x, out int y, out double score)
        {
            x = 0;
            y = 0;
            score = 0;
            LastError = "";

            if (tplFull == null)
            {
                LastError = "还没有选择目标图片";
                return false;
            }
            if (area.Width < tplW + 4 || area.Height < tplH + 4)
            {
                LastError = string.Format("搜索区域 {0}×{1} 比模板 {2}×{3} 还小", area.Width, area.Height, tplW, tplH);
                return false;
            }

            DateTime t0 = DateTime.Now;

            using (Bitmap shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(shot))
                {
                    g.CopyFromScreen(area.X, area.Y, 0, 0, area.Size, CopyPixelOperation.SourceCopy);
                }

                byte[] full = ToGray(shot);
                int sw = Math.Max(2, area.Width / 4);
                int sh = Math.Max(2, area.Height / 4);
                byte[] small = Downscale(full, area.Width, area.Height, 4, sw, sh);

                // 粗搜：缩略图上步进 2
                if (sw <= tplSW || sh <= tplSH)
                {
                    LastError = "搜索区域太小";
                    return false;
                }

                int pxStep = Math.Max(1, tplSW / 10);
                long bestSad = long.MaxValue;
                int bestX = -1;
                int bestY = -1;

                for (int yy = 0; yy + tplSH <= sh; yy += 2)
                {
                    for (int xx = 0; xx + tplSW <= sw; xx += 2)
                    {
                        long sad = Sad(small, sw, xx, yy, tplSmall, tplSW, tplSH, pxStep);
                        if (sad < bestSad)
                        {
                            bestSad = sad;
                            bestX = xx;
                            bestY = yy;
                        }
                    }
                }

                if (bestX < 0)
                {
                    LastError = "粗搜失败";
                    return false;
                }

                // 精修：回到原分辨率，在 ±8px 内逐像素
                int cx = bestX * 4;
                int cy = bestY * 4;
                int radius = 8;
                int tStep = Math.Max(1, tplW / 70);

                int minX = Math.Max(0, cx - radius);
                int maxX = Math.Min(area.Width - tplW, cx + radius);
                int minY = Math.Max(0, cy - radius);
                int maxY = Math.Min(area.Height - tplH, cy + radius);

                long fineSad = long.MaxValue;
                int fineX = Math.Max(0, Math.Min(area.Width - tplW, cx));
                int fineY = Math.Max(0, Math.Min(area.Height - tplH, cy));

                for (int yy = minY; yy <= maxY; yy++)
                {
                    for (int xx = minX; xx <= maxX; xx++)
                    {
                        long sad = Sad(full, area.Width, xx, yy, tplFull, tplW, tplH, tStep);
                        if (sad < fineSad)
                        {
                            fineSad = sad;
                            fineX = xx;
                            fineY = yy;
                        }
                    }
                }

                int samples = CountSamples(tplW, tplH, tStep);
                score = 1.0 - (double)fineSad / (255.0 * samples);
                LastScore = score;
                x = area.X + fineX + tplW / 2;
                y = area.Y + fineY + tplH / 2;
                LastMs = (long)(DateTime.Now - t0).TotalMilliseconds;
                return score >= Threshold;
            }
        }

        private static int CountSamples(int w, int h, int step)
        {
            int nx = (w + step - 1) / step;
            int ny = (h + step - 1) / step;
            return nx * ny;
        }

        private static long Sad(byte[] big, int bigW, int ox, int oy, byte[] tpl, int tw, int th, int step)
        {
            long sum = 0;
            for (int y = 0; y < th; y += step)
            {
                int rowBig = (oy + y) * bigW + ox;
                int rowTpl = y * tw;
                for (int x = 0; x < tw; x += step)
                {
                    int d = big[rowBig + x] - tpl[rowTpl + x];
                    sum += d < 0 ? -d : d;
                }
            }
            return sum;
        }

        private static byte[] ToGray(Bitmap bmp)
        {
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] buf = new byte[data.Stride * bmp.Height];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            bmp.UnlockBits(data);

            byte[] gray = new byte[bmp.Width * bmp.Height];
            for (int y = 0; y < bmp.Height; y++)
            {
                int rowSrc = y * data.Stride;
                int rowDst = y * bmp.Width;
                for (int x = 0; x < bmp.Width; x++)
                {
                    int i = rowSrc + x * 4;
                    int b = buf[i];
                    int g = buf[i + 1];
                    int r = buf[i + 2];
                    gray[rowDst + x] = (byte)((r * 77 + g * 151 + b * 28) >> 8);
                }
            }
            return gray;
        }

        private static byte[] Downscale(byte[] src, int sw, int sh, int factor, int dw, int dh)
        {
            byte[] dst = new byte[dw * dh];
            for (int y = 0; y < dh; y++)
            {
                int sy0 = y * factor;
                if (sy0 >= sh) sy0 = sh - 1;
                for (int x = 0; x < dw; x++)
                {
                    int sx0 = x * factor;
                    if (sx0 >= sw) sx0 = sw - 1;
                    int sum = 0;
                    int cnt = 0;
                    for (int yy = 0; yy < factor; yy++)
                    {
                        int sy = sy0 + yy;
                        if (sy >= sh) break;
                        int row = sy * sw;
                        for (int xx = 0; xx < factor; xx++)
                        {
                            int sx = sx0 + xx;
                            if (sx >= sw) break;
                            sum += src[row + sx];
                            cnt++;
                        }
                    }
                    dst[y * dw + x] = cnt == 0 ? (byte)0 : (byte)(sum / cnt);
                }
            }
            return dst;
        }
    }
}
