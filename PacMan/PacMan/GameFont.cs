using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

public static class GameFonts
{
    private static readonly PrivateFontCollection pfc = new PrivateFontCollection();

    public static Font Hud { get; private set; }

    public static void Load()    //gọi 1 lần trong Program
    {
        try
        {
            string path = Path.Combine(Application.StartupPath, "Asset", "Fonts", "Pix32.ttf");
            pfc.AddFontFile(path);
            Hud = new Font(pfc.Families[0], 18f, FontStyle.Regular, GraphicsUnit.Pixel);
        }
        catch(Exception ex)
        {
            MessageBox.Show("Lỗi load font: " + ex.Message);
            Hud = new Font("Arial", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
        }
    }
}