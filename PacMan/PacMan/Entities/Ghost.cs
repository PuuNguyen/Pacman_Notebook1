using System;
using System.Collections.Generic;
using System.Drawing;
using PacMan.Strategies;

namespace PacMan.Entities
{
    public class Ghost : Entities
    {
        private const float DefeatRespawnDelay = 5f;
        private readonly Image sprite;
        private readonly IGhostMovementStrategy movementStrategy;
        private readonly Random random;
        private Player? player;
        private IReadOnlyList<Ghost>? otherGhosts;
        private float stunnedTimer;
        private float defeatRespawnTimer;

        public bool IsBoss { get; }
        public bool IsBossMinion { get; }
        public bool IsDefeated { get; private set; }
        public bool IsStunned => stunnedTimer > 0f;
        public bool IsReadyForRespawn => IsDefeated && defeatRespawnTimer <= 0f;
        public bool IsSpawning { get; private set; }

        public Ghost(
            int tileSize,
            Image sprite,
            IGhostMovementStrategy movementStrategy,
            Random random,
            float speed = 102f,
            bool isBoss = false,
            bool isBossMinion = false)
            : base(tileSize, speed)
        {
            this.sprite = sprite ?? throw new ArgumentNullException(nameof(sprite));
            this.movementStrategy = movementStrategy ?? throw new ArgumentNullException(nameof(movementStrategy));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            IsBoss = isBoss;
            IsBossMinion = isBossMinion;
            IsSpawning = isBoss;
        }

        public void SetPlayerTarget(Player player)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
        }

        public void SetOtherGhosts(IReadOnlyList<Ghost> ghosts)
        {
            otherGhosts = ghosts ?? throw new ArgumentNullException(nameof(ghosts));
        }

        public void CompleteSpawn()
        {
            IsSpawning = false;
        }

        public void Stun(float seconds)
        {
            if (IsDefeated)
                return;

            stunnedTimer = Math.Max(stunnedTimer, seconds);
        }

        public void Defeat()
        {
            if (IsDefeated)
                return;

            IsDefeated = true;
            defeatRespawnTimer = DefeatRespawnDelay;
            IsSpawning = false;
            DirX = 0;
            DirY = 0;
        }

        public override void Update(float dt, char[,] grid)
        {
            if (IsDefeated)
            {
                defeatRespawnTimer = Math.Max(0f, defeatRespawnTimer - dt);
                return;
            }

            if (stunnedTimer > 0f)
            {
                stunnedTimer -= dt;
                return;
            }

            if (IsBoss && IsSpawning)
                return;

            if (player == null)
                throw new InvalidOperationException("Ghost chưa được gán Player target.");

            if (IsAtTileCenter(0.01f) || (DirX == 0 && DirY == 0))
            {
                int prevDirX = DirX;
                int prevDirY = DirY;
                SnapToTileCenter();
                var preferred = movementStrategy.ChooseDirection(
                    this,
                    player,
                    grid,
                    random);
                (DirX, DirY) = ChooseSafeDirection(grid, preferred, prevDirX, prevDirY);
            }
            else if (WillCollideWithOtherGhostNextStep(dt, DirX, DirY))
            {
                int revX = -DirX;
                int revY = -DirY;
                if (!WillCollideWithOtherGhostNextStep(dt, revX, revY))
                {
                    if (CanMoveTo(Row + revY, Col + revX, grid))
                    {
                        DirX = revX;
                        DirY = revY;
                    }
                    else
                    {
                        StepBackToTileCenter(dt);
                        return;
                    }
                }
                else
                {
                    return;
                }
            }

            if ((DirX != 0 || DirY != 0) && !WillCollideWithOtherGhostNextStep(dt, DirX, DirY))
                MoveInCurrentDirection(dt, grid);
        }

        private (int dx, int dy) ChooseSafeDirection(
            char[,] grid,
            (int dx, int dy) preferred,
            int prevDirX,
            int prevDirY)
        {
            if ((preferred.dx != 0 || preferred.dy != 0) &&
                CanMoveTo(Row + preferred.dy, Col + preferred.dx, grid) &&
                !IsTileBlockedByOtherGhost(Row + preferred.dy, Col + preferred.dx))
            {
                return preferred;
            }

            var nonReverseOptions = new List<(int dx, int dy)>();
            (int dx, int dy)? reverseOption = null;

            foreach (var dir in GhostMovementHelper.Directions)
            {
                int nextRow = Row + dir.dy;
                int nextCol = Col + dir.dx;
                if (!CanMoveTo(nextRow, nextCol, grid) || IsTileBlockedByOtherGhost(nextRow, nextCol))
                    continue;

                if (prevDirX != 0 || prevDirY != 0)
                {
                    if (dir.dx == -prevDirX && dir.dy == -prevDirY)
                    {
                        reverseOption = dir;
                        continue;
                    }
                }

                nonReverseOptions.Add(dir);
            }

            if (nonReverseOptions.Count > 0)
                return nonReverseOptions[random.Next(nonReverseOptions.Count)];

            if (reverseOption.HasValue)
                return reverseOption.Value;

            return (0, 0);
        }

        private bool IsTileBlockedByOtherGhost(int row, int col)
        {
            if (otherGhosts == null)
                return false;

            for (int i = 0; i < otherGhosts.Count; i++)
            {
                Ghost other = otherGhosts[i];
                if (ReferenceEquals(other, this) || other.IsDefeated)
                    continue;

                if (other.Row == row && other.Col == col)
                    return true;

                if ((other.DirX != 0 || other.DirY != 0) &&
                    other.Row + other.DirY == row &&
                    other.Col + other.DirX == col)
                    return true;
            }

            return false;
        }

        private bool WillCollideWithOtherGhostNextStep(float dt, int dx, int dy)
        {
            if (otherGhosts == null || (dx == 0 && dy == 0))
                return false;

            float nextX = PixelX + dx * Speed * dt;
            float nextY = PixelY + dy * Speed * dt;
            float minDistance = TileSize * 0.92f;
            float minDistanceSq = minDistance * minDistance;

            for (int i = 0; i < otherGhosts.Count; i++)
            {
                Ghost other = otherGhosts[i];
                if (ReferenceEquals(other, this) || other.IsDefeated)
                    continue;

                float approachDot = (other.PixelX - PixelX) * dx + (other.PixelY - PixelY) * dy;
                if (approachDot <= 0f)
                    continue;

                float diffX = nextX - other.PixelX;
                float diffY = nextY - other.PixelY;
                if (diffX * diffX + diffY * diffY < minDistanceSq)
                    return true;
            }

            return false;
        }

        private void StepBackToTileCenter(float dt)
        {
            float targetX = Col * TileSize;
            float targetY = Row * TileSize;
            float step = Speed * dt;

            float diffX = targetX - PixelX;
            if (Math.Abs(diffX) <= step)
                PixelX = targetX;
            else
                PixelX += Math.Sign(diffX) * step;

            float diffY = targetY - PixelY;
            if (Math.Abs(diffY) <= step)
                PixelY = targetY;
            else
                PixelY += Math.Sign(diffY) * step;

            if (IsAtTileCenter(0.01f))
            {
                SnapToTileCenter();
                DirX = 0;
                DirY = 0;
            }
        }

        public override void Render(Graphics g)
        {
            if (IsDefeated)
                return;

            var rectangle = new RectangleF(PixelX, PixelY, TileSize, TileSize);
            g.FillRectangle(Brushes.Black, rectangle);
            DrawOrientedSprite(g, sprite, rectangle);
        }
    }
}
