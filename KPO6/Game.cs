using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Threading.Timer;
using KPO6;

namespace TheWarofThreads
{
    class Game
    {
        private int shipX = 0;

        public Game(Form1 form)
        {
            Form = form;
            Console = new ConsoleClass(Form);
            conMaxWidth = Console.BufferWidth;
            conmass = new char[conMaxHeight + 1, conMaxWidth + 1]; 
            mainThread = new Thread(new ThreadStart(Main));
            mainThread.IsBackground = true;
            mainThread.Start();
        }

        public Thread mainThread;

        public class ConsoleClass
        {
            public bool CursorVisible { get; set; }
            public int BufferWidth = 26;

            private const int Scale = 50;

            private char[,] _matrix; 
            private char[,] _previousMatrix;

            private (int x, int y, bool chenged) ShipPosition = (0, 0, false);

            private Thread _generateImageThread;

            public ConsoleClass(Form1 form)
            {
                _form = form;
            }

            readonly Form1 _form;

            public string Title
            {
                get => _form.Text;
                set
                {
                    try
                    {
                        _form.Invoke(new MethodInvoker(delegate { _form.Text = value; }));
                    }
                    catch (Exception e)
                    {
                    }
                }
            }

            private int _cursorPositionX = 0;
            private int _cursorPositionY = 0;

            private int _conMaxWidth = 0;
            private int _conMaxHeight = 0;

            private bool init = false;

            public void SetWindowSize(int conMaxWidth, int conMaxHeight)
            {
                _conMaxWidth = conMaxWidth;
                _conMaxHeight = conMaxHeight;
                _matrix = new char[_conMaxWidth, _conMaxHeight];
                _previousMatrix = new char[_conMaxWidth, _conMaxHeight];
                // Для пули игрока
                {
                    var bmp2 = new Bitmap(Scale, Scale);
                    using (var g = Graphics.FromImage(bmp2))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.DrawImage(PngBullet, new Rectangle(Point.Empty, bmp2.Size));
                        BulletBitmap = bmp2;
                    }
                }

                // Для пули врага
                {
                    var enemyBmp = new Bitmap(Scale, Scale);
                    using (var g = Graphics.FromImage(enemyBmp))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.DrawImage(PngEnemyBullet, new Rectangle(Point.Empty, enemyBmp.Size));
                        EnemyBulletBitmap = enemyBmp;
                    }
                }
                int i = 0;
                foreach (var rotateFlip in new[]
                         {
                             RotateFlipType.Rotate270FlipNone, RotateFlipType.RotateNoneFlipNone,
                             RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate180FlipNone
                         })
                {
                    var bmp2 = new Bitmap(Scale, Scale);
                    using (var g = Graphics.FromImage(bmp2))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.DrawImage(PngInvader, new Rectangle(Point.Empty, bmp2.Size));
                        bmp2.RotateFlip(rotateFlip);
                        InvaderBitmap[i] = bmp2;
                    }

                    i++;
                }

                {
                    var bmp2 = new Bitmap(Scale, Scale);
                    using (var g = Graphics.FromImage(bmp2))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.DrawImage(PngShip, new Rectangle(Point.Empty, bmp2.Size));
                        ShipBitmap = bmp2;
                    }
                }
                BlackBitmap = new Bitmap(Scale, Scale);
                using (var g = Graphics.FromImage(BlackBitmap))
                    g.Clear(Color.Black);
                Sky = new Bitmap(conMaxWidth * Scale - Scale, conMaxHeight * Scale - Scale);
                using (Graphics g2 = Graphics.FromImage(Sky))
                    g2.Clear(Color.Black);
                renderThread = new Thread(() =>
                {
                    while (true)
                    {
                        GenerateImage();
                        Thread.Sleep(100);
                    }
                });
                renderThread.IsBackground = true;
            }

            private Thread renderThread;

            public void SetCursorPosition(int x, int y)
            {
                _cursorPositionX = x;
                _cursorPositionY = y;
            }

            public void Write(char c)
            {
                _matrix[_cursorPositionX, _cursorPositionY] = c;
                if (c == '&')
                    ShipPosition = (_cursorPositionX, _cursorPositionY, true);
                if (_cursorPositionY == _conMaxHeight - 2 && _cursorPositionX == _conMaxWidth - 1)
                    renderThread.Start();
            }

            private void GenerateImage(bool tf = false)
            {
                void Case(int i, int j, Graphics grph, bool spaceOn = true)
                {
                    Bitmap bmp;
                    var c = _matrix[i, j];
                    switch (c)
                    {
                        case '-':
                            bmp = InvaderBitmap[0];
                            break;
                        case '\\':
                            bmp = InvaderBitmap[1];
                            break;
                        case '|':
                            bmp = InvaderBitmap[2];
                            break;
                        case '/':
                            bmp = InvaderBitmap[3];
                            break;
                        case '&':
                            bmp = ShipBitmap;
                            break;
                        case '*':
                            bmp = BulletBitmap;
                            break;
                        case '+':
                            bmp = EnemyBulletBitmap;
                            break;
                        default:
                            if (spaceOn)
                            {
                                bmp = BlackBitmap;
                                break;
                            }
                            else return;
                    }

                    grph.DrawImage(bmp, i * Scale, j * Scale);
                }

                Bitmap fbmp = Sky;
                Graphics g = Graphics.FromImage(fbmp);
                if (tf)
                {
                    Case(_cursorPositionX, _cursorPositionY, g);
                }
                else
                {
                    for (int i = 0; i < _conMaxWidth; i++)
                        for (int j = 0; j < _conMaxHeight; j++)
                        {
                            if (!(i == ShipPosition.x && j == ShipPosition.y) || ShipPosition.chenged)
                            {
                                Case(i, j, g);
                            }
                        }

                    ShipPosition.chenged = false;
                }

                _form.SetImage(fbmp);
                if (!tf)
                {
                    _previousMatrix = _matrix;
                    _matrix = new char[_conMaxWidth, _conMaxHeight];
                }
            }

            public (ConsoleKey? Key, bool b) ReadKey(bool b)
            {
                while (Keys.Count == 0) ;
                if (Keys.Count == 0) return (null, false);
                else return (Keys.Dequeue(), true);
            }

            public Queue<ConsoleKey> Keys = new Queue<ConsoleKey>();

            public void Beep()
            {
                SystemSounds.Beep.Play();
            }

            public static Bitmap PngBullet;
            public static Bitmap PngInvader;
            public static Bitmap PngShip;
            public static Bitmap PngEnemyBullet;

            public Bitmap BulletBitmap;
            public Bitmap ShipBitmap;
            public Bitmap BlackBitmap;
            public Bitmap EnemyBulletBitmap;

            public Bitmap[] InvaderBitmap = new[]
            {
                new Bitmap(Scale, Scale),
                new Bitmap(Scale, Scale),
                new Bitmap(Scale, Scale), 
                new Bitmap(Scale, Scale),
            };

            public Bitmap Sky;
            public Bitmap MainBitmap;
        }


        Form1 Form;
        public ConsoleClass Console;
        Thread bdg; 
        EventWaitHandle startevt; 
        Mutex screenlock = new Mutex(); 
        Semaphore bulletsem = new Semaphore(0, 3); 
        Semaphore badguyBulletsSem = new Semaphore(0, 1000); 
        object gameover = new object(); 
        List<Thread> bg = new List<Thread>();
        List<Thread> bullets = new List<Thread>();
        List<Thread> badguyBullets = new List<Thread>(); 
        bool end = false; 
        public long hit = 0, miss = 0, hp = 5; 
        static readonly char[] badchar = { '-', '\\', '|', '/' }; 
        private const char badguyBulletChar = '+';
        private int conMaxHeight = 24;
        private int conMaxWidth;
        char[,] conmass; 
        int bx, by; 
        private const int MF_BYCOMMAND = 0x00000000;
        public const int SC_CLOSE = 0xF060;
        public const int SC_MINIMIZE = 0xF020;
        public const int SC_MAXIMIZE = 0xF030;
        public const int SC_SIZE = 0xF000;

        [DllImport("user32.dll")]
        public static extern int DeleteMenu(IntPtr hMenu, int nPosition, int wFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int MessageBox(IntPtr hWnd, string lpText, string lpCaption, uint uType);

        void Main()
        {
            IntPtr handle = GetConsoleWindow();
            IntPtr sysMenu = GetSystemMenu(handle, false);
            if (handle != IntPtr.Zero)
            {
                DeleteMenu(sysMenu, SC_MINIMIZE, MF_BYCOMMAND);
                DeleteMenu(sysMenu, SC_MAXIMIZE, MF_BYCOMMAND);
                DeleteMenu(sysMenu, SC_SIZE, MF_BYCOMMAND);
            }

            Console.CursorVisible = false; 
            Console.SetWindowSize(conMaxWidth + 1, conMaxHeight + 1); 
            startevt = new EventWaitHandle(false, EventResetMode.ManualReset); 
            score(); 
            for (int i = 0; i < conMaxHeight; i++) 
                for (int j = 1; j <= conMaxWidth; j++)
                {
                    Console.SetCursorPosition(j, i); 
                    Console.Write(' '); 
                    conmass[i, j] = ' ';
                }

            int x = conMaxWidth / 2; 
            int y = conMaxHeight - 1; 
            shipX = x;
            bdg = new Thread(new ThreadStart(badguys)); 
            bdg.IsBackground = true;
            bdg.Start(); 
            while (true)
            {
                writeat(x, y, '&'); 
                var c = Console.ReadKey(true);
                if (c.b)
                    switch (c.Key)
                    {
                        case ConsoleKey.Spacebar: 
                            startevt.Set();
                            bx = x;
                            by = y - 1; 
                            bullets.Add(new Thread(new ThreadStart(bullet))); 
                            bullets[bullets.Count - 1].IsBackground = true;
                            bullets[bullets.Count - 1].Start(); 
                            break;
                        case ConsoleKey.LeftArrow: 
                            if (x - 1 >= 2)
                            {
                                startevt.Set();
                                writeat(x, y, ' '); 
                                x--;
                                shipX = x;
                            }

                            break;
                        case ConsoleKey.RightArrow:
                            if (x + 1 <= conMaxWidth - 2)
                            {
                                startevt.Set();
                                writeat(x, y, ' ');
                                x++;
                                shipX = x;
                            }

                            break;
                        case ConsoleKey.Enter: 
                            miss = 30; 
                            score();
                            break;
                    }
            }
        }

        void bullet() 
        {
            int x = bx;
            int y = by;
            if (getat(x, y) == '*') return; 
            try
            {
                bulletsem.Release();
            }
            catch
            {
                return;
            }

            while (y != -1)
            {
                writeat(x, y, '*'); 
                Thread.Sleep(100);
                if (end) return; 
                writeat(x, y, ' '); 
                y--;
            }
            bulletsem.WaitOne(); 
        }

        void badguyBullet(int bx, int by)
        {
            int x = bx;
            int y = by;
            if (getat(x, y) == badguyBulletChar) return; 
            try
            {
                badguyBulletsSem.Release();
            }
            catch
            {
                return;
            }

            while (y != conMaxHeight)
            {
                writeat(x, y, badguyBulletChar); 
                Thread.Sleep(100);
                if (end) return; 
                writeat(x, y, ' '); 
                y++;
                if (y == conMaxHeight - 1 && getat(x, y) == '&')
                {
                    hp--; 
                    score(); 
                    Console.Beep();

                    if (hp == 0)
                    {
                        lock (gameover)
                        {
                            end = true;
                            MessageBox(IntPtr.Zero, "Вы проиграли!", "Поражение", 0);
                            Environment.Exit(0);
                        }
                    }
                    break;
                }
            }

            badguyBulletsSem.WaitOne();
        }

        private void FireAtPlayer(int invaderX, int invaderY)
        {
            try
            {
                badguyBulletsSem.Release();
                var bulletThread = new Thread(() => badguyBullet(invaderX, invaderY));
                bulletThread.IsBackground = true;
                badguyBullets.Add(bulletThread);
                bulletThread.Start();
            }
            catch
            {
            }
        }

        void badguy() 
        {
            bool hitme = false; 
            Random rnd = new Random();
            int y = rnd.Next(0, 10); 
            int x = random(0, 100) % 2 == 0 ? 2 : conMaxWidth - 2; 
            int dir = x == 2 ? 1 : -1;
            while ((dir == 1 && x != conMaxWidth - 2 && !hitme) || (dir == -1 && x != 2 && !hitme))
            {
                char currentChar = badchar[x % badchar.Length];
                writeat(x, y, currentChar); 
                if (x == shipX && y < conMaxHeight - 2) 
                {
                    FireAtPlayer(x, y);
                }

                for (int i = 0; i < 10; i++)
                {
                    Thread.Sleep(5 / ((int)hit + (int)miss + 1) + 10); 
                    if (getat(x, y) == '*')
                    {
                        hitme = true; 
                        Console.Beep();
                        break;
                    }
                }

                if (end) return;
                writeat(x, y, ' '); 
                if (hitme)
                {
                    Interlocked.Increment(ref hit);
                    score();
                    return;
                } 
                else x += dir; 
            }

            if (!hitme)
            {
                Interlocked.Increment(ref miss);
                score();
            } 
        }

        void badguys() 
        {
            startevt.WaitOne(15000); 
            while (true)
            {
                if ((random(0, 100) < (hit + miss) / 25 + 20))
                {
                    bg.Add(new Thread(new ThreadStart(badguy)));
                    bg[bg.Count - 1].IsBackground = true;
                    bg[bg.Count - 1].Start();
                }

                Thread.Sleep(1000); 
            }
        }

        char getat(int x, int y) 
        {
            screenlock.WaitOne(); 
            char res = conmass[y, x];
            screenlock.ReleaseMutex();
            return res;
        }

        void writeat(int x, int y, char res) 
        {
            screenlock.WaitOne(); 
            WriteObject(x, y, res); 
            conmass[y, x] = res; 
            screenlock.ReleaseMutex(); 
        }

        void WriteObject(int x, int y, char res) 
        {
            Console.SetCursorPosition(x, y); 
            Console.Write(res); 
        }

        void score() 
        {
            if (miss > 29)
            {
                lock (gameover)
                {
                    Console.Title = $"Война потоков - Попаданий: {hit}, Промахов: {miss}, Очки здоровья: {hp}";
                    bdg.Abort(); 
                    end = true; 
                    MessageBox(IntPtr.Zero, "Игра окончена!", "Thread War", 0);
                    Environment.Exit(0); 
                }
            }
            else Console.Title = $"Война потоков - Попаданий: {hit}, Промахов: {miss}, Очки здоровья: {hp}";
        }

        int random(int n0, int n1) 
        {
            return new Random().Next(n0, n1); 
        }
    }
}