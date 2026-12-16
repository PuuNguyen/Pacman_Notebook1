using PacMan.Maps;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public class MapBrowserForm : Form
    {
        private static readonly Color Ink = Color.FromArgb(5, 7, 16);
        private static readonly Color Paper = Color.White;
        private readonly string mapsDir;
        private readonly LevelPathPanel levelPanel = new();
        private readonly Label selectionLabel = new();
        private readonly Label selectedMapLabel = new();
        private readonly Label selectedMapDetailsLabel = new();
        private readonly Label mapCountLabel = new();
        private readonly List<LevelCard> levelCards = new();
        private readonly List<MemoryStream> characterStreams = new();
        private readonly List<Image> backgroundCharacters = new();
        private readonly PointF[] characterPositions = new PointF[3];
        private readonly PointF[] characterTargets = new PointF[3];
        private readonly PointF[] characterVelocities = new PointF[3];
        private readonly System.Windows.Forms.Timer backgroundTimer = new() { Interval = 35 };
        private readonly string accountName;
        private readonly ComboBox gameModeComboBox = new();
        private string? selectedPath;

        public MapBrowserForm(string accountName)
        {
            this.accountName = accountName;
            Text = "PAC-MAN ARCADE";
            ClientSize = new Size(960, 720);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ink;
            DoubleBuffered = true;
            mapsDir = FindMapsFolder();
            LoadBackgroundCharacter(global::PacMan.Properties.Resources.pacman);
            LoadBackgroundCharacter(global::PacMan.Properties.Resources.RedGhost);
            LoadBackgroundCharacter(global::PacMan.Properties.Resources.GreenGhost);
            ImageAnimator.Animate(backgroundCharacters[0], BackgroundCharacterFrameChanged);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 126,
                BackColor = Color.FromArgb(8, 12, 28)
            };
            header.Paint += DrawHeader;

            var title = new Label
            {
                Text = "PACMAN ARCADE",
                Location = new Point(32, 16),
                AutoSize = true,
                ForeColor = Color.FromArgb(91, 151, 255),
                Font = new Font("Consolas", 20, FontStyle.Bold),
                BackColor = Color.Transparent
            };
            var subtitle = new Label
            {
                Text = "CHỌN MÀN CHƠI  •  SĂN ĐIỂM CAO  •  LƯU KỶ LỤC",
                Location = new Point(37, 72),
                AutoSize = true,
                ForeColor = Color.FromArgb(119, 181, 255),
                Font = new Font("Consolas", 9, FontStyle.Bold),
                BackColor = Color.Transparent
            };
            mapCountLabel.Size = new Size(168, 38);
            mapCountLabel.Location = new Point(Math.Max(32, header.ClientSize.Width - mapCountLabel.Width - 28), 39);
            mapCountLabel.TextAlign = ContentAlignment.MiddleCenter;
            mapCountLabel.ForeColor = Color.FromArgb(180, 210, 255);
            mapCountLabel.Font = new Font("Consolas", 9, FontStyle.Bold);
            mapCountLabel.BackColor = Color.FromArgb(18, 35, 75);
            var accountLabel = new Label
            {
                Text = $"TÀI KHOẢN: {accountName}",
                Location = new Point(header.ClientSize.Width - 280 - 28, 14),
                Size = new Size(280, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(180, 210, 255),
                Font = new Font("Consolas", 8, FontStyle.Bold),
                AutoEllipsis = true
            };
            gameModeComboBox.Location = new Point(header.ClientSize.Width - mapCountLabel.Width - 28, 78);
            gameModeComboBox.Size = new Size(mapCountLabel.Width, 30);
            gameModeComboBox.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            gameModeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            gameModeComboBox.FlatStyle = FlatStyle.Flat;
            gameModeComboBox.BackColor = Color.FromArgb(18, 35, 75);
            gameModeComboBox.ForeColor = Color.FromArgb(180, 210, 255);
            gameModeComboBox.Font = new Font("Consolas", 8, FontStyle.Bold);
            gameModeComboBox.Items.AddRange(new object[] { "1 người chơi", "2 người chơi", "người vs máy" });
            gameModeComboBox.SelectedIndex = 0;
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(accountLabel);
            header.Controls.Add(gameModeComboBox);
            header.Controls.Add(mapCountLabel);
            header.Resize += (s, e) => mapCountLabel.Location = new Point(
                Math.Max(32, header.ClientSize.Width - mapCountLabel.Width - 28), 39);

            levelPanel.Dock = DockStyle.Fill;
            levelPanel.AutoScroll = true;
            levelPanel.BackColor = Color.FromArgb(5, 8, 18);
            levelPanel.Resize += (s, e) => ArrangeLevelCards();
            levelPanel.Paint += DrawBackgroundCharacters;
            levelPanel.MouseDown += PushBackgroundCharacter;

            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 108,
                BackColor = Color.FromArgb(10, 14, 30)
            };
            footer.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(35, 105, 255), 2);
                e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            selectionLabel.Location = new Point(28, 12);
            selectionLabel.Size = new Size(300, 18);
            selectionLabel.ForeColor = Color.FromArgb(119, 181, 255);
            selectionLabel.Font = new Font("Consolas", 8, FontStyle.Bold);
            selectionLabel.Text = "PLAYER 1  /  MAP SELECTED";
            selectedMapLabel.Location = new Point(28, 32);
            selectedMapLabel.Size = new Size(300, 24);
            selectedMapLabel.ForeColor = Color.White;
            selectedMapLabel.Font = new Font("Consolas", 10, FontStyle.Bold);
            selectedMapLabel.AutoEllipsis = true;
            selectedMapLabel.Text = "Chọn một màn để bắt đầu";
            selectedMapDetailsLabel.Location = new Point(28, 58);
            selectedMapDetailsLabel.Size = new Size(300, 38);
            selectedMapDetailsLabel.ForeColor = Color.FromArgb(170, 190, 220);
            selectedMapDetailsLabel.Font = new Font("Consolas", 7, FontStyle.Bold);
            selectedMapDetailsLabel.Text = "Thông tin màn chơi sẽ hiển thị tại đây";
            footer.Controls.Add(selectionLabel);
            footer.Controls.Add(selectedMapLabel);
            footer.Controls.Add(selectedMapDetailsLabel);

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 470,
                Height = 108,
                Padding = new Padding(10, 27, 14, 0),
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var playButton = new MenuButton("▶", "START", Color.FromArgb(59, 130, 255), Color.White)
            {
                Size = new Size(110, 54),
                Margin = new Padding(5),
                Font = new Font("Consolas", 9, FontStyle.Bold)
            };
            playButton.Click += (s, e) => OpenSelectedMap();

            var editButton = new MenuButton("✎", "EDIT MAP", Color.FromArgb(55, 145, 255), Color.White)
            {
                Size = new Size(130, 54),
                Margin = new Padding(5),
                Font = new Font("Consolas", 9, FontStyle.Bold)
            };
            editButton.Click += (s, e) => EditSelectedInNotepad();

            var refreshButton = new MenuButton("↻", "REFRESH", Color.FromArgb(39, 97, 219), Color.White)
            {
                Size = new Size(120, 54),
                Margin = new Padding(5),
                Font = new Font("Consolas", 9, FontStyle.Bold)
            };
            refreshButton.Click += (s, e) => LoadMapList();
            actions.Controls.AddRange(new Control[] { playButton, editButton, refreshButton });
            footer.Controls.Add(actions);
            footer.Resize += (s, e) =>
            {
                int detailsWidth = Math.Max(180, footer.ClientSize.Width - actions.Width - 56);
                selectionLabel.Width = detailsWidth;
                selectedMapLabel.Width = detailsWidth;
                selectedMapDetailsLabel.Width = detailsWidth;
            };

            Controls.Add(levelPanel);
            Controls.Add(footer);
            Controls.Add(header);
            KeyPreview = true;
            KeyDown += HandleMenuKeyDown;

            backgroundTimer.Tick += MoveBackgroundCharacters;
            Shown += (s, e) =>
            {
                for (int i = 0; i < characterPositions.Length; i++)
                {
                    characterPositions[i] = RandomCharacterPosition();
                    characterTargets[i] = RandomCharacterPosition();
                }
                backgroundTimer.Start();
            };
            FormClosed += (s, e) =>
            {
                backgroundTimer.Stop();
                backgroundTimer.Dispose();
                ImageAnimator.StopAnimate(backgroundCharacters[0], BackgroundCharacterFrameChanged);
                foreach (Image character in backgroundCharacters)
                    character.Dispose();
                foreach (MemoryStream stream in characterStreams)
                    stream.Dispose();
            };

            Activated += (s, e) => LoadMapList();
            LoadMapList();
        }

        public static void RecordBestScore(string mapName, int score)
        {
            Dictionary<string, int> scores = LoadBestScores();
            string key = Path.GetFileNameWithoutExtension(mapName);
            if (scores.TryGetValue(key, out int best) && best >= score)
                return;

            scores[key] = score;
            string filePath = GetProgressFilePath();
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, JsonSerializer.Serialize(scores));
        }

        public static int GetBestScore(string mapName)
        {
            LoadBestScores().TryGetValue(Path.GetFileNameWithoutExtension(mapName), out int best);
            return best;
        }

        private static Dictionary<string, int> LoadBestScores()
        {
            try
            {
                string filePath = GetProgressFilePath();
                if (!File.Exists(filePath))
                    return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                var savedScores = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(filePath));
                return savedScores == null
                    ? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, int>(savedScores, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is IOException || ex is JsonException || ex is UnauthorizedAccessException)
            {
                return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static string GetProgressFilePath() => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PacMan",
            "level-scores.json");

        private static string FindMapsFolder()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "Maps");
                if (Directory.Exists(candidate))
                    return candidate;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Không tìm thấy thư mục Maps.");
        }

        private void LoadMapList()
        {
            string? previousSelection = selectedPath;
            foreach (Control control in levelPanel.Controls)
                control.Dispose();
            levelPanel.Controls.Clear();
            levelCards.Clear();

            string[] mapFiles = Directory.GetFiles(mapsDir, "*.txt")
                .OrderBy(path => Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase)
                .ToArray();
            mapCountLabel.Text = $"{mapFiles.Length:00} STAGES";
            Dictionary<string, int> scores = LoadBestScores();

            for (int i = 0; i < mapFiles.Length; i++)
            {
                string path = mapFiles[i];
                string mapName = Path.GetFileNameWithoutExtension(path);
                scores.TryGetValue(mapName, out int score);
                var card = new LevelCard(i + 1, mapName, score, ScoreToStars(score));
                card.Click += (s, e) => SelectLevel(path);
                levelCards.Add(card);
                levelPanel.Controls.Add(card);
            }

            if (mapFiles.Length == 0)
            {
                selectedPath = null;
                levelPanel.Controls.Add(new Label
                {
                    Text = "Chưa tìm thấy màn chơi nào trong thư mục Maps.",
                    AutoSize = true,
                    ForeColor = Ink,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    Location = new Point(30, 30),
                    BackColor = Color.Transparent
                });
                selectedMapLabel.Text = "Chưa tìm thấy màn chơi";
                selectedMapDetailsLabel.Text = string.Empty;
            }
            else
            {
                string initialPath = mapFiles.Contains(previousSelection, StringComparer.OrdinalIgnoreCase)
                    ? previousSelection!
                    : mapFiles[0];
                SelectLevel(initialPath);
            }

            ArrangeLevelCards();
        }

        private void ArrangeLevelCards()
        {
            const int cardWidth = 320;
            const int cardHeight = 124;
            const int columnGap = 28;
            const int rowSpacing = 148;
            const int minimumMargin = 24;
            int contentWidth = Math.Max(levelPanel.ClientSize.Width, ClientSize.Width - 24);
            int columns = contentWidth >= cardWidth * 2 + columnGap + minimumMargin * 2 ? 2 : 1;
            int gridWidth = columns * cardWidth + (columns - 1) * columnGap;
            int left = Math.Max(minimumMargin, (contentWidth - gridWidth) / 2);
            int rows = (levelCards.Count + columns - 1) / columns;
            int gridHeight = rows == 0 ? 0 : (rows - 1) * rowSpacing + cardHeight;
            int top = Math.Max(minimumMargin, (levelPanel.ClientSize.Height - gridHeight) / 2);

            for (int i = 0; i < levelCards.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                levelCards[i].Location = new Point(left + column * (cardWidth + columnGap), top + row * rowSpacing);
                levelCards[i].Size = new Size(cardWidth, cardHeight);
            }

            levelPanel.AutoScrollMinSize = new Size(0,
                Math.Max(levelPanel.ClientSize.Height, gridHeight + minimumMargin * 2));
            levelPanel.Invalidate();
        }

        private void SelectLevel(string path)
        {
            selectedPath = path;
            foreach (LevelCard card in levelCards)
                card.IsSelected = string.Equals(card.MapName, Path.GetFileNameWithoutExtension(path), StringComparison.OrdinalIgnoreCase);

            LevelCard? selected = levelCards.FirstOrDefault(card => card.IsSelected);
            if (selected == null)
            {
                selectedMapLabel.Text = "Chọn một màn để bắt đầu";
                selectedMapDetailsLabel.Text = string.Empty;
                return;
            }

            selectedMapLabel.Text = selected.MapName.ToUpperInvariant();
            try
            {
                Map map = Map.FromFile(path);
                int dots = 0;
                int ghosts = 0;
                foreach (char tile in map.Grid)
                {
                    if (tile is '.' or 'P' or 'G' or 'R' or 'O' or 'Y') dots++;
                    if (tile is 'G' or 'R' or 'O' or 'Y') ghosts++;
                }

                selectedMapDetailsLabel.Text =
                    $"SIZE {map.Columns}x{map.Rows}  •  DOTS {dots}  •  GHOSTS {ghosts}\n" +
                    $"BEST {selected.BestScore:N0}  •  {ScoreToStars(selected.BestScore)} / 3 STARS";
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                selectedMapDetailsLabel.Text = "Không thể đọc map: " + ex.Message;
            }
        }

        private void HandleMenuKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                OpenSelectedMap();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Up)
            {
                MoveSelection(-1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Down)
            {
                MoveSelection(1);
                e.Handled = true;
            }
        }

        private void MoveSelection(int direction)
        {
            if (levelCards.Count == 0)
                return;

            int selectedIndex = levelCards.FindIndex(card => card.IsSelected);
            int nextIndex = selectedIndex < 0
                ? 0
                : (selectedIndex + direction + levelCards.Count) % levelCards.Count;
            SelectLevel(Path.Combine(mapsDir, levelCards[nextIndex].MapName + ".txt"));
            levelCards[nextIndex].Focus();
        }

        private string? GetSelectedPath()
        {
            if (selectedPath == null)
            {
                MessageBox.Show(this, "Hãy chọn một màn trước.", "Pac-Man", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            return selectedPath;
        }

        private void OpenSelectedMap()
        {
            string? path = GetSelectedPath();
            if (path == null) return;
            OpenMap(path, (GameMode)gameModeComboBox.SelectedIndex);
        }

        private void OpenMap(string path, GameMode mode)
        {
            try
            {
                var map = Map.FromFile(path);
                var view = new MapViewForm(map, Path.GetFileName(path), mode, accountName);
                view.FormClosed += (s, e) =>
                {
                    if (view.ReplayRequested && !IsDisposed)
                        OpenMap(path, mode);
                };
                view.Show(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không thể mở màn chơi: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EditSelectedInNotepad()
        {
            string? path = GetSelectedPath();
            if (path == null) return;
            System.Diagnostics.Process.Start("notepad.exe", path);
        }

        private static int ScoreToStars(int score) => score >= 1200 ? 3 : score >= 700 ? 2 : score >= 300 ? 1 : 0;

        private void LoadBackgroundCharacter(byte[] imageData)
        {
            var stream = new MemoryStream(imageData);
            var character = Image.FromStream(stream);
            characterStreams.Add(stream);
            backgroundCharacters.Add(character);
        }

        private void BackgroundCharacterFrameChanged(object? sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (!IsDisposed)
                        levelPanel.Invalidate();
                }));
            }
            catch (InvalidOperationException)
            {
            }
        }

        private static void DrawHeader(object? sender, PaintEventArgs e)
        {
            Panel panel = (Panel)sender!;
            using var brush = new SolidBrush(Color.FromArgb(6, 10, 24));
            e.Graphics.FillRectangle(brush, panel.ClientRectangle);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            using var dotBrush = new SolidBrush(Color.FromArgb(165, 55, 125, 255));
            for (int i = 0; i < 13; i++)
            {
                int x = panel.Width - 250 + (i % 5) * 42;
                int y = 16 + (i / 5) * 34;
                e.Graphics.FillRectangle(dotBrush, x, y, 4, 4);
            }
            using var accentPen = new Pen(Color.FromArgb(35, 105, 255), 3);
            e.Graphics.DrawLine(accentPen, 0, panel.Height - 3, panel.Width, panel.Height - 3);
        }

        private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void DrawStar(Graphics graphics, PointF center, float radius, Color color, bool filled)
        {
            var points = new PointF[10];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (float)(-Math.PI / 2 + i * Math.PI / 5);
                float currentRadius = i % 2 == 0 ? radius : radius * 0.46f;
                points[i] = new PointF(center.X + MathF.Cos(angle) * currentRadius, center.Y + MathF.Sin(angle) * currentRadius);
            }

            if (filled)
            {
                using var brush = new SolidBrush(color);
                graphics.FillPolygon(brush, points);
            }
            using var pen = new Pen(color, 1.8f);
            graphics.DrawPolygon(pen, points);
        }

        private void DrawBackgroundCharacters(object? sender, PaintEventArgs e)
        {
            const int characterSize = 44;
            for (int i = 0; i < backgroundCharacters.Count; i++)
            {
                ImageAnimator.UpdateFrames(backgroundCharacters[i]);
                var bounds = new RectangleF(
                    characterPositions[i].X,
                    characterPositions[i].Y,
                    characterSize,
                    characterSize);
                e.Graphics.DrawImage(backgroundCharacters[i], bounds);
            }
        }

        private void MoveBackgroundCharacters(object? sender, EventArgs e)
        {
            const int characterSize = 44;
            for (int i = 0; i < characterPositions.Length; i++)
            {
                float dx = characterTargets[i].X - characterPositions[i].X;
                float dy = characterTargets[i].Y - characterPositions[i].Y;
                if (dx * dx + dy * dy < 36)
                {
                    characterTargets[i] = RandomCharacterPosition();
                    dx = characterTargets[i].X - characterPositions[i].X;
                    dy = characterTargets[i].Y - characterPositions[i].Y;
                }

                float nextX = characterPositions[i].X + dx * 0.035f + characterVelocities[i].X;
                float nextY = characterPositions[i].Y + dy * 0.035f + characterVelocities[i].Y;
                characterPositions[i] = new PointF(
                    Math.Clamp(nextX, 0, Math.Max(0, levelPanel.ClientSize.Width - characterSize)),
                    Math.Clamp(nextY, 0, Math.Max(0, levelPanel.ClientSize.Height - characterSize)));
                characterVelocities[i] = new PointF(characterVelocities[i].X * 0.84f, characterVelocities[i].Y * 0.84f);
            }
            levelPanel.Invalidate();
        }

        private void PushBackgroundCharacter(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            const float characterSize = 44;
            const float hitRadius = characterSize * 0.65f;
            int hitCharacter = -1;
            float closestDistanceSquared = hitRadius * hitRadius;

            for (int i = 0; i < characterPositions.Length; i++)
            {
                float centerX = characterPositions[i].X + characterSize / 2;
                float centerY = characterPositions[i].Y + characterSize / 2;
                float dx = centerX - e.X;
                float dy = centerY - e.Y;
                float distanceSquared = dx * dx + dy * dy;
                if (distanceSquared < closestDistanceSquared)
                {
                    closestDistanceSquared = distanceSquared;
                    hitCharacter = i;
                }
            }

            if (hitCharacter < 0)
                return;

            float pushX = characterPositions[hitCharacter].X + characterSize / 2 - e.X;
            float pushY = characterPositions[hitCharacter].Y + characterSize / 2 - e.Y;
            float distance = MathF.Sqrt(pushX * pushX + pushY * pushY);
            if (distance < 0.01f)
            {
                double angle = Random.Shared.NextDouble() * Math.PI * 2;
                pushX = (float)Math.Cos(angle);
                pushY = (float)Math.Sin(angle);
            }
            else
            {
                pushX /= distance;
                pushY /= distance;
            }

            characterVelocities[hitCharacter] = new PointF(pushX * 13f, pushY * 13f);
            float targetDistance = 110f;
            characterTargets[hitCharacter] = new PointF(
                Math.Clamp(characterPositions[hitCharacter].X + pushX * targetDistance, 0,
                    Math.Max(0, levelPanel.ClientSize.Width - characterSize)),
                Math.Clamp(characterPositions[hitCharacter].Y + pushY * targetDistance, 0,
                    Math.Max(0, levelPanel.ClientSize.Height - characterSize)));
        }

        private PointF RandomCharacterPosition()
        {
            const int characterSize = 44;
            int maxX = Math.Max(1, levelPanel.ClientSize.Width - characterSize);
            int maxY = Math.Max(1, levelPanel.ClientSize.Height - characterSize);
            return new PointF(Random.Shared.Next(maxX + 1), Random.Shared.Next(maxY + 1));
        }

        private sealed class LevelPathPanel : Panel
        {
            public LevelPathPanel()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.None;
                using var gridPen = new Pen(Color.FromArgb(25, 45, 115, 255), 1);
                for (int x = 0; x < ClientSize.Width; x += 32)
                    e.Graphics.DrawLine(gridPen, x, 0, x, ClientSize.Height);
                for (int y = 0; y < ClientSize.Height; y += 32)
                    e.Graphics.DrawLine(gridPen, 0, y, ClientSize.Width, y);
                for (int i = 0; i < 22; i++)
                {
                    int x = 26 + (i * 97 % Math.Max(1, ClientSize.Width - 52));
                    int y = 24 + (i * 71 % Math.Max(1, ClientSize.Height - 48));
                    using var brush = new SolidBrush(Color.FromArgb(145, 65, 135, 255));
                    e.Graphics.FillRectangle(brush, x, y, 3, 3);
                }
            }
        }

        private sealed class LevelCard : Button
        {
            public string MapName { get; }
            public int BestScore { get; }

            [Browsable(false)]
            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool IsSelected
            {
                get => isSelected;
                set
                {
                    isSelected = value;
                    Invalidate();
                }
            }

            private readonly int levelNumber;
            private readonly int stars;
            private bool isSelected;
            private bool hovered;

            public LevelCard(int levelNumber, string mapName, int bestScore, int stars)
            {
                this.levelNumber = levelNumber;
                MapName = mapName;
                BestScore = bestScore;
                this.stars = stars;
                Size = new Size(320, 124);
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                BackColor = Color.FromArgb(12, 17, 35);
                ForeColor = Color.White;
                Cursor = Cursors.Hand;
                TabStop = true;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                MouseEnter += (s, e) => { hovered = true; Invalidate(); };
                MouseLeave += (s, e) => { hovered = false; Invalidate(); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                bool highlighted = IsSelected || hovered;
                Color cardColor = IsSelected
                    ? Color.FromArgb(20, 42, 75)
                    : hovered ? Color.FromArgb(20, 31, 57) : Color.FromArgb(12, 17, 35);
                Color textColor = Color.White;
                Color badgeTextColor = Color.FromArgb(5, 7, 16);
                e.Graphics.Clear(cardColor);
                var borderBounds = new Rectangle(1, 1, Width - 3, Height - 3);
                using var outline = new Pen(IsSelected ? Color.FromArgb(127, 185, 255) : Color.FromArgb(35, 105, 255), IsSelected ? 2 : 1);
                e.Graphics.DrawRectangle(outline, borderBounds);
                using var accent = new SolidBrush(Color.FromArgb(35, 105, 255));
                e.Graphics.FillRectangle(accent, 12, 4, Width - 24, 3);

                using var badgeBrush = new SolidBrush(IsSelected ? Color.FromArgb(59, 130, 255) : Color.FromArgb(20, 62, 165));
                e.Graphics.FillEllipse(badgeBrush, 20, 35, 50, 50);
                using var badgeFont = new Font("Consolas", 12, FontStyle.Bold);
                using var eyebrowFont = new Font("Consolas", 7, FontStyle.Bold);
                using var titleFont = new Font("Consolas", 11, FontStyle.Bold);
                TextRenderer.DrawText(e.Graphics, levelNumber.ToString("00"), badgeFont,
                    new Rectangle(20, 35, 50, 50), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(e.Graphics, $"STAGE {levelNumber:00}", eyebrowFont,
                    new Rectangle(88, 23, 145, 18), Color.FromArgb(119, 181, 255), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(e.Graphics, MapName, titleFont,
                    new Rectangle(87, 43, 150, 28), textColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(e.Graphics, $"BEST  {BestScore:N0}", eyebrowFont,
                    new Rectangle(88, 78, 145, 18), Color.FromArgb(170, 190, 220), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                for (int i = 0; i < 3; i++)
                    DrawStar(e.Graphics, new PointF(250 + i * 16, 55), 7, i < stars ? Color.FromArgb(255, 236, 75) : Color.FromArgb(73, 83, 103), i < stars);

                if (Focused)
                {
                    using var focusPen = new Pen(Color.FromArgb(210, 210, 235, 255), 1) { DashPattern = new[] { 2f, 2f } };
                    e.Graphics.DrawRectangle(focusPen, new Rectangle(5, 5, Width - 11, Height - 11));
                }
            }
        }

        private sealed class MenuButton : Button
        {
            private readonly string icon;
            private readonly string label;
            private readonly Color topColor;
            private readonly Color bottomColor;
            private bool hovered;
            private bool pressed;

            public MenuButton(string icon, string label, Color topColor, Color bottomColor)
            {
                this.icon = icon;
                this.label = label;
                Text = $"{icon} {label}";
                this.topColor = topColor;
                this.bottomColor = bottomColor;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                ForeColor = Paper;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                MouseEnter += (s, e) => { hovered = true; Invalidate(); };
                MouseLeave += (s, e) => { hovered = false; pressed = false; Invalidate(); };
                MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } };
                MouseUp += (s, e) => { pressed = false; Invalidate(); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.None;
                bool invert = hovered || pressed;
                Color fillColor = invert ? bottomColor : topColor;
                Color textColor = invert ? topColor : bottomColor;
                using var fill = new SolidBrush(fillColor);
                e.Graphics.FillRectangle(fill, ClientRectangle);
                var borderBounds = new Rectangle(0, 0, Width - 1, Height - 1);
                using var pen = new Pen(textColor, 1);
                e.Graphics.DrawRectangle(pen, borderBounds);
                if (Focused)
                {
                    using var focusPen = new Pen(textColor, 1) { DashPattern = new[] { 2f, 2f } };
                    e.Graphics.DrawRectangle(focusPen, 4, 4, Width - 9, Height - 9);
                }

                const TextFormatFlags textFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                Size iconSize = TextRenderer.MeasureText(e.Graphics, icon, Font, Size.Empty, textFlags);
                Size labelSize = TextRenderer.MeasureText(e.Graphics, label, Font, Size.Empty, textFlags);
                const int iconGap = 6;
                int groupWidth = iconSize.Width + iconGap + labelSize.Width;
                int groupLeft = (Width - groupWidth) / 2;
                int iconTop = (Height - iconSize.Height) / 2;
                int labelTop = (Height - labelSize.Height) / 2;
                TextRenderer.DrawText(e.Graphics, icon, Font,
                    new Point(groupLeft, iconTop), textColor, textFlags);
                TextRenderer.DrawText(e.Graphics, label, Font,
                    new Point(groupLeft + iconSize.Width + iconGap, labelTop), textColor, textFlags);
            }
        }
    }
}
