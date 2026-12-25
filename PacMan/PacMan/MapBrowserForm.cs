using PacMan.Core;
using PacMan.Maps;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public sealed class MapBrowserForm : Form
    {
        private static readonly Color Ink = Color.FromArgb(5, 1, 15);
        private static readonly Color PanelBg = Color.FromArgb(11, 11, 58);
        private static readonly Color WallFill = Color.FromArgb(11, 11, 106);
        private static readonly Color Wall = Color.FromArgb(33, 33, 222);
        private static readonly Color Pac = Color.FromArgb(255, 238, 0);
        private static readonly Color Dim = Color.FromArgb(106, 106, 224);
        private static readonly Color Txt = Color.FromArgb(244, 241, 255);

        private readonly string _accountName;
        private readonly string _mapsDir;
        private readonly List<string> _mapPaths = new();
        private readonly List<Bitmap> _thumbs = new();
        private readonly Dictionary<char, Image> _sprites = new();
        private readonly List<MemoryStream> _spriteStreams = new();
        private Dictionary<int, int> _bestScores = new();
        private readonly ComboBox _gameMode = new();
        private readonly Font _titleFont = new("Consolas", 40, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Font _bodyFont = new("Consolas", 24, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Font _smallFont = new("Consolas", 20, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Font _buttonFont = new("Consolas", 26, FontStyle.Regular, GraphicsUnit.Pixel);

        private readonly List<Rectangle> _cardRects = new();
        private Rectangle _previewRect, _backRect, _soundRect, _playRect;
        private int _selectedIndex;
        private int _hover = -1;

        public MapBrowserForm(string accountName)
        {
            _accountName = accountName;
            Text = "Pac-Man Arcade";
            ClientSize = new Size(900, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Ink;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);

            _mapsDir = FindMapsFolder();
            LoadSprites();
            ConfigureGameMode();
            LayoutRects();
            LoadMapList();

            KeyPreview = true;
        }

        private void ConfigureGameMode()
        {
            _gameMode.DropDownStyle = ComboBoxStyle.DropDownList;
            _gameMode.FlatStyle = FlatStyle.Flat;
            _gameMode.DrawMode = DrawMode.OwnerDrawFixed;
            _gameMode.ItemHeight = 24;
            _gameMode.BackColor = PanelBg;
            _gameMode.ForeColor = Txt;
            _gameMode.Font = new Font("Consolas", 10, FontStyle.Bold);
            _gameMode.Items.AddRange(new object[] { "1 NGƯỜI", "2 NGƯỜI", "NGƯỜI VS MÁY" });
            _gameMode.SelectedIndex = 0;
            _gameMode.DrawItem += DrawGameModeItem;
            _gameMode.SelectedIndexChanged += (s, e) =>
            {
                SoundManager.PlaySelect();
                if (!_gameMode.DroppedDown)
                    ActiveControl = null;
            };
            _gameMode.DropDownClosed += (s, e) => ActiveControl = null;
            _gameMode.Location = new Point(ClientSize.Width - 184, 46);
            _gameMode.Size = new Size(160, 30);
            Controls.Add(_gameMode);
        }

        private void DrawGameModeItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            bool isEditBox = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool isSelected = !isEditBox && (e.State & DrawItemState.Selected) != 0;
            using var backBrush = new SolidBrush(isSelected ? WallFill : PanelBg);
            e.Graphics.FillRectangle(backBrush, e.Bounds);

            string text = _gameMode.Items[e.Index]?.ToString() ?? string.Empty;
            TextRenderer.DrawText(
                e.Graphics,
                text,
                _gameMode.Font,
                e.Bounds,
                isSelected ? Pac : Txt,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void LoadSprites()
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

        private void AddSprite(char tile, byte[] imageData)
        {
            var stream = new MemoryStream(imageData);
            Image image = Image.FromStream(stream);
            _spriteStreams.Add(stream);
            _sprites.Add(tile, image);
            ImageAnimator.Animate(image, SpriteFrameChanged);
        }

        private void SpriteFrameChanged(object? sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (!IsDisposed)
                        Invalidate(_previewRect);
                }));
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void LayoutRects()
        {
            const int margin = 24, listWidth = 260, cardHeight = 88, gap = 10, top = 100;
            _cardRects.Clear();
            for (int i = 0; i < _mapPaths.Count; i++)
                _cardRects.Add(new Rectangle(margin, top + i * (cardHeight + gap), listWidth, cardHeight));

            int buttonY = ClientSize.Height - 72;
            _backRect = new Rectangle(margin, buttonY, 160, 52);
            _soundRect = new Rectangle(_backRect.Right + 16, buttonY, 190, 52);
            _playRect = new Rectangle(ClientSize.Width - margin - 220, buttonY, 220, 52);

            int previewX = margin + listWidth + 16;
            _previewRect = new Rectangle(previewX, top,
                ClientSize.Width - previewX - margin, buttonY - top - 16);
        }

        private void LoadMapList()
        {
            foreach (Bitmap thumb in _thumbs)
                thumb.Dispose();
            _thumbs.Clear();
            _mapPaths.Clear();

            if (Directory.Exists(_mapsDir))
            {
                _mapPaths.AddRange(Directory.GetFiles(_mapsDir, "*.txt")
                    .OrderBy(path => Path.GetFileNameWithoutExtension(path),
                        Comparer<string>.Create(NaturalMapComparer))
                    .ToArray());
            }
            _bestScores = Provider.GetBestScores(_accountName);

            foreach (string path in _mapPaths)
            {
                try
                {
                    _thumbs.Add(BuildThumb(Map.FromFile(path), 5));
                }
                catch (Exception ex) when (ex is IOException || ex is ArgumentException ||
                                           ex is UnauthorizedAccessException)
                {
                    _thumbs.Add(new Bitmap(1, 1));
                }
            }

            _selectedIndex = Math.Clamp(_selectedIndex, 0, Math.Max(0, _mapPaths.Count - 1));
            LayoutRects();
            Invalidate();
        }

        private static int NaturalMapComparer(string left, string right)
        {
            static int NumberOf(string value)
            {
                int number = 0;
                foreach (char character in value)
                {
                    if (char.IsDigit(character))
                    {
                        number = number * 10 + (character - '0');
                    }
                }
                return number;
            }

            int leftNumber = NumberOf(left);
            int rightNumber = NumberOf(right);
            if (leftNumber != rightNumber)
                return leftNumber.CompareTo(rightNumber);
            return StringComparer.OrdinalIgnoreCase.Compare(left, right);
        }

        private static string FindMapsFolder()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                string candidate = Path.Combine(directory.FullName, "Maps");
                if (Directory.Exists(candidate))
                    return candidate;
                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Không tìm thấy thư mục Maps.");
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutRects();
            _gameMode.Location = new Point(ClientSize.Width - 184, 46);
            _gameMode.Size = new Size(160, 30);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Disposing || IsDisposed)
                return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            g.Clear(Ink);

            DrawHeader(g);
            DrawCards(g);
            foreach (Image sprite in _sprites.Values)
                ImageAnimator.UpdateFrames(sprite);
            DrawPreview(g);
            bool muted = SoundManager.IsMuted;
            Color sfxColor = muted ? Color.Gray : Color.LimeGreen;
            DrawButton(g, _backRect, "Back", filled: false, hot: _hover == -2);
            DrawButton(g, _soundRect, muted ? "SFX: OFF" : "SFX: ON", filled: false, hot: _hover == -4,
                textOverride: sfxColor, borderOverride: muted ? null : sfxColor);
            DrawButton(g, _playRect, "Play map", filled: true, hot: _hover == -3);
        }

        private void DrawHeader(Graphics g)
        {
            DrawText(g, "Select map", _titleFont, Pac, new Point(24, 20));

            string accountText = _accountName.ToUpperInvariant();
            SizeF accountSize = g.MeasureString(accountText, _bodyFont);
            DrawText(g, accountText, _bodyFont, Txt,
                new Point(Math.Max(320, ClientSize.Width - 24 - (int)Math.Ceiling(accountSize.Width)), 14));
        }

        private void DrawCards(Graphics g)
        {
            for (int i = 0; i < _mapPaths.Count; i++)
            {
                Rectangle r = _cardRects[i];
                bool selected = i == _selectedIndex;
                bool hot = i == _hover;
                using (var brush = new SolidBrush(selected ? PanelBg : Ink))
                    g.FillRectangle(brush, r);
                using (var pen = new Pen(selected ? Pac : hot ? Dim : Wall, 4))
                    g.DrawRectangle(pen, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);

                if (i < _thumbs.Count)
                {
                    Bitmap thumb = _thumbs[i];
                    int thumbWidth = 96;
                    int thumbHeight = thumb.Width == 0
                        ? 64
                        : Math.Min(64, thumb.Height * thumbWidth / thumb.Width);
                    g.DrawImage(thumb,
                        new Rectangle(r.X + 12, r.Y + (r.Height - thumbHeight) / 2,
                            thumbWidth, thumbHeight));
                }

                string name = Path.GetFileNameWithoutExtension(_mapPaths[i]);
                DrawText(g, name, _bodyFont, Pac, new Point(r.X + 120, r.Y + 20));

                int bestScore = 0;
                try
                {
                    int round = Provider.GetRoundNumber(_mapPaths[i]);
                    if (_bestScores.TryGetValue(round, out int savedScore))
                        bestScore = savedScore;
                }
                catch (ArgumentException)
                {
                }

                DrawText(g, $"Best {bestScore:N0}", _smallFont, Dim,
                    new Point(r.X + 120, r.Y + 50));
            }

            if (_mapPaths.Count == 0)
            {
                Rectangle empty = new(24, 100, 260, 88);
                using var pen = new Pen(Wall, 4);
                g.DrawRectangle(pen, empty.X + 2, empty.Y + 2, empty.Width - 4, empty.Height - 4);
                DrawText(g, "No maps", _bodyFont, Dim, new Point(empty.X + 16, empty.Y + 24));
            }
        }

        private void DrawPreview(Graphics g)
        {
            using (var brush = new SolidBrush(PanelBg))
                g.FillRectangle(brush, _previewRect);
            using (var pen = new Pen(Wall, 4))
                g.DrawRectangle(pen, _previewRect.X + 2, _previewRect.Y + 2,
                    _previewRect.Width - 4, _previewRect.Height - 4);

            if (_mapPaths.Count == 0)
            {
                DrawText(g, "No maps found", _bodyFont, Dim,
                    new Point(_previewRect.X + 20, _previewRect.Y + 20));
                return;
            }

            Map map;
            try
            {
                map = Map.FromFile(_mapPaths[_selectedIndex]);
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException ||
                                       ex is UnauthorizedAccessException)
            {
                DrawText(g, "Invalid map", _bodyFont, Dim,
                    new Point(_previewRect.X + 20, _previewRect.Y + 20));
                return;
            }

            Rectangle inner = Rectangle.Inflate(_previewRect, -14, -14);
            inner.Height -= 40;
            int tileSize = Math.Max(4, Math.Min(inner.Width / map.Columns, inner.Height / map.Rows));
            int offsetX = inner.X + (inner.Width - tileSize * map.Columns) / 2;
            int offsetY = inner.Y + (inner.Height - tileSize * map.Rows) / 2;

            using (var brush = new SolidBrush(Ink))
                g.FillRectangle(brush, offsetX, offsetY,
                    tileSize * map.Columns, tileSize * map.Rows);

            DrawWalls(g, map, tileSize, offsetX, offsetY);

            bool hasBoss = false;
            bool hasApple = false;
            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    char tile = map.Grid[row, column];
                    if (tile == 'B') hasBoss = true;
                    else if (tile == 'A') hasApple = true;
                }
            }
            (int row, int col)? previewApplePos = hasBoss && !hasApple ? FindPreviewAppleCell(map) : null;

            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    Rectangle rect = new(offsetX + column * tileSize,
                        offsetY + row * tileSize, tileSize, tileSize);
                    char tile = map.Grid[row, column];
                    if (previewApplePos == (row, column) && _sprites.TryGetValue('A', out Image? appleSprite))
                        DrawSprite(g, appleSprite, rect);
                    else if (tile == 'S')
                        DrawLightOrb(g, rect);
                    else if (_sprites.TryGetValue(tile, out Image? sprite))
                        DrawSprite(g, sprite, rect);
                }
            }

            int coins = map.Grid.Cast<char>().Count(tile => tile == '.');
            int ghosts = map.Grid.Cast<char>().Count(tile => tile is 'R' or 'G' or 'O' or 'Y' or 'B' or 'W');
            int bestScore = 0;
            try
            {
                int round = Provider.GetRoundNumber(_mapPaths[_selectedIndex]);
                if (_bestScores.TryGetValue(round, out int savedScore))
                    bestScore = savedScore;
            }
            catch (ArgumentException)
            {
            }
            string info = $"Best {bestScore:N0}   Coins {coins}   Ghosts {ghosts}";
            DrawText(g, info, _smallFont, Dim,
                new Point(_previewRect.X + 18, _previewRect.Bottom - 38));
        }

        private static void DrawWalls(Graphics g, Map map, int tileSize, int offsetX, int offsetY)
        {
            using var fill = new SolidBrush(WallFill);
            using var pen = new Pen(Wall, 2);
            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    if (map.Grid[row, column] != '#')
                        continue;
                    int x = offsetX + column * tileSize;
                    int y = offsetY + row * tileSize;
                    g.FillRectangle(fill, x, y, tileSize, tileSize);
                    g.DrawRectangle(pen, x + 2, y + 2, tileSize - 5, tileSize - 5);
                }
            }
        }

        private static Bitmap BuildThumb(Map map, int tileSize)
        {
            var bitmap = new Bitmap(map.Columns * tileSize, map.Rows * tileSize);
            using Graphics g = Graphics.FromImage(bitmap);
            g.Clear(Ink);
            DrawWalls(g, map, tileSize, 0, 0);
            return bitmap;
        }

        private static void DrawSprite(Graphics g, Image sprite, Rectangle rect)
        {
            g.DrawImage(sprite, rect);
        }

        private static void DrawLightOrb(Graphics g, Rectangle rect)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var halo = new SolidBrush(Color.FromArgb(90, 120, 220, 255));
            using var core = new SolidBrush(Color.FromArgb(255, 235, 255, 255));
            int haloInset = Math.Max(2, rect.Width / 10);
            int coreInset = Math.Max(5, rect.Width * 3 / 10);
            g.FillEllipse(halo, rect.X + haloInset, rect.Y + haloInset,
                Math.Max(2, rect.Width - haloInset * 2), Math.Max(2, rect.Height - haloInset * 2));
            g.FillEllipse(core, rect.X + coreInset, rect.Y + coreInset,
                Math.Max(2, rect.Width - coreInset * 2), Math.Max(2, rect.Height - coreInset * 2));
            g.Restore(state);
        }

        private static (int row, int col)? FindPreviewAppleCell(Map map)
        {
            int centerRow = map.Rows / 2;
            int centerCol = map.Columns / 2;
            (int row, int col)? best = null;
            int bestDistSq = int.MaxValue;

            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    if (map.Grid[row, column] != '.')
                        continue;

                    int dr = row - centerRow;
                    int dc = column - centerCol;
                    int distSq = dr * dr + dc * dc;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        best = (row, column);
                    }
                }
            }

            return best;
        }

        private void DrawButton(Graphics g, Rectangle r, string text, bool filled, bool hot,
            Color? textOverride = null, Color? borderOverride = null)
        {
            Color border = filled ? Pac : borderOverride ?? (hot ? Dim : Wall);
            using (var brush = new SolidBrush(filled ? (hot ? Color.White : Pac) : Ink))
                g.FillRectangle(brush, r);
            using (var pen = new Pen(border, 4))
                g.DrawRectangle(pen, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            using var brushText = new SolidBrush(filled ? Ink : textOverride ?? Txt);
            g.DrawString(text.ToUpperInvariant(), _buttonFont, brushText, r, format);
        }

        private static void DrawText(Graphics g, string text, Font font, Color color, Point point)
        {
            using var brush = new SolidBrush(color);
            g.DrawString(text.ToUpperInvariant(), font, brush, point);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hover = HitTest(e.Location);
            if (hover != _hover)
            {
                _hover = hover;
                Cursor = hover == -1 ? Cursors.Default : Cursors.Hand;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int hit = HitTest(e.Location);
            if (hit >= 0)
                SelectMap(hit, playSound: true, forceSound: true);
            else if (hit == -2)
            {
                SoundManager.PlayBack();
                Close();
            }
            else if (hit == -3)
            {
                SoundManager.PlayClick();
                Play();
            }
            else if (hit == -4)
            {
                ToggleBrowserSound();
            }
        }

        private int HitTest(Point point)
        {
            for (int i = 0; i < _cardRects.Count; i++)
                if (_cardRects[i].Contains(point))
                    return i;
            if (_backRect.Contains(point)) return -2;
            if (_playRect.Contains(point)) return -3;
            if (_soundRect.Contains(point)) return -4;
            return -1;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Up:
                case Keys.Left:
                    SelectMap(_selectedIndex - 1, playSound: true);
                    return true;
                case Keys.Down:
                case Keys.Right:
                    SelectMap(_selectedIndex + 1, playSound: true);
                    return true;
                case Keys.Enter:
                    SoundManager.PlayClick();
                    Play();
                    return true;
                case Keys.Escape:
                    SoundManager.PlayBack();
                    Close();
                    return true;
                case Keys.M:
                    ToggleBrowserSound();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ToggleBrowserSound()
        {
            bool muted = SoundManager.ToggleMute();
            if (!muted)
                SoundManager.PlayClick();
            Invalidate();
        }

        private void SelectMap(int index, bool playSound = false, bool forceSound = false)
        {
            if (_mapPaths.Count == 0)
                return;
            int nextIndex = Math.Clamp(index, 0, _mapPaths.Count - 1);
            if (playSound && (forceSound || nextIndex != _selectedIndex))
                SoundManager.PlaySelect();
            _selectedIndex = nextIndex;
            Invalidate();
        }

        private void Play()
        {
            if (_mapPaths.Count == 0)
            {
                MessageBox.Show(this, "Hãy chọn một màn trước.", "Pac-Man",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OpenMap(_mapPaths[_selectedIndex], (GameMode)_gameMode.SelectedIndex);
        }

        private void OpenMap(string path, GameMode mode)
        {
            try
            {
                Map map = Map.FromFile(path);
                var mapView = new MapViewForm(map, path, mode, _accountName);
                mapView.FormClosed += (s, e) =>
                {
                    if (IsDisposed) return;
                    _bestScores = Provider.GetBestScores(_accountName);
                    if (mapView.ReplayRequested)
                    {
                        OpenMap(path, mode);     // chơi lại đúng map và chế độ vừa chơi
                        return;
                    }
                    Show();
                    Activate();
                    Invalidate();
                };
                Hide();
                mapView.Show();
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException ||
                                       ex is UnauthorizedAccessException)
            {
                if (!Visible)
                {
                    Show();
                    Activate();
                }
                MessageBox.Show(this, "Không thể mở màn chơi: " + ex.Message,
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static void RecordBestScore(string accountName, string mapName, int score) =>
            Provider.SaveBestScore(accountName, mapName, score);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                foreach (Bitmap thumb in _thumbs)
                    thumb.Dispose();
                foreach (Image sprite in _sprites.Values)
                {
                    ImageAnimator.StopAnimate(sprite, SpriteFrameChanged);
                    sprite.Dispose();
                }
                foreach (MemoryStream stream in _spriteStreams)
                    stream.Dispose();
                _titleFont.Dispose();
                _bodyFont.Dispose();
                _smallFont.Dispose();
                _buttonFont.Dispose();
                _gameMode.Dispose();
            }
        }
    }
}
