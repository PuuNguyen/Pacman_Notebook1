using System;
using System.Drawing;

namespace PacMan.Entities
{
    public class Player : Entities
    {
        public const int MaxLives = 3;
        public int Lives { get; set; } = 3;
        public int Score { get; set; } = 0;
        public const float PowerDuration = 10f;
        public const float InvincibleDuration = 2f;
        public const float FreezeDuration = 1f;
        public const float DeathDuration = 1.5f;
        public bool IsPowerMode { get; set; } = false;
        public float PowerModeTimer { get; set; } = 0f;

        public float FrozenTimer { get; private set; }
        public void Freeze(float seconds) => FrozenTimer = seconds;

        public void Heal() => Lives = Math.Min(Lives + 1, MaxLives);
        public void ResetLives() => Lives = MaxLives;

        private readonly Image? sprite;
        private readonly Color? outlineColor;
        private float _mouthAnimTime;

        public Player(int tileSize, float speed = 120f, Image? sprite = null, Color? outlineColor = null) : base(tileSize, speed)
        {
            this.sprite = sprite;
            this.outlineColor = outlineColor;
        }

        public void SetDesiredDirection(int dx, int dy)
        {
            if (dx != 0 || dy != 0)
            {
                DesiredDirX = dx;
                DesiredDirY = dy;
            }
        }

        public override void Update(float dt, char[,] grid)
        {
            if (FrozenTimer > 0f) { FrozenTimer -= dt; return; }

            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            if (rows == 0 || cols == 0) return;

            if (IsPowerMode)
            {
                PowerModeTimer -= dt;
                if (PowerModeTimer <= 0f)
                {
                    PowerModeTimer = 0f;
                    IsPowerMode = false;
                }
            }

            bool hasDesired = DesiredDirX != 0 || DesiredDirY != 0;
            bool isReversing = hasDesired &&
                               (DirX != 0 || DirY != 0) &&
                               DesiredDirX == -DirX &&
                               DesiredDirY == -DirY;

            if (isReversing)
            {
                DirX = DesiredDirX;
                DirY = DesiredDirY;
            }
            else if (IsAtTileCenter(0.01f) &&
                     hasDesired &&
                     (DesiredDirX != DirX || DesiredDirY != DirY) &&
                     CanMoveTo(Row + DesiredDirY, Col + DesiredDirX, grid))
            {
                SnapToTileCenter();
                DirX = DesiredDirX;
                DirY = DesiredDirY;
            }

            MoveInCurrentDirection(dt, grid);

            if (DirX != 0 || DirY != 0)
                _mouthAnimTime += dt * 12f;
        }

        public override void Render(Graphics g)
        {
            var rectangle = new RectangleF(PixelX, PixelY, TileSize, TileSize);

            g.FillRectangle(Brushes.Black, rectangle);

            if (sprite != null)
            {
                DrawOrientedSprite(g, sprite, rectangle);
                if (outlineColor.HasValue)
                {
                    using var outline = new Pen(outlineColor.Value, 2);
                    g.DrawEllipse(outline, RectangleF.Inflate(rectangle, -2, -2));
                }
            }
            else
            {
                g.FillEllipse(Brushes.Yellow, rectangle);
            }
        }

        public void ActivatePowerMode()
        {
            IsPowerMode = true;
            PowerModeTimer = PowerDuration;
        }
    }
}
