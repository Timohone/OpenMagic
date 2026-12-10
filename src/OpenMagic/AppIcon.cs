using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;

namespace OpenMagic;

internal static class AppIcon
{
    /// <summary>Draws the app icon (rounded blue tile with a trackpad outline and key dots) at runtime.</summary>
    public static Drawing.Icon Create(int size = 64)
    {
        using var bmp = new Drawing.Bitmap(size, size);
        using (var g = Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);

            float pad = size * 0.04f, w = size - (2 * pad), r = size * 0.24f;
            using var tile = RoundedRect(pad, pad, w, w, r);
            using var fill = new LinearGradientBrush(new Drawing.RectangleF(0, 0, size, size),
                Drawing.Color.FromArgb(0x4F, 0x9B, 0xFF), Drawing.Color.FromArgb(0x1D, 0x4E, 0xD8), 55f);
            g.FillPath(fill, tile);

            using var pen = new Drawing.Pen(Drawing.Color.White, Math.Max(1.5f, size * 0.055f));
            using var touchpad = RoundedRect(size * 0.22f, size * 0.46f, size * 0.56f, size * 0.32f, size * 0.07f);
            g.DrawPath(pen, touchpad);

            float d = size * 0.09f;
            for (int i = 0; i < 3; i++)
            {
                g.FillEllipse(Drawing.Brushes.White, (size * 0.26f) + (i * size * 0.2f), size * 0.22f, d, d);
            }
        }

        nint hIcon = bmp.GetHicon();
        try
        {
            using var temp = Drawing.Icon.FromHandle(hIcon);
            return (Drawing.Icon)temp.Clone();
        }
        finally
        {
            _ = DestroyIcon(hIcon);
        }
    }

    public static BitmapSource ToImageSource(Drawing.Icon icon) =>
        Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
    {
        var path = new GraphicsPath();
        float d = r * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint handle);
}
