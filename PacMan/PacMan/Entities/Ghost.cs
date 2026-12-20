using System;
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
            float speed = 75f,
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

        public void ClearStun()
        {
            stunnedTimer = 0f;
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

            float snapThreshold = Math.Max(2f, Speed * dt * 1.2f);
            if (IsAtTileCenter(snapThreshold) || (DirX == 0 && DirY == 0))
            {
                SnapToTileCenter();
                (DirX, DirY) = movementStrategy.ChooseDirection(
                    this,
                    player,
                    grid,
                    random);
            }

            MoveInCurrentDirection(dt, grid);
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
