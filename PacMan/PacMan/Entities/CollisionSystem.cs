using PacMan.Maps;

namespace PacMan.Entities
{
    internal class CollisionSystem
    {
        private readonly Map map;
        private readonly IReadOnlyList<Player> players;
        private readonly IReadOnlyList<Ghost> ghosts;
        private readonly Random random;
        private readonly (int row, int col)[] starts;
        private readonly Dictionary<Ghost, (int row, int col)> ghostStarts;
        private readonly float[] deathTimers;
        private readonly float[] invincibilityTimers;
        private int dotsRemaining;

        public bool IsDying => IsPlayerDying(players[0]);

        public event Action? LightCollected;
        public event Action? CoinCollected;
        public event Action? PowerItemCollected;
        public event Action? GhostEaten;
        public event Action? PlayerDied;
        public bool LightMode { get; set; }

        public bool IsGameOver { get; private set; }
        public bool IsLevelCleared { get; private set; }
        public int DotsRemaining => dotsRemaining;

        public CollisionSystem(Map map, IReadOnlyList<Player> players, IReadOnlyList<Ghost> ghosts,
                               Random random, IReadOnlyList<(int row, int col)> starts)
        {
            if (players.Count == 0 || players.Count != starts.Count)
                throw new ArgumentException("Mỗi người chơi cần một vị trí hồi sinh.", nameof(starts));
            this.map = map;
            this.players = players;
            this.ghosts = ghosts;
            this.random = random;
            this.starts = new (int row, int col)[starts.Count];
            for (int i = 0; i < starts.Count; i++)
                this.starts[i] = starts[i];
            ghostStarts = new Dictionary<Ghost, (int row, int col)>();
            foreach (Ghost ghost in ghosts)
            {
                ghostStarts[ghost] = (ghost.Row, ghost.Col);
            }
            deathTimers = new float[players.Count];
            invincibilityTimers = new float[players.Count];
            foreach (char c in map.Grid)
                if (c == '.') dotsRemaining++;
        }

        public bool IsPlayerDying(Player player) => deathTimers[GetPlayerIndex(player)] > 0f;

        public void Update(float dt)
        {
            for (int playerIndex = 0; playerIndex < players.Count; playerIndex++)
            {
                Player player = players[playerIndex];
                if (player.Lives <= 0)
                    continue;

                if (deathTimers[playerIndex] > 0f)
                {
                    deathTimers[playerIndex] -= dt;
                    if (deathTimers[playerIndex] <= 0f)
                    {
                        var start = starts[playerIndex];
                        player.SpawnAt(start.row, start.col);
                        RespawnGhosts();
                        invincibilityTimers[playerIndex] = Player.InvincibleDuration;
                    }
                    continue;
                }

                if (invincibilityTimers[playerIndex] > 0f)
                    invincibilityTimers[playerIndex] -= dt;

                EatItem(player);

                foreach (Ghost ghost in ghosts)
                {
                    if (ghost.IsDefeated)
                        continue;

                    if (!Hit(player, ghost))
                        continue;
                    OnHitGhost(player, ghost, playerIndex);
                    break;
                }
            }

            IsGameOver = true;
            foreach (Player player in players)
                IsGameOver &= player.Lives <= 0;
        }

        public bool RemoveRandomCoin(bool allowLevelClear = true)
        {
            var coins = new List<(int row, int column)>();
            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    if (map.Grid[row, column] == '.' && !IsOccupiedByPlayer(row, column))
                        coins.Add((row, column));
                }
            }

            if (coins.Count == 0)
                return false;

            var coin = coins[random.Next(coins.Count)];
            map.Grid[coin.row, coin.column] = ' ';
            dotsRemaining--;
            if (allowLevelClear && dotsRemaining <= 0)
                IsLevelCleared = true;
            return true;
        }

        public void NotifyCoinOverwritten()
        {
            if (dotsRemaining > 0)
                dotsRemaining--;
            if (dotsRemaining <= 0)
                IsLevelCleared = true;
        }

        private void EatItem(Player player)
        {
            char tile = map.Grid[player.Row, player.Col];
            if (tile == '.')
            {
                map.Grid[player.Row, player.Col] = ' ';
                player.Score += 10;
                CoinCollected?.Invoke();
                if (--dotsRemaining <= 0) IsLevelCleared = true;
            }
            else if (tile == 'A')
            {
                map.Grid[player.Row, player.Col] = ' ';
                player.Score += 100;
                player.ActivatePowerMode();
                PowerItemCollected?.Invoke();
            }
            else if (tile == 'S')
            {
                map.Grid[player.Row, player.Col] = ' ';
                player.Score += 50;
                if (LightMode)
                    LightCollected?.Invoke();   // màn fog: S mở rộng vùng sáng
                else
                {
                    player.ActivatePowerMode();
                    PowerItemCollected?.Invoke();
                }
            }
        }

        private static bool Hit(Player player, Ghost ghost)
        {
            float dx = player.PixelX - ghost.PixelX, dy = player.PixelY - ghost.PixelY;
            float radius = player.TileSize * 0.75f;
            return dx * dx + dy * dy < radius * radius;
        }

        private void OnHitGhost(Player player, Ghost ghost, int playerIndex)
        {
            if (player.IsPowerMode)
            {
                if (ghost.IsBoss && ghost.IsStunned)
                    return;

                if (ghost.IsBossMinion)
                {
                    ghost.Defeat();
                    player.Score += 200;
                    player.Heal();
                }
                else if (ghost.IsBoss)
                {
                    ghost.Stun(1.5f);
                    player.Heal();
                }
                else
                {
                    Respawn(ghost, player);
                    player.Score += 200;
                    player.Heal();
                }
                GhostEaten?.Invoke();
            }
            else if (invincibilityTimers[playerIndex] <= 0f)
            {
                --player.Lives;
                PlayerDied?.Invoke();
                if (player.Lives <= 0)
                {
                    foreach (Player other in players)
                    {
                        if (other.Lives > 0)
                        {
                            RespawnGhosts();
                            break;
                        }
                    }
                    return;
                }
                deathTimers[playerIndex] = Player.DeathDuration;
                FreezeGhosts(Player.DeathDuration);
            }
        }

        private void Respawn(Ghost ghost, Player player)
        {
            for (int i = 0; i < 100; i++)
            {
                int row = random.Next(map.Rows), column = random.Next(map.Columns);
                if (map.Grid[row, column] == '#') continue;
                if (Math.Abs(row - player.Row) + Math.Abs(column - player.Col) < 6) continue;
                if (IsOccupiedByOtherActiveGhost(ghost, row, column)) continue;
                ghost.SpawnAt(row, column);
                return;
            }
        }

        private bool IsOccupiedByOtherActiveGhost(Ghost self, int row, int column)
        {
            foreach (Ghost other in ghosts)
            {
                if (ReferenceEquals(other, self) || other.IsDefeated)
                    continue;
                if (other.Row == row && other.Col == column)
                    return true;
            }
            return false;
        }
        public void RegisterGhostStart(Ghost ghost)
        {
            RegisterGhostStart(ghost, ghost.Row, ghost.Col);
        }

        public void RegisterGhostStart(Ghost ghost, int startRow, int startCol)
        {
            ghostStarts[ghost] = (startRow, startCol);
        }

        private void RespawnGhosts()
        {
            foreach (Ghost ghost in ghosts)
            {
                if (ghost.IsDefeated)
                    continue;

                if (!ghostStarts.TryGetValue(ghost, out var start))
                    continue;

                ghost.SpawnAt(start.row, start.col);
            }
        }

        private void FreezeGhosts(float seconds)
        {
            foreach (Ghost ghost in ghosts)
                ghost.Stun(seconds);
        }

        private int GetPlayerIndex(Player player)
        {
            for (int i = 0; i < players.Count; i++)
                if (ReferenceEquals(players[i], player))
                    return i;
            throw new ArgumentException("Người chơi không thuộc màn này.", nameof(player));
        }

        private bool IsOccupiedByPlayer(int row, int column)
        {
            foreach (Player player in players)
                if (row == player.Row && column == player.Col)
                    return true;
            return false;
        }
    }
}