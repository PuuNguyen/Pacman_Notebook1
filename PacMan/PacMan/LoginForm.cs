using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using LiteDB;
using PacMan.Core;
using PacMan.Maps;

namespace WinFormsApp1
{
    internal sealed class LoginForm : Form
    {
        private enum AuthMode
        {
            Login,
            Register,
            ResetPassword
        }

        private static readonly Color BgDark = Color.FromArgb(5, 1, 15);
        private static readonly Color CardBg = Color.FromArgb(11, 11, 58);
        private static readonly Color CardBorder = Color.FromArgb(33, 33, 222);
        private static readonly Color InputBg = Color.FromArgb(11, 11, 58);
        private static readonly Color InputBorder = Color.FromArgb(33, 33, 222);
        private static readonly Color InputFocusBorder = Color.FromArgb(74, 130, 255);
        private static readonly Color WallFill = Color.FromArgb(11, 11, 106);
        private static readonly Color WallOutline = Color.FromArgb(33, 33, 222);
        private static readonly Color PacYellow = Color.FromArgb(255, 238, 0);
        private static readonly Color NeonCyan = Color.FromArgb(95, 155, 255);
        private static readonly Color GradStart = Color.FromArgb(33, 33, 222);
        private static readonly Color GradEnd = Color.FromArgb(59, 130, 246);
        private static readonly Color LabelColor = Color.FromArgb(106, 106, 224);
        private static readonly Color TextLight = Color.FromArgb(244, 241, 255);
        private static readonly Color MutedText = Color.FromArgb(106, 106, 224);
        private static readonly Color WarningColor = Color.FromArgb(255, 170, 110);
        private static readonly Color SuccessColor = Color.FromArgb(110, 231, 183);

        private static readonly Rectangle LeftCardRect = new(24, 24, 250, 372);
        private const int RightX = 308;
        private const int RightWidth = 420;

        private readonly Dictionary<char, Image> previewSprites = new();
        private readonly List<MemoryStream> spriteStreams = new();
        private readonly Map? previewMap;

        private readonly Font glowTitleFont = new("Consolas", 24f, FontStyle.Bold);
        private readonly Font fieldLabelFont = new("Consolas", 8.5f, FontStyle.Bold);
        private readonly Font inputFont = new("Consolas", 11.5f, FontStyle.Regular);
        private readonly Font buttonFont = new("Consolas", 9.5f, FontStyle.Bold);
        private readonly Font messageFont = new("Consolas", 8.5f, FontStyle.Bold);
        private readonly Font linkFont = new("Consolas", 9.5f, FontStyle.Underline);
        private readonly Font legendFont = new("Consolas", 8f, FontStyle.Bold);

        private readonly RoundedInputBox usernameBox;
        private readonly RoundedInputBox passwordBox;
        private readonly RoundedInputBox confirmPasswordBox;
        private readonly TextBox usernameTextBox;
        private readonly TextBox passwordTextBox;
        private readonly TextBox confirmPasswordTextBox;
        private readonly Label usernameLabel;
        private readonly Label passwordLabel;
        private readonly Label confirmPasswordLabel;
        private readonly Label messageLabel;
        private readonly RoundedButton submitButton;
        private readonly RoundedButton modeButton;
        private readonly Label forgotLink;

        private AuthMode authMode = AuthMode.Login;
        private bool showPassword;

        public LoginForm()
        {
            Text = "PAC-MAN ARCADE | ĐĂNG NHẬP";
            ClientSize = new Size(760, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextLight;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);

            LoadPreviewSprites();
            previewMap = LoadRandomMap();

            usernameLabel = CreateFieldLabel("TÊN TÀI KHOẢN", 116);
            usernameBox = new RoundedInputBox(inputFont, showEyeToggle: false)
            {
                Bounds = new Rectangle(RightX, 138, RightWidth, 42)
            };
            usernameTextBox = usernameBox.InnerTextBox;

            passwordLabel = CreateFieldLabel("MẬT KHẨU", 192);
            passwordBox = new RoundedInputBox(inputFont, showEyeToggle: true)
            {
                Bounds = new Rectangle(RightX, 214, RightWidth, 42)
            };
            passwordTextBox = passwordBox.InnerTextBox;
            passwordTextBox.PasswordChar = '●';
            passwordBox.EyeClicked += TogglePasswordVisibility;

            confirmPasswordLabel = CreateFieldLabel("XÁC NHẬN MẬT KHẨU", 242);
            confirmPasswordBox = new RoundedInputBox(inputFont, showEyeToggle: true)
            {
                Bounds = new Rectangle(RightX, 264, RightWidth, 42)
            };
            confirmPasswordTextBox = confirmPasswordBox.InnerTextBox;
            confirmPasswordTextBox.PasswordChar = '●';
            confirmPasswordBox.EyeClicked += TogglePasswordVisibility;

            messageLabel = new Label
            {
                Bounds = new Rectangle(RightX, 266, RightWidth, 34),
                ForeColor = WarningColor,
                Font = messageFont,
                TextAlign = ContentAlignment.MiddleCenter
            };

            submitButton = new RoundedButton(isPrimary: true)
            {
                Text = "ĐĂNG NHẬP",
                Bounds = new Rectangle(RightX, 304, 202, 44),
                Font = buttonFont,
                Cursor = Cursors.Hand
            };
            submitButton.Click += (sender, args) =>
            {
                SoundManager.PlayClick();
                Submit();
            };

            modeButton = new RoundedButton(isPrimary: false)
            {
                Text = "TẠO TÀI KHOẢN",
                Bounds = new Rectangle(RightX + 216, 304, 204, 44),
                Font = buttonFont,
                Cursor = Cursors.Hand
            };
            modeButton.Click += (sender, args) =>
            {
                if (authMode == AuthMode.ResetPassword)
                {
                    SoundManager.PlayBack();
                    ApplyMode(AuthMode.Login);
                }
                else
                {
                    SoundManager.PlayClick();
                    ApplyMode(authMode == AuthMode.Login ? AuthMode.Register : AuthMode.Login);
                }
            };

            forgotLink = new Label
            {
                Text = "Quên mật khẩu?",
                Bounds = new Rectangle(RightX + 120, 360, 180, 26),
                Font = linkFont,
                ForeColor = MutedText,
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            forgotLink.MouseEnter += (s, e) => forgotLink.ForeColor = InputFocusBorder;
            forgotLink.MouseLeave += (s, e) => forgotLink.ForeColor = MutedText;
            forgotLink.Click += (sender, args) =>
            {
                SoundManager.PlayClick();
                ApplyMode(AuthMode.ResetPassword, "Nhập tên tài khoản và mật khẩu mới (tối thiểu 8 ký tự).");
            };

            Controls.AddRange(new Control[]
            {
                usernameLabel,
                usernameBox,
                passwordLabel,
                passwordBox,
                confirmPasswordLabel,
                confirmPasswordBox,
                messageLabel,
                submitButton,
                modeButton,
                forgotLink
            });

            AcceptButton = submitButton;
            ApplyMode(AuthMode.Login);
        }

        private Label CreateFieldLabel(string text, int top) => new()
        {
            Text = text,
            Location = new Point(RightX + 2, top),
            AutoSize = true,
            ForeColor = LabelColor,
            Font = fieldLabelFont
        };

        private void TogglePasswordVisibility()
        {
            SoundManager.PlayClick();
            showPassword = !showPassword;
            char maskChar = showPassword ? '\0' : '●';
            passwordTextBox.PasswordChar = maskChar;
            confirmPasswordTextBox.PasswordChar = maskChar;
            passwordBox.SetPasswordVisible(showPassword);
            confirmPasswordBox.SetPasswordVisible(showPassword);
        }

        private void LoadPreviewSprites()
        {
            AddSprite('P', global::PacMan.Properties.Resources.pacman);
            AddSprite('.', global::PacMan.Properties.Resources.Coin);
            AddSprite('R', global::PacMan.Properties.Resources.RedGhost);
            AddSprite('G', global::PacMan.Properties.Resources.GreenGhost);
            AddSprite('O', global::PacMan.Properties.Resources.OrangeGhost);
            AddSprite('Y', global::PacMan.Properties.Resources.YellowGhost);
            AddSprite('B', global::PacMan.Properties.Resources.BossGhost);
            AddSprite('W', global::PacMan.Properties.Resources.WhiteGhost);
            AddSprite('A', global::PacMan.Properties.Resources.k);
        }

        private void AddSprite(char tile, byte[] data)
        {
            var stream = new MemoryStream(data);
            spriteStreams.Add(stream);
            previewSprites[tile] = Image.FromStream(stream);
        }

        private static Map? LoadRandomMap()
        {
            try
            {
                string? mapsDir = FindMapsFolder();
                if (mapsDir != null)
                {
                    string[] files = Directory.GetFiles(mapsDir, "*.txt");
                    if (files.Length > 0)
                    {
                        string chosen = files[Random.Shared.Next(files.Length)];
                        return Map.FromFile(chosen);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
            {
                // Fall back to embedded mini maze below.
            }

            return BuildFallbackMap();
        }

        private static string? FindMapsFolder()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                string candidate = Path.Combine(directory.FullName, "Maps");
                if (Directory.Exists(candidate))
                    return candidate;
                directory = directory.Parent;
            }
            return null;
        }

        private static Map BuildFallbackMap()
        {
            string[] rows =
            {
                "#############",
                "#P....#....R#",
                "#.###.#.###.#",
                "#...#...#...#",
                "###.#.#.#.###",
                "#..G..#..O..#",
                "#############"
            };
            return new Map(string.Join('\n', rows));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (var borderPen = new Pen(CardBorder, 1))
                g.DrawRectangle(borderPen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

            DrawLeftArcadeCard(g);
            DrawRightHeader(g);
        }

        private void DrawLeftArcadeCard(Graphics g)
        {
            using (GraphicsPath cardPath = CreateRoundedRect(LeftCardRect, 14))
            {
                using (var bgBrush = new SolidBrush(CardBg))
                    g.FillPath(bgBrush, cardPath);
                using var borderPen = new Pen(CardBorder, 2f);
                g.DrawPath(borderPen, cardPath);
            }

            int innerX = LeftCardRect.X + 14;
            int innerWidth = LeftCardRect.Width - 28;

            // 1. Top chase parade box using real game sprites
            var paradeRect = new Rectangle(innerX, LeftCardRect.Y + 14, innerWidth, 68);
            DrawInnerCard(g, paradeRect);
            DrawSpriteParade(g, paradeRect);

            // 2. Middle tightly-fitted real map preview box
            var mazeArea = new Rectangle(innerX, LeftCardRect.Y + 94, innerWidth, 160);
            DrawInnerCard(g, mazeArea);
            if (previewMap != null)
                DrawMiniMap(g, previewMap, Rectangle.Inflate(mazeArea, -7, -7));

            // 3. Bottom item legend & controls box
            var legendRect = new Rectangle(innerX, LeftCardRect.Y + 266, innerWidth, 92);
            DrawInnerCard(g, legendRect);
            DrawLegendBox(g, legendRect);
        }

        private static void DrawInnerCard(Graphics g, Rectangle rect)
        {
            using GraphicsPath path = CreateRoundedRect(rect, 10);
            using var bg = new SolidBrush(BgDark);
            g.FillPath(bg, path);
            using var border = new Pen(CardBorder, 1.5f);
            g.DrawPath(border, path);
        }

        private void DrawSpriteParade(Graphics g, Rectangle rect)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            const int size = 26;
            const int gap = 6;
            int startX = rect.X + (rect.Width - (5 * size + 24 + 4 * gap)) / 2;
            int y = rect.Y + (rect.Height - size) / 2;

            if (previewSprites.TryGetValue('P', out Image? pac))
                g.DrawImage(pac, startX, y, size, size);

            using (var dotBrush = new SolidBrush(Color.FromArgb(245, 200, 120)))
            {
                int dotsX = startX + size + 5;
                int dotY = y + size / 2 - 2;
                for (int i = 0; i < 3; i++)
                    g.FillRectangle(dotBrush, dotsX + i * 7, dotY, 4, 4);
            }

            char[] ghostOrder = { 'R', 'O', 'Y', 'G' };
            int gx = startX + size + 24 + gap;
            for (int i = 0; i < ghostOrder.Length; i++)
            {
                if (previewSprites.TryGetValue(ghostOrder[i], out Image? ghost))
                    g.DrawImage(ghost, gx + i * (size + gap), y, size, size);
            }

            g.Restore(state);
        }

        private void DrawLegendBox(Graphics g, Rectangle rect)
        {
            GraphicsState state = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            int leftX = rect.X + 14;
            int rightX = rect.X + rect.Width / 2 + 8;
            int row1Y = rect.Y + 12;
            int row2Y = rect.Y + 38;

            if (previewSprites.TryGetValue('.', out Image? coin))
                g.DrawImage(coin, leftX, row1Y, 14, 14);
            TextRenderer.DrawText(g, "COIN +10", legendFont, new Point(leftX + 20, row1Y + 1), TextLight);

            if (previewSprites.TryGetValue('A', out Image? apple))
                g.DrawImage(apple, rightX, row1Y, 14, 14);
            TextRenderer.DrawText(g, "RAGE", legendFont, new Point(rightX + 20, row1Y + 1), PacYellow);

            DrawLightOrb(g, new Rectangle(leftX, row2Y, 14, 14));
            TextRenderer.DrawText(g, "LIGHT", legendFont, new Point(leftX + 20, row2Y + 1), Color.FromArgb(147, 197, 253));

            if (previewSprites.TryGetValue('B', out Image? boss))
                g.DrawImage(boss, rightX, row2Y, 14, 14);
            TextRenderer.DrawText(g, "BOSS", legendFont, new Point(rightX + 20, row2Y + 1), Color.OrangeRed);

            g.Restore(state);

            int dividerY = rect.Y + 62;
            using (var dividerPen = new Pen(CardBorder, 1f))
                g.DrawLine(dividerPen, rect.X + 12, dividerY, rect.Right - 12, dividerY);

            TextRenderer.DrawText(
                g,
                "WASD / ↑ ↓ ← → • [M] SFX",
                legendFont,
                new Rectangle(rect.X, dividerY + 4, rect.Width, rect.Bottom - dividerY - 6),
                MutedText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private static void DrawLightOrb(Graphics g, Rectangle rect)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var halo = new SolidBrush(Color.FromArgb(90, 120, 220, 255));
            using var core = new SolidBrush(Color.FromArgb(255, 235, 255, 255));
            g.FillEllipse(halo, rect);

            int coreSize = Math.Max(2, rect.Width / 2);
            int coreOffsetX = rect.X + (rect.Width - coreSize) / 2;
            int coreOffsetY = rect.Y + (rect.Height - coreSize) / 2;
            g.FillEllipse(core, coreOffsetX, coreOffsetY, coreSize, coreSize);
            g.Restore(state);
        }

        private void DrawMiniMap(Graphics g, Map map, Rectangle bounds)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            int tile = Math.Max(4, Math.Min(bounds.Width / map.Columns, bounds.Height / map.Rows));
            int drawWidth = tile * map.Columns;
            int drawHeight = tile * map.Rows;
            int offsetX = bounds.X + (bounds.Width - drawWidth) / 2;
            int offsetY = bounds.Y + (bounds.Height - drawHeight) / 2;

            using var wallFill = new SolidBrush(WallFill);
            using var wallPen = new Pen(WallOutline, 1f);
            using var coinBrush = new SolidBrush(Color.FromArgb(245, 200, 120));

            for (int r = 0; r < map.Rows; r++)
            {
                for (int c = 0; c < map.Columns; c++)
                {
                    int x = offsetX + c * tile;
                    int y = offsetY + r * tile;
                    char ch = map.Grid[r, c];

                    if (ch == '#')
                    {
                        g.FillRectangle(wallFill, x, y, tile, tile);
                        if (tile >= 5)
                            g.DrawRectangle(wallPen, x, y, tile - 1, tile - 1);
                    }
                    else if (ch == '.')
                    {
                        int dot = Math.Max(2, tile / 3);
                        g.FillRectangle(coinBrush, x + (tile - dot) / 2, y + (tile - dot) / 2, dot, dot);
                    }
                    else if (ch == 'S')
                    {
                        int orb = Math.Max(4, tile - 2);
                        DrawLightOrb(g, new Rectangle(x + (tile - orb) / 2, y + (tile - orb) / 2, orb, orb));
                    }
                    else if (previewSprites.TryGetValue(ch, out Image? sprite))
                    {
                        g.DrawImage(sprite, x, y, tile, tile);
                    }
                }
            }

            g.Restore(state);
        }

        private void DrawRightHeader(Graphics g)
        {
            using var centerFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            var titleRect = new RectangleF(RightX, 24, RightWidth, 44);
            using (var glowBrush = new SolidBrush(Color.FromArgb(45, 255, 238, 0)))
            {
                for (int dx = -2; dx <= 2; dx += 2)
                    for (int dy = -2; dy <= 2; dy += 2)
                        g.DrawString("PAC-MAN ARCADE", glowTitleFont, glowBrush,
                            new RectangleF(titleRect.X + dx, titleRect.Y + dy, titleRect.Width, titleRect.Height), centerFormat);
            }
            using (var titleBrush = new SolidBrush(PacYellow))
                g.DrawString("PAC-MAN ARCADE", glowTitleFont, titleBrush, titleRect, centerFormat);
        }

        private void ApplyMode(AuthMode mode, string? statusMessage = null, bool isSuccess = false)
        {
            authMode = mode;
            bool isReset = mode == AuthMode.ResetPassword;

            usernameLabel.Top = isReset ? 82 : 102;
            usernameBox.Top = usernameLabel.Top + 20;

            passwordLabel.Text = isReset ? "MẬT KHẨU MỚI" : "MẬT KHẨU";
            passwordLabel.Top = isReset ? 150 : 182;
            passwordBox.Top = passwordLabel.Top + 20;

            confirmPasswordLabel.Visible = isReset;
            confirmPasswordBox.Visible = isReset;
            confirmPasswordLabel.Top = 218;
            confirmPasswordBox.Top = 238;

            messageLabel.Location = new Point(RightX, isReset ? 286 : 254);
            messageLabel.Size = new Size(RightWidth, isReset ? 28 : 32);
            messageLabel.ForeColor = isSuccess ? SuccessColor : WarningColor;
            messageLabel.Text = statusMessage ?? (mode == AuthMode.Register ? "Mật khẩu tối thiểu 8 ký tự." : string.Empty);

            int buttonY = isReset ? 324 : 296;
            submitButton.Top = buttonY;
            modeButton.Top = buttonY;
            submitButton.Text = mode switch
            {
                AuthMode.Register => "TẠO TÀI KHOẢN",
                AuthMode.ResetPassword => "ĐỔI MẬT KHẨU",
                _ => "ĐĂNG NHẬP"
            };
            modeButton.Text = mode switch
            {
                AuthMode.Register => "ĐĂNG NHẬP",
                AuthMode.ResetPassword => "QUAY LẠI",
                _ => "TẠO TÀI KHOẢN"
            };

            forgotLink.Top = 354;
            forgotLink.Visible = !isReset;
            showPassword = false;
            passwordTextBox.PasswordChar = '●';
            confirmPasswordTextBox.PasswordChar = '●';
            passwordBox.SetPasswordVisible(false);
            confirmPasswordBox.SetPasswordVisible(false);
            passwordTextBox.Clear();
            confirmPasswordTextBox.Clear();

            submitButton.Invalidate();
            modeButton.Invalidate();
            Invalidate(new Rectangle(RightX, 0, RightWidth + 32, 230));
        }

        private void Submit()
        {
            try
            {
                messageLabel.ForeColor = WarningColor;
                string username = usernameTextBox.Text.Trim();

                if (authMode == AuthMode.ResetPassword)
                {
                    AccountStore.ResetPassword(username, passwordTextBox.Text, confirmPasswordTextBox.Text);
                    SoundManager.PlayConfirm();
                    ApplyMode(AuthMode.Login, "Đặt lại mật khẩu thành công! Hãy đăng nhập lại.", isSuccess: true);
                    return;
                }

                if (authMode == AuthMode.Register)
                    AccountStore.Register(username, passwordTextBox.Text);
                else if (!AccountStore.Authenticate(username, passwordTextBox.Text))
                {
                    messageLabel.Text = "Tên tài khoản hoặc mật khẩu không đúng.";
                    return;
                }

                SoundManager.PlayConfirm();
                var browser = new MapBrowserForm(username);
                browser.FormClosed += (s, e) =>
                {
                    browser.Dispose();
                    if (!IsDisposed)
                    {
                        passwordTextBox.Clear();
                        messageLabel.Text = string.Empty;
                        Show();
                        Activate();
                    }
                };
                Hide();
                browser.Show();
            }
            catch (LiteException exception)
            {
                messageLabel.Text = "Lỗi cơ sở dữ liệu LiteDB: " + exception.Message;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is IOException ||
                                             exception is UnauthorizedAccessException || exception is FormatException)
            {
                messageLabel.Text = exception.Message;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (Image sprite in previewSprites.Values)
                    sprite.Dispose();
                foreach (MemoryStream stream in spriteStreams)
                    stream.Dispose();

                glowTitleFont.Dispose();
                fieldLabelFont.Dispose();
                inputFont.Dispose();
                buttonFont.Dispose();
                messageFont.Dispose();
                linkFont.Dispose();
                legendFont.Dispose();
            }
            base.Dispose(disposing);
        }

        private static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int diameter = Math.Max(2, radius * 2);
            var arc = new Rectangle(rect.Location, new Size(diameter, diameter));

            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private sealed class NoCapsTipTextBox : TextBox
        {
            private const int EM_SHOWBALLOONTIP = 0x1503;

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == EM_SHOWBALLOONTIP)
                {
                    m.Result = IntPtr.Zero;
                    return;
                }

                base.WndProc(ref m);
            }
        }

        private sealed class RoundedInputBox : Panel
        {
            private readonly bool hasEyeToggle;
            private bool isFocused;
            private bool isPasswordVisible;
            private bool isEyeHovered;

            public TextBox InnerTextBox { get; }
            public event Action? EyeClicked;

            public void SetPasswordVisible(bool visible)
            {
                if (isPasswordVisible == visible) return;
                isPasswordVisible = visible;
                Invalidate();
            }

            public RoundedInputBox(Font textFont, bool showEyeToggle)
            {
                hasEyeToggle = showEyeToggle;
                BackColor = BgDark;
                DoubleBuffered = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                InnerTextBox = new NoCapsTipTextBox
                {
                    BorderStyle = BorderStyle.None,
                    BackColor = InputBg,
                    ForeColor = TextLight,
                    Font = textFont,
                    Location = new Point(14, 11),
                    Width = Width - (hasEyeToggle ? 54 : 28)
                };
                InnerTextBox.GotFocus += (s, e) => { isFocused = true; Invalidate(); };
                InnerTextBox.LostFocus += (s, e) => { isFocused = false; Invalidate(); };
                Controls.Add(InnerTextBox);

                Cursor = Cursors.IBeam;
            }

            protected override void OnResize(EventArgs eventargs)
            {
                base.OnResize(eventargs);
                InnerTextBox.Location = new Point(14, Math.Max(6, (Height - InnerTextBox.Height) / 2));
                InnerTextBox.Width = Math.Max(40, Width - (hasEyeToggle ? 54 : 28));
            }

            private Rectangle EyeHitRect => new(Width - 38, 0, 38, Height);

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (!hasEyeToggle) return;
                bool over = EyeHitRect.Contains(e.Location);
                if (over != isEyeHovered)
                {
                    isEyeHovered = over;
                    Cursor = over ? Cursors.Hand : Cursors.IBeam;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (isEyeHovered)
                {
                    isEyeHovered = false;
                    Cursor = Cursors.IBeam;
                    Invalidate();
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (hasEyeToggle && EyeHitRect.Contains(e.Location))
                    EyeClicked?.Invoke();
                else
                    InnerTextBox.Focus();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BgDark);

                var rect = new Rectangle(1, 1, Width - 3, Height - 3);
                using GraphicsPath path = CreateRoundedRect(rect, 9);
                using (var fill = new SolidBrush(InputBg))
                    g.FillPath(fill, path);
                using (var pen = new Pen(isFocused ? InputFocusBorder : InputBorder, isFocused ? 1.8f : 1.2f))
                    g.DrawPath(pen, path);

                if (hasEyeToggle)
                {
                    float cx = Width - 20f;
                    float cy = Height / 2f;
                    Color eyeColor = isEyeHovered ? NeonCyan : MutedText;
                    using var eyePen = new Pen(eyeColor, 1.6f);
                    g.DrawArc(eyePen, cx - 9f, cy - 6f, 18f, 12f, 200, 140);
                    g.DrawArc(eyePen, cx - 9f, cy - 6f, 18f, 12f, 20, 140);
                    g.DrawEllipse(eyePen, cx - 2.6f, cy - 2.6f, 5.2f, 5.2f);
                    if (!isPasswordVisible)
                        g.DrawLine(eyePen, cx - 8f, cy + 6f, cx + 8f, cy - 6f);
                }
            }
        }

        private sealed class RoundedButton : Button
        {
            private readonly bool isPrimary;
            private bool hovered;
            private bool pressed;

            public RoundedButton(bool isPrimary)
            {
                this.isPrimary = isPrimary;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                BackColor = BgDark;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                hovered = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hovered = false;
                pressed = false;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                base.OnMouseDown(mevent);
                pressed = true;
                Invalidate();
            }

            protected override void OnMouseUp(MouseEventArgs mevent)
            {
                base.OnMouseUp(mevent);
                pressed = false;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                Graphics g = pevent.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(BgDark);

                var rect = new Rectangle(1, 1, Width - 3, Height - 3);
                using GraphicsPath path = CreateRoundedRect(rect, 9);

                if (isPrimary)
                {
                    Color start = pressed
                        ? Color.FromArgb(24, 24, 175)
                        : hovered ? Color.FromArgb(48, 56, 238) : GradStart;
                    Color end = pressed
                        ? Color.FromArgb(42, 102, 200)
                        : hovered ? Color.FromArgb(84, 150, 255) : GradEnd;
                    using var brush = new LinearGradientBrush(rect, start, end, LinearGradientMode.Horizontal);
                    g.FillPath(brush, path);
                }
                else
                {
                    Color fillColor = pressed
                        ? Color.FromArgb(18, 22, 88)
                        : hovered ? CardBg : BgDark;
                    using var brush = new SolidBrush(fillColor);
                    g.FillPath(brush, path);
                    using var borderPen = new Pen(hovered ? InputFocusBorder : CardBorder, 1.5f);
                    g.DrawPath(borderPen, path);
                }

                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    rect,
                    TextLight,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }
}
