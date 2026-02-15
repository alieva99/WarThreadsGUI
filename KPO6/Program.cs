using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using TheWarofThreads;

namespace KPO6
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Game.ConsoleClass.PngBullet = new Bitmap("patron.png");
            Game.ConsoleClass.PngInvader = new Bitmap("enemy.png");
            Game.ConsoleClass.PngShip = new Bitmap("gun.png");
            Game.ConsoleClass.PngEnemyBullet = new Bitmap("enemy_bullet.png");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}
