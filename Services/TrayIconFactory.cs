using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace PopQuiz.Services;

public static class TrayIconFactory
{
    public static Icon Create()
    {
        using var bitmap = new Bitmap(64, 64, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using var backgroundPath = RoundedRectangle(new Rectangle(3, 3, 58, 58), 16);
            using var background = new SolidBrush(Color.FromArgb(18, 24, 37));
            using var borderBrush = new LinearGradientBrush(new Rectangle(3, 3, 58, 58), Color.FromArgb(90, 228, 216), Color.FromArgb(228, 83, 163), LinearGradientMode.ForwardDiagonal);
            using var borderPen = new Pen(borderBrush, 1.8f);
            graphics.FillPath(background, backgroundPath);
            graphics.DrawPath(borderPen, backgroundPath);

            using var bubble = new GraphicsPath();
            bubble.StartFigure();
            bubble.AddBezier(17, 15, 11, 15, 9, 18, 9, 24);
            bubble.AddLine(9, 24, 9, 38);
            bubble.AddBezier(9, 38, 9, 43, 12, 46, 17, 46);
            bubble.AddLine(17, 46, 21, 46);
            bubble.AddLine(21, 46, 21, 53);
            bubble.AddLine(21, 53, 29, 46);
            bubble.AddLine(29, 46, 43, 46);
            bubble.AddBezier(43, 46, 48, 46, 51, 43, 51, 38);
            bubble.AddLine(51, 38, 51, 25);
            bubble.AddBezier(51, 25, 51, 19, 48, 16, 43, 15);
            using var bubbleBrush = new LinearGradientBrush(new Rectangle(9, 14, 43, 39), Color.FromArgb(88, 232, 218), Color.FromArgb(231, 82, 164), LinearGradientMode.ForwardDiagonal);
            using var bubblePen = new Pen(bubbleBrush, 3.2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawPath(bubblePen, bubble);

            using var checkPen = new Pen(Color.FromArgb(82, 225, 214), 4.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            graphics.DrawLines(checkPen, new[] { new Point(15, 31), new Point(21, 37), new Point(31, 25) });

            using var questionFont = new Font("Segoe UI", 23, FontStyle.Bold, GraphicsUnit.Pixel);
            using var questionBrush = new LinearGradientBrush(new Rectangle(30, 18, 22, 28), Color.FromArgb(159, 119, 242), Color.FromArgb(235, 88, 166), LinearGradientMode.Vertical);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            graphics.DrawString("?", questionFont, questionBrush, new RectangleF(30, 15, 22, 31), format);
        }

        var iconHandle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(iconHandle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(iconHandle);
        }
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr iconHandle);
}