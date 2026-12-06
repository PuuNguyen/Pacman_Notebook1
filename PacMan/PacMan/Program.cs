
using System;
using System.Windows.Forms;

namespace WinFormsApp1
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            GameFonts.Load();
            Application.Run(new MapBrowserForm());
        }
    }
}