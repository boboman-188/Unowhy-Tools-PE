using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Unowhy_Tools_PE
{
    internal static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            WinPeDisplay.Configure();
            Application.Run(new Main());
        }
    }
}
