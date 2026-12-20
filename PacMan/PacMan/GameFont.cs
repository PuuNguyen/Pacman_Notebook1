using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

public static class GameFonts
{
    private static readonly PrivateFontCollection pfc = new PrivateFontCollection();
    private static readonly PrivateFontCollection viPfc = new PrivateFontCollection();

    public static Font Hud { get; private set; } = null!;
    public static Font ResultTitle { get; private set; } = null!;
    public static Font ResultBody { get; private set; } = null!;
    public static Font ResultButton { get; private set; } = null!;

    public static void Load()    //gọi 1 lần trong Program
    {
        try
        {
            string path = Path.Combine(Application.StartupPath, "Asset", "Fonts", "Pix32.ttf");
            pfc.AddFontFile(path);
            Hud = new Font(pfc.Families[0], 18f, FontStyle.Regular, GraphicsUnit.Pixel);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi load font: " + ex.Message);
            Hud = new Font("Arial", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        try
        {
            string viPath = Path.Combine(Application.StartupPath, "Asset", "Fonts", "VT323-Regular.ttf");
            viPfc.AddFontFile(viPath);
            ResultTitle = new Font(viPfc.Families[0], 44f, FontStyle.Regular, GraphicsUnit.Pixel);
            ResultBody = new Font(viPfc.Families[0], 24f, FontStyle.Regular, GraphicsUnit.Pixel);
            ResultButton = new Font(viPfc.Families[0], 22f, FontStyle.Regular, GraphicsUnit.Pixel);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi load font tiếng Việt: " + ex.Message);
            ResultTitle = new Font("Consolas", 32f, FontStyle.Bold, GraphicsUnit.Pixel);
            ResultBody = new Font("Consolas", 18f, FontStyle.Bold, GraphicsUnit.Pixel);
            ResultButton = new Font("Consolas", 18f, FontStyle.Bold, GraphicsUnit.Pixel);
        }
    }
}