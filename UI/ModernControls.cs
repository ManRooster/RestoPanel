using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoPanel.UI
{
    internal static class Drawing
    {
        internal static GraphicsPath Round(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            if (d <= 0) { path.AddRectangle(rect); return path; }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        internal static void Icon(Graphics g, Rectangle r, string kind, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(color, 1.6F))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                float x = r.X, y = r.Y, s = r.Width;
                if (kind == "tables" || kind == "overview")
                {
                    for (int i = 0; i < 4; i++)
                    {
                        RectangleF box = new RectangleF(x + (i % 2) * s * .56F, y + (i / 2) * s * .56F, s * .34F, s * .34F);
                        using (GraphicsPath p = Round(box, 2)) g.DrawPath(pen, p);
                    }
                }
                else if (kind == "menu" || kind == "bill" || kind == "logs")
                {
                    using (GraphicsPath p = Round(new RectangleF(x + 2, y, s - 4, s), 3)) g.DrawPath(pen, p);
                    g.DrawLine(pen, x + 6, y + 6, x + s - 6, y + 6);
                    g.DrawLine(pen, x + 6, y + 11, x + s - 6, y + 11);
                    g.DrawLine(pen, x + 6, y + 16, x + s - 9, y + 16);
                }
                else if (kind == "code")
                {
                    g.DrawLines(pen, new PointF[] { new PointF(x + 6, y + 4), new PointF(x, y + s / 2), new PointF(x + 6, y + s - 4) });
                    g.DrawLines(pen, new PointF[] { new PointF(x + s - 6, y + 4), new PointF(x + s, y + s / 2), new PointF(x + s - 6, y + s - 4) });
                    g.DrawLine(pen, x + 13, y + 2, x + 9, y + s - 2);
                }
                else if (kind == "chart")
                {
                    g.DrawLine(pen, x, y + s, x + s, y + s);
                    g.DrawLine(pen, x + 3, y + s - 3, x + 3, y + 12);
                    g.DrawLine(pen, x + 10, y + s - 3, x + 10, y + 5);
                    g.DrawLine(pen, x + 17, y + s - 3, x + 17, y);
                }
                else if (kind == "people")
                {
                    g.DrawEllipse(pen, x + 6, y, 8, 8);
                    g.DrawArc(pen, x + 1, y + 10, 18, 14, 180, 180);
                    g.DrawArc(pen, x + 14, y + 2, 7, 7, 260, 200);
                }
                else if (kind == "calendar")
                {
                    using (GraphicsPath p = Round(new RectangleF(x, y + 3, s, s - 3), 3)) g.DrawPath(pen, p);
                    g.DrawLine(pen, x, y + 9, x + s, y + 9);
                    g.DrawLine(pen, x + 5, y, x + 5, y + 5);
                    g.DrawLine(pen, x + s - 5, y, x + s - 5, y + 5);
                }
                else if (kind == "alert")
                {
                    g.DrawPolygon(pen, new PointF[] { new PointF(x + s / 2, y), new PointF(x + s, y + s), new PointF(x, y + s) });
                    g.DrawLine(pen, x + s / 2, y + 6, x + s / 2, y + 13);
                    g.DrawEllipse(pen, x + s / 2 - .5F, y + 17, 1, 1);
                }
                else
                {
                    using (GraphicsPath p = Round(new RectangleF(x, y + 2, s, s - 4), 4)) g.DrawPath(pen, p);
                    g.DrawLine(pen, x + 4, y + s / 2, x + s - 4, y + s / 2);
                }
            }
        }
    }

    [ToolboxItem(true)]
    public class SurfacePanel : Panel
    {
        private int cornerRadius = 16;
        private Color gradientEnd = Theme.SurfaceEnd;
        private Color borderColor = Theme.Border;

        public SurfacePanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
        }

        [Category("Appearance"), DefaultValue(16)]
        public int CornerRadius { get { return cornerRadius; } set { cornerRadius = Math.Max(0, value); Invalidate(); } }
        [Category("Appearance"), DefaultValue(typeof(Color), "15, 31, 55")]
        public Color GradientEnd { get { return gradientEnd; } set { gradientEnd = value; Invalidate(); } }
        [Category("Appearance"), DefaultValue(typeof(Color), "39, 61, 91")]
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width <= 1 || Height <= 1) return;
            Color parentColor = Parent == null ? Theme.Background : Parent.BackColor;
            e.Graphics.Clear(parentColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Drawing.Round(new RectangleF(.5F, .5F, Width - 1F, Height - 1F), CornerRadius))
            using (LinearGradientBrush brush = new LinearGradientBrush(ClientRectangle, BackColor, GradientEnd, 40F))
            {
                e.Graphics.FillPath(brush, path);
                if (BorderColor.A > 0)
                    using (Pen pen = new Pen(BorderColor)) e.Graphics.DrawPath(pen, path);
            }
        }
    }

    [ToolboxItem(true)]
    public class ModernButton : Button
    {
        private bool hovered;
        private bool pressed;
        private bool selected;
        private int cornerRadius = 10;
        private Color gradientEnd = Theme.Surface;
        private Color borderColor = Theme.Border;
        private Color accentColor = Theme.Accent;
        private string iconKind = "";

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
        }

        [Category("Appearance"), DefaultValue(false)]
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }
        [Category("Appearance"), DefaultValue(10)]
        public int CornerRadius { get { return cornerRadius; } set { cornerRadius = Math.Max(0, value); Invalidate(); } }
        [Category("Appearance"), DefaultValue(typeof(Color), "18, 37, 65")]
        public Color GradientEnd { get { return gradientEnd; } set { gradientEnd = value; Invalidate(); } }
        [Category("Appearance"), DefaultValue(typeof(Color), "39, 61, 91")]
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }
        [Category("Appearance"), DefaultValue(typeof(Color), "57, 146, 255")]
        public Color AccentColor { get { return accentColor; } set { accentColor = value; Invalidate(); } }
        [Category("Appearance"), DefaultValue("")]
        public string IconKind { get { return iconKind; } set { iconKind = value ?? ""; Invalidate(); } }

        protected virtual bool RenderText { get { return true; } }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 2 || Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (Parent != null) e.Graphics.Clear(Parent.BackColor);
            Color start = Selected ? Drawing.Mix(BackColor, AccentColor, .35F) : BackColor;
            Color end = Selected ? Drawing.Mix(GradientEnd, AccentColor, .14F) : GradientEnd;
            if (hovered) { start = Drawing.Mix(start, Color.White, .07F); end = Drawing.Mix(end, Color.White, .04F); }
            if (pressed) { start = Drawing.Mix(start, Color.Black, .13F); end = Drawing.Mix(end, Color.Black, .13F); }
            using (GraphicsPath path = Drawing.Round(new RectangleF(.5F, .5F, Width - 1F, Height - 1F), CornerRadius))
            using (LinearGradientBrush brush = new LinearGradientBrush(ClientRectangle, start, end, 24F))
            using (Pen pen = new Pen(Selected ? AccentColor : BorderColor))
            {
                e.Graphics.FillPath(brush, path);
                if (BorderColor.A > 0 || Selected) e.Graphics.DrawPath(pen, path);
            }
            int D(int value) => LogicalToDeviceUnits(value);
            Rectangle text = new Rectangle(D(8), 0, Width - D(16), Height);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (IconKind.Length > 0)
            {
                Drawing.Icon(e.Graphics, new Rectangle(D(16), (Height - D(20)) / 2, D(20), D(20)), IconKind, Selected ? Theme.Cyan : ForeColor);
                text = new Rectangle(D(48), 0, Width - D(60), Height);
                flags |= TextFormatFlags.Left;
            }
            else flags |= TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
            if (RenderText) TextRenderer.DrawText(e.Graphics, Text, Font, text, Enabled ? ForeColor : Theme.Muted, flags);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -5, -5), ForeColor, start);
        }
    }

    [ToolboxItem(true)]
    public class TableCard : ModernButton
    {
        private int tableNumber = 1;
        private string statusText = "Boş";
        private string metaText = "Salon · 4 kişi";
        private string amountText = "Siparişe hazır";
        private Color statusColor = Theme.Success;

        [Category("Table"), DefaultValue(1)]
        public int TableNumber { get { return tableNumber; } set { tableNumber = value; Invalidate(); } }
        [Category("Table"), DefaultValue("Boş")]
        public string StatusText { get { return statusText; } set { statusText = value; Invalidate(); } }
        [Category("Table"), DefaultValue("Salon · 4 kişi")]
        public string MetaText { get { return metaText; } set { metaText = value; Invalidate(); } }
        [Category("Table"), DefaultValue("Siparişe hazır")]
        public string AmountText { get { return amountText; } set { amountText = value; Invalidate(); } }
        [Category("Table"), DefaultValue(typeof(Color), "84, 212, 175")]
        public Color StatusColor { get { return statusColor; } set { statusColor = value; Invalidate(); } }

        protected override bool RenderText { get { return false; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Kart metni aşağıda çizilir; erişilebilir Text değeri korunur.
            base.OnPaint(e);
            int D(int value) => LogicalToDeviceUnits(value);
            using (Font title = new Font("Segoe UI", 13F, FontStyle.Bold))
            using (Font small = new Font("Segoe UI", 8.5F))
            using (Font price = new Font("Segoe UI", 12F, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, "Masa " + TableNumber.ToString("00"), title,
                    new Rectangle(D(16), D(13), D(110), D(28)), Theme.Text, TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                Rectangle badge = new Rectangle(Width - D(81), D(14), D(65), D(23));
                using (GraphicsPath p = Drawing.Round(badge, 7))
                using (SolidBrush b = new SolidBrush(Drawing.Mix(BackColor, StatusColor, .14F))) e.Graphics.FillPath(b, p);
                TextRenderer.DrawText(e.Graphics, StatusText, small, badge, StatusColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, MetaText, small, new Rectangle(D(16), D(44), Width - D(32), D(22)), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, AmountText, price, new Rectangle(D(16), D(73), Width - D(32), D(28)),
                    StatusText == "Dolu" ? Theme.Text : StatusColor, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }
}
