using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using PacMan.Core;
using PacMan.Entities;
using PacMan.Scenes;
using PacMan.Strategies;
using PacMan.Maps;
using LiteDB;

namespace WinFormsApp1
{
    public class MapViewForm : Form
    {
        private const int TileSize = 30;
        private readonly bool fogMode;
        private readonly Map map;
        private readonly MemoryStream pacmanStream;
        private readonly Image pacmanImage;
        private readonly MemoryStream greenGhostStream;
        private readonly Image greenGhostImage;
        private readonly MemoryStream redGhostStream;
        private readonly Image redGhostImage;
        private readonly MemoryStream yellowGhostStream;
        private readonly Image yellowGhostImage;
        private readonly MemoryStream orangeGhostStream;
        private readonly Image orangeGhostImage;
        private readonly MemoryStream whiteGhostStream;
        private readonly Image whiteGhostImage;
        private readonly MemoryStream bossGhostStream;
        private readonly Image bossGhostImage;
        private readonly MemoryStream coinStream;
        private readonly Image coinImage;
        private readonly MemoryStream appleStream;
        private readonly Image appleImage;
        private readonly InputManager input;
        private readonly PlayScene playScene;
        private readonly GameLoop gameLoop;
        private readonly Label scoreLabel;
        private readonly Label? secondScoreLabel;
        private readonly Label livesLabel;
        private readonly Label? secondLivesLabel;
        private readonly Label? timerLabel;
        private readonly Label rageModeLabel;
        private readonly Label soundLabel;
        private readonly Image heartImage;
        private readonly bool timedChallenge;
        private readonly bool hasOpponent;
        private readonly bool computerOpponent;
        private readonly string playerOneName;
        private string opponentName => computerOpponent ? "MÁY" : "PLAYER 2";

        private Panel resultPanel = null!;
        private Label resultTitleLabel = null!;
        private Label resultDetailLabel = null!;
        private Button replayButton = null!;
        private Button exitButton = null!;
        private bool gameEnded;
        private bool lastGameWon;
        public bool ReplayRequested { get; private set; }

        public MapViewForm(Map map, string title, GameMode gameMode = GameMode.OnePlayer, string playerOneName = "PLAYER 1")
        {
            this.map = map;
            hasOpponent = gameMode != GameMode.OnePlayer;
            computerOpponent = gameMode == GameMode.PlayerVersusComputer;
            this.playerOneName = playerOneName;
            input = new InputManager();
            fogMode = string.Equals(
                Path.GetFileNameWithoutExtension(title), "Map3", StringComparison.OrdinalIgnoreCase);
            timedChallenge = string.Equals(
                Path.GetFileNameWithoutExtension(title), "Map2", StringComparison.OrdinalIgnoreCase);

            pacmanStream = new MemoryStream(global::PacMan.Properties.Resources.pacman);
            pacmanImage = Image.FromStream(pacmanStream);
            greenGhostStream = new MemoryStream(global::PacMan.Properties.Resources.GreenGhost);
            greenGhostImage = Image.FromStream(greenGhostStream);
            redGhostStream = new MemoryStream(global::PacMan.Properties.Resources.RedGhost);
            redGhostImage = Image.FromStream(redGhostStream);
            yellowGhostStream = new MemoryStream(global::PacMan.Properties.Resources.YellowGhost);
            yellowGhostImage = Image.FromStream(yellowGhostStream);
            orangeGhostStream = new MemoryStream(global::PacMan.Properties.Resources.OrangeGhost);
            orangeGhostImage = Image.FromStream(orangeGhostStream);
            whiteGhostStream = new MemoryStream(global::PacMan.Properties.Resources.WhiteGhost);
            whiteGhostImage = Image.FromStream(whiteGhostStream);
            bossGhostStream = new MemoryStream(global::PacMan.Properties.Resources.BossGhost);
            bossGhostImage = Image.FromStream(bossGhostStream);
            coinStream = new MemoryStream(global::PacMan.Properties.Resources.Coin);
            coinImage = Image.FromStream(coinStream);
            appleStream = new MemoryStream(global::PacMan.Properties.Resources.k);
            appleImage = Image.FromStream(appleStream);
            heartImage = global::PacMan.Properties.Resources.heart;

            var ghostSprites = new Dictionary<char, Image>
            {
                ['G'] = greenGhostImage,
                ['R'] = redGhostImage,
                ['O'] = orangeGhostImage,
                ['Y'] = yellowGhostImage,
                ['B'] = bossGhostImage,
                ['W'] = whiteGhostImage
            };

            // Áp movement vào ghost (hiện tại tạm áp vào map 1)
            Func<char, IGhostMovementStrategy> strategyFactory =
    GhostStrategyFactory.CreateForMap(title);
            playScene = new PlayScene(
                map: map,
                input: input,
                playerImage: pacmanImage,
                ghostSprites: ghostSprites,
                strategyFactory: strategyFactory,
                tileSize: TileSize,
                timedChallenge: timedChallenge,
                challengeDuration: 60f,
                twoPlayerMode: hasOpponent,
                computerOpponent: computerOpponent,
                fogMode: fogMode);

            scoreLabel = new Label
            {
                Location = new Point(10, map.Rows * TileSize + 12),
                AutoSize = true,
                ForeColor = Color.White,
                Font = GameFonts.Hud,
                Text = hasOpponent ? "P1: 0" : "SCORE: 0"
            };
            Controls.Add(scoreLabel);
            scoreLabel.UseCompatibleTextRendering = true;

            secondScoreLabel = hasOpponent
                ? new Label
                {
                    Location = new Point(scoreLabel.Left, scoreLabel.Top + 28),
                    AutoSize = true,
                    ForeColor = Color.Gold,
                    Font = GameFonts.Hud,
                    Text = computerOpponent ? "MÁY: 0" : "P2: 0"
                }
                : null;
            if (secondScoreLabel != null)
            {
                Controls.Add(secondScoreLabel);
                secondScoreLabel.UseCompatibleTextRendering = true;
            }

            timerLabel = timedChallenge
                ? new Label
                {
                    AutoSize = true,
                    ForeColor = Color.White,
                    Font = GameFonts.Hud,
                    Text = "TIME: 01:00"
                }
                : null;
            if (timerLabel != null)
            {
                Controls.Add(timerLabel);
                timerLabel.Location = new Point(secondScoreLabel?.Right + 24 ?? scoreLabel.Right + 24, scoreLabel.Top);
                timerLabel.UseCompatibleTextRendering = true;
            }

            livesLabel = new Label
            {
                AutoSize = true,
                ForeColor = Color.White,
                Font = GameFonts.Hud,
                Text = "LIVES:"
            };
            Controls.Add(livesLabel);
            livesLabel.Location = new Point(
                timerLabel?.Right + 24 ?? secondScoreLabel?.Right + 24 ?? scoreLabel.Right + 30, scoreLabel.Top);
            livesLabel.UseCompatibleTextRendering = true;

            secondLivesLabel = hasOpponent
                ? new Label
                {
                    AutoSize = true,
                    ForeColor = Color.Gold,
                    Font = GameFonts.Hud,
                    Text = computerOpponent ? "MÁY LIVES:" : "P2 LIVES:"
                }
                : null;
            if (secondLivesLabel != null)
            {
                Controls.Add(secondLivesLabel);
                secondLivesLabel.Location = new Point(secondScoreLabel!.Right + 24, secondScoreLabel.Top);
                secondLivesLabel.UseCompatibleTextRendering = true;
            }

            rageModeLabel = new Label
            {
                AutoSize = true,
                ForeColor = Color.Orange,
                Font = GameFonts.Hud,
                Text = "RAGE: 0.0s",
                Visible = false
            };
            Controls.Add(rageModeLabel);
            rageModeLabel.Location = new Point(10, map.Rows * TileSize + (hasOpponent ? 68 : 40));
            rageModeLabel.UseCompatibleTextRendering = true;

            soundLabel = new Label
            {
                AutoSize = true,
                Font = GameFonts.Hud,
                Cursor = Cursors.Hand,
                UseCompatibleTextRendering = true
            };
            Controls.Add(soundLabel);
            soundLabel.Click += (s, e) =>
            {
                SoundManager.ToggleMute();
                UpdateSoundLabel();
            };
            UpdateSoundLabel();

            BuildResultPanel();

            playScene.Won += () => BeginInvoke(() =>
                EndGame(true, BuildResultMessage("Đã thu thập hết điểm!")));
            playScene.Lost += () => BeginInvoke(() =>
                EndGame(false, BuildResultMessage(playScene.HasTimedOut ? "Hết thời gian!" : "Game Over! Ma đã bắt hết người chơi.")));

            Text = title;
            BackColor = Color.Black;
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(map.Columns * TileSize, map.Rows * TileSize + (hasOpponent ? 96 : 68));  //chừa chỗ hiện score, live và rage
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Paint += (s, e) => DrawMap(e.Graphics);
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.M)
                {
                    SoundManager.ToggleMute();
                    UpdateSoundLabel();
                    return;
                }

                input.KeyDown(e.KeyCode);
            };
            KeyUp += (s, e) => input.KeyUp(e.KeyCode);
            Deactivate += (s, e) => input.Clear();

            gameLoop = new GameLoop(this, playScene, attachPaint: false);
            Shown += (s, e) =>
            {
                SoundManager.PlayStart();
                gameLoop.Start();
            };

            ImageAnimator.Animate(pacmanImage, FrameChanged);
            ImageAnimator.Animate(greenGhostImage, FrameChanged);
            ImageAnimator.Animate(yellowGhostImage, FrameChanged);
            ImageAnimator.Animate(orangeGhostImage, FrameChanged);
            ImageAnimator.Animate(redGhostImage, FrameChanged);
            ImageAnimator.Animate(bossGhostImage, FrameChanged);
            ImageAnimator.Animate(whiteGhostImage, FrameChanged);
            ImageAnimator.Animate(coinImage, FrameChanged);
            ImageAnimator.Animate(appleImage, FrameChanged);
            FormClosed += (s, e) =>
            {
                SoundManager.StopAll();
                gameLoop.Dispose();
                ImageAnimator.StopAnimate(pacmanImage, FrameChanged);
                ImageAnimator.StopAnimate(greenGhostImage, FrameChanged);
                ImageAnimator.StopAnimate(yellowGhostImage, FrameChanged);
                ImageAnimator.StopAnimate(orangeGhostImage, FrameChanged);
                ImageAnimator.StopAnimate(redGhostImage, FrameChanged);
                ImageAnimator.StopAnimate(coinImage, FrameChanged);
                ImageAnimator.StopAnimate(bossGhostImage, FrameChanged);
                ImageAnimator.StopAnimate(whiteGhostImage, FrameChanged);
                ImageAnimator.StopAnimate(appleImage, FrameChanged);
                pacmanImage.Dispose();
                pacmanStream.Dispose();
                greenGhostImage.Dispose();
                greenGhostStream.Dispose();
                redGhostImage.Dispose();
                redGhostStream.Dispose();
                yellowGhostImage.Dispose();
                yellowGhostStream.Dispose();
                orangeGhostImage.Dispose();
                orangeGhostStream.Dispose();
                coinImage.Dispose();
                coinStream.Dispose();
                appleImage.Dispose();
                appleStream.Dispose();
                bossGhostImage.Dispose();
                bossGhostStream.Dispose();
                whiteGhostImage.Dispose();
                whiteGhostStream.Dispose();
            };

        }

        private void DrawMap(Graphics g)
        {
            string text = $"SCORE: {playScene.Player.Score}";
            if (hasOpponent)
            {
                text = $"P1: {playScene.Player.Score}";
                string secondText = $"{(computerOpponent ? "MÁY" : "P2")}: {playScene.SecondPlayer?.Score ?? 0}";
                if (scoreLabel.Text != text) scoreLabel.Text = text;
                if (secondScoreLabel!.Text != secondText) secondScoreLabel.Text = secondText;
            }
            else if (scoreLabel.Text != text)
            {
                scoreLabel.Text = text;
            }
            if (timerLabel != null)
            {
                int seconds = (int)Math.Ceiling(playScene.TimeRemaining);
                timerLabel.Text = $"TIME: {seconds / 60:00}:{seconds % 60:00}";
                timerLabel.ForeColor = seconds <= 30 ? Color.OrangeRed : Color.White;
            }

            float rageSeconds = Math.Clamp(playScene.RageModeTimeRemaining, 0f, Player.PowerDuration);
            bool rageModeActive = rageSeconds > 0f;
            rageModeLabel.Visible = rageModeActive;
            if (rageModeActive)
                rageModeLabel.Text = $"RAGE: {rageSeconds:0.0}s";
            livesLabel.Text = hasOpponent ? "P1 LIVES:" : "LIVES:";
            livesLabel.Location = new Point(
                timerLabel?.Right + 24 ?? secondScoreLabel?.Right + 24 ?? scoreLabel.Right + 30, scoreLabel.Top);
            if (secondLivesLabel != null)
            {
                secondLivesLabel.Text = computerOpponent ? "MÁY LIVES:" : "P2 LIVES:";
                secondLivesLabel.Location = new Point(secondScoreLabel!.Right + 24, secondScoreLabel.Top);
            }

            ImageAnimator.UpdateFrames(pacmanImage);
            ImageAnimator.UpdateFrames(greenGhostImage);
            ImageAnimator.UpdateFrames(redGhostImage);
            ImageAnimator.UpdateFrames(yellowGhostImage);
            ImageAnimator.UpdateFrames(orangeGhostImage);
            ImageAnimator.UpdateFrames(coinImage);
            ImageAnimator.UpdateFrames(appleImage);
            ImageAnimator.UpdateFrames(bossGhostImage);
            ImageAnimator.UpdateFrames(whiteGhostImage);
            using var floorBrush = new SolidBrush(Color.Black);
            using var wallBrush = new SolidBrush(Color.Blue);
            using var wallBorderPen = new Pen(Color.Black);

            for (int row = 0; row < map.Rows; row++)
            {
                for (int col = 0; col < map.Columns; col++)
                {
                    var rect = new Rectangle(col * TileSize, row * TileSize, TileSize, TileSize);
                    char tile = map.Grid[row, col];
                    switch (tile)
                    {
                        case '#':
                            g.FillRectangle(wallBrush, rect);
                            g.DrawRectangle(wallBorderPen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                            break;

                        case '.':
                            DrawSprite(g, coinImage, rect, floorBrush);
                            break;

                        case 'A':
                            DrawSprite(g, appleImage, rect, floorBrush);
                            break;

                        case 'S' when fogMode:
                            g.FillRectangle(floorBrush, rect);
                            DrawLightOrb(g, rect);
                            break;

                        case 'P':
                            DrawSprite(g, pacmanImage, rect, floorBrush);
                            break;

                        case 'G':
                            DrawSprite(g, greenGhostImage, rect, floorBrush);
                            break;

                        case 'R':
                            DrawSprite(g, redGhostImage, rect, floorBrush);
                            break;

                        case 'O':
                            DrawSprite(g, orangeGhostImage, rect, floorBrush);
                            break;

                        case 'Y':
                            DrawSprite(g, yellowGhostImage, rect, floorBrush);
                            break;

                        case 'B':
                            DrawSprite(g, bossGhostImage, rect, floorBrush);
                            break;

                        case 'W':
                            DrawSprite(g, whiteGhostImage, rect, floorBrush);
                            break;

                        default:
                            g.FillRectangle(floorBrush, rect);
                            break;
                    }
                }
            }

            playScene.Render(g);
            DrawHearts(g);

            using (var dividerPen = new Pen(Color.FromArgb(33, 33, 222), 2f))
                g.DrawLine(dividerPen, 0, map.Rows * TileSize, map.Columns * TileSize, map.Rows * TileSize);

            if (rageModeActive)
                DrawRageBar(g, rageSeconds);

            if (gameEnded)
            {
                using var dimBrush = new SolidBrush(Color.FromArgb(165, 5, 1, 15));
                g.FillRectangle(dimBrush, 0, 0, map.Columns * TileSize, map.Rows * TileSize);
            }
        }

        private void DrawRageBar(Graphics g, float rageSeconds)
        {
            const int barWidth = 170;
            const int barHeight = 14;
            int x = rageModeLabel.Right + 10;
            int y = rageModeLabel.Top + (rageModeLabel.Height - barHeight) / 2;
            var trackRect = new Rectangle(x, y, barWidth, barHeight);

            float ratio = Math.Clamp(rageSeconds / Player.PowerDuration, 0f, 1f);
            Color fillColor = ratio > 0.5f
                ? Color.FromArgb(255, 238, 0)
                : ratio > 0.25f ? Color.Orange : Color.OrangeRed;

            using var trackBrush = new SolidBrush(Color.FromArgb(11, 11, 58));
            using var fillBrush = new SolidBrush(fillColor);
            using var borderPen = new Pen(Color.FromArgb(33, 33, 222), 2f);
            g.FillRectangle(trackBrush, trackRect);
            int fillWidth = (int)Math.Round((barWidth - 4) * ratio);
            if (fillWidth > 0)
                g.FillRectangle(fillBrush, x + 2, y + 2, fillWidth, barHeight - 4);
            g.DrawRectangle(borderPen, x, y, barWidth, barHeight);
        }

        private static void DrawLightOrb(Graphics g, Rectangle rect)
        {
            using var halo = new SolidBrush(Color.FromArgb(90, 120, 220, 255));
            using var core = new SolidBrush(Color.FromArgb(255, 235, 255, 255));
            g.FillEllipse(halo, rect.X + 3, rect.Y + 3, rect.Width - 6, rect.Height - 6);
            g.FillEllipse(core, rect.X + 9, rect.Y + 9, rect.Width - 18, rect.Height - 18);
        }

        private static void DrawSprite(Graphics g, Image image, Rectangle rect, Brush background)
        {
            g.FillRectangle(background, rect);
            g.DrawImage(image, rect);
        }

        private void FrameChanged(object? sender, EventArgs e)
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(Invalidate);
            }
        }

        private string BuildResultMessage(string summary)
        {
            if (!hasOpponent || playScene.SecondPlayer == null)
                return $"{summary}\nĐiểm: {playScene.Player.Score}";

            int playerTwoScore = playScene.SecondPlayer.Score;
            string result = playScene.Player.Score == playerTwoScore
                ? "Hai người hòa!"
                : playScene.Player.Score > playerTwoScore
                    ? $"{playerOneName} thắng!"
                    : computerOpponent ? "MÁY thắng!" : "PLAYER 2 thắng!";
            return $"{summary}\n{playerOneName}: {playScene.Player.Score} điểm\n{opponentName}: {playerTwoScore} điểm\n{result}";
        }

        private void BuildResultPanel()
        {
            resultPanel = new Panel
            {
                Size = new Size(450, 270),
                BackColor = Color.FromArgb(11, 11, 58),
                Visible = false
            };
            resultPanel.Paint += (s, e) =>
            {
                Color borderColor = lastGameWon ? Color.FromArgb(255, 238, 0) : Color.OrangeRed;
                using var pen = new Pen(borderColor, 3f);
                e.Graphics.DrawRectangle(pen, 1, 1, resultPanel.Width - 3, resultPanel.Height - 3);
            };
            resultTitleLabel = new Label
            {
                Bounds = new Rectangle(15, 16, 420, 52),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = GameFonts.ResultTitle,
                UseCompatibleTextRendering = true
            };
            resultDetailLabel = new Label
            {
                Bounds = new Rectangle(20, 72, 410, 122),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Font = GameFonts.ResultBody,
                UseCompatibleTextRendering = true
            };
            replayButton = MakeResultButton("PLAY AGAIN", new Point(75, 206), isPrimary: true);
            exitButton = MakeResultButton("EXIT", new Point(235, 206), isPrimary: false);
            replayButton.Click += (s, e) =>
            {
                SoundManager.PlayClick();
                Replay();
            };
            exitButton.Click += (s, e) =>
            {
                SoundManager.PlayBack();
                Close();
            };

            resultPanel.Controls.AddRange(new Control[] { resultTitleLabel, resultDetailLabel, replayButton, exitButton });
            Controls.Add(resultPanel);
        }

        private static Button MakeResultButton(string text, Point location, bool isPrimary)
        {
            var button = new Button
            {
                Text = text,
                Bounds = new Rectangle(location, new Size(140, 42)),
                FlatStyle = FlatStyle.Flat,
                BackColor = isPrimary ? Color.FromArgb(255, 238, 0) : Color.FromArgb(5, 1, 15),
                ForeColor = isPrimary ? Color.FromArgb(5, 1, 15) : Color.FromArgb(244, 241, 255),
                Font = GameFonts.ResultButton,
                Cursor = Cursors.Hand,
                UseCompatibleTextRendering = true
            };
            button.FlatAppearance.BorderColor = isPrimary ? Color.FromArgb(255, 238, 0) : Color.FromArgb(33, 33, 222);
            button.FlatAppearance.BorderSize = 2;
            button.FlatAppearance.MouseOverBackColor = isPrimary ? Color.White : Color.FromArgb(18, 22, 88);
            return button;
        }

        private void Replay()
        {
            ReplayRequested = true;
            Close();
        }

        private int GetSavedBestScore()
        {
            try
            {
                int round = Provider.GetRoundNumber(Text);
                return Provider.GetBestScores(playerOneName).TryGetValue(round, out int best) ? best : 0;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is LiteException)
            {
                return 0;
            }
        }

        private void EndGame(bool isWin, string message)
        {
            if (gameEnded) return;
            gameEnded = true;
            lastGameWon = isWin;
            gameLoop.Stop();

            int bestScore = Math.Max(playScene.Player.Score, playScene.SecondPlayer?.Score ?? 0);
            int previousBest = GetSavedBestScore(); 
            try
            {
                MapBrowserForm.RecordBestScore(playerOneName, Text, bestScore);
            }
            catch (LiteException exception)
            {
                MessageBox.Show(this, "Không lưu được điểm vào LiteDB: " + exception.Message,
                    "Lỗi database", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            int highScore = Math.Max(bestScore, previousBest);

            resultTitleLabel.Text = isWin ? "YOU WIN!" : "GAME OVER";
            resultTitleLabel.ForeColor = isWin ? Color.Gold : Color.OrangeRed;
            resultDetailLabel.Text = $"{message}\nKỷ lục: {highScore:N0}";

            resultPanel.Location = new Point(
                (ClientSize.Width - resultPanel.Width) / 2,
                (map.Rows * TileSize - resultPanel.Height) / 2);
            resultPanel.Visible = true;
            resultPanel.BringToFront();
            resultPanel.Invalidate();
            Invalidate();
            replayButton.Focus();
        }

        private void UpdateSoundLabel()
        {
            soundLabel.Text = SoundManager.IsMuted ? "SFX: OFF [M]" : "SFX: ON [M]";
            soundLabel.ForeColor = SoundManager.IsMuted ? Color.Gray : Color.LimeGreen;
            int hudBottomRowY = map.Rows * TileSize + (hasOpponent ? 68 : 40);
            soundLabel.Location = new Point(
                Math.Max(10, map.Columns * TileSize - soundLabel.PreferredWidth - 10),
                hudBottomRowY);
        }

        private void DrawHearts(Graphics g)
        {
            const int size = 24, gap = 6;
            int x = livesLabel.Right + 10;
            int y = livesLabel.Top + (livesLabel.Height - size) / 2;

            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;               

            for (int i = 0; i < playScene.Player.Lives; i++)
                g.DrawImage(heartImage, x + i * (size + gap), y, size, size);

            if (playScene.SecondPlayer != null && secondLivesLabel != null)
            {
                int secondX = secondLivesLabel.Right + 10;
                int secondY = secondLivesLabel.Top + (secondLivesLabel.Height - size) / 2;
                for (int i = 0; i < playScene.SecondPlayer.Lives; i++)
                    g.DrawImage(heartImage, secondX + i * (size + gap), secondY, size, size);
            }
        }
    }
}