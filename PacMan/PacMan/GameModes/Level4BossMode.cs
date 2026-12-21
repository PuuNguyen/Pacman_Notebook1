using System;
using System.Collections.Generic;
using System.Drawing;
using PacMan.Entities;
using PacMan.Maps;
using PacMan.Strategies;

namespace PacMan.GameModes
{
    public class Level4BossMode
    {
        private const float BossMinionSpawnDelay = 1f;
        private const int BossMinionCount = 3;
        private const float RageItemRespawnDelay = 30f;

        private readonly Map map;
        private readonly IReadOnlyList<Player> players;
        private readonly List<Ghost> ghosts;
        private readonly IReadOnlyDictionary<char, Image> ghostSprites;
        private readonly Func<char, IGhostMovementStrategy> strategyFactory;
        private readonly Random random;
        private readonly Ghost boss;
        private readonly (int row, int col) bossStartPosition;
        private readonly List<(int row, int col)> initialMinionStarts = new();
        private float spawnElapsed;
        private float rageItemRespawnElapsed;
        private bool minionsSpawned;
        private bool rageItemSpawned;
        private bool rageModeWasActive;
        private readonly Action<Ghost, int, int>? registerGhostStart;
        private readonly Action? onCoinOverwritten;

        public Level4BossMode(
            Map map,
            IReadOnlyList<Player> players,
            List<Ghost> ghosts,
            IReadOnlyDictionary<char, Image> ghostSprites,
            Func<char, IGhostMovementStrategy> strategyFactory,
            Random random,
            Action<Ghost, int, int>? registerGhostStart = null,
            Action? onCoinOverwritten = null)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            this.players = players ?? throw new ArgumentNullException(nameof(players));
            if (players.Count == 0)
                throw new ArgumentException("Level4BossMode cần ít nhất một Player.", nameof(players));
            this.ghosts = ghosts ?? throw new ArgumentNullException(nameof(ghosts));
            this.ghostSprites = ghostSprites ?? throw new ArgumentNullException(nameof(ghostSprites));
            this.strategyFactory = strategyFactory ?? throw new ArgumentNullException(nameof(strategyFactory));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.registerGhostStart = registerGhostStart;
            this.onCoinOverwritten = onCoinOverwritten;

            boss = FindBoss(ghosts) ?? throw new ArgumentException(
                "Level4BossMode cần một Boss trong danh sách Ghost.", nameof(ghosts));
            bossStartPosition = (boss.Row, boss.Col);

            rageItemSpawned = TrySpawnRageItem();
        }

        public void Update(float dt)
        {
            UpdateRageItem(dt);

            if (!minionsSpawned)
            {
                spawnElapsed += dt;
                if (spawnElapsed < BossMinionSpawnDelay || !SpawnBossMinions(BossMinionCount))
                    return;

                boss.CompleteSpawn();
                minionsSpawned = true;
                return;
            }

            int missingMinionCount = BossMinionCount - GetActiveBossMinionCount();
            if (missingMinionCount <= 0)
                return;

            int readyMinionCount = GetReadyBossMinionCount();
            if (readyMinionCount > 0)
                SpawnBossMinions(Math.Min(missingMinionCount, readyMinionCount));
        }

        private bool SpawnBossMinions(int count)
        {
            if (!ghostSprites.TryGetValue('W', out Image? sprite))
                throw new InvalidOperationException("Không tìm thấy sprite WhiteGhost cho Boss.");

            var spawnPositions = FindBossMinionSpawnPositions(count);
            if (spawnPositions.Count != count)
                return false;

            if (minionsSpawned)
            {
                int removed = 0;
                for (int i = ghosts.Count - 1; i >= 0 && removed < count; i--)
                {
                    if (ghosts[i].IsBossMinion && ghosts[i].IsReadyForRespawn)
                    {
                        ghosts.RemoveAt(i);
                        removed++;
                    }
                }
            }

            for (int minionIndex = 0; minionIndex < spawnPositions.Count; minionIndex++)
            {
                (int row, int column) position = spawnPositions[minionIndex];
                if (!minionsSpawned)
                    initialMinionStarts.Add(position);

                var minion = new Ghost(
                    players[0].TileSize,
                    sprite,
                    CreateMinionStrategy(minionIndex),
                    random,
                    isBossMinion: true);
                minion.SpawnAt(position.row, position.column);
                var startPos = minionIndex < initialMinionStarts.Count
                    ? initialMinionStarts[minionIndex]
                    : bossStartPosition;
                registerGhostStart?.Invoke(minion, startPos.row, startPos.col);
                minion.SetPlayerTarget(players[0]);
                minion.SetOtherGhosts(ghosts);
                ghosts.Add(minion);
            }

            return true;
        }

        private int GetActiveBossMinionCount()
        {
            int count = 0;
            foreach (Ghost ghost in ghosts)
                if (ghost.IsBossMinion && !ghost.IsDefeated)
                    count++;

            return count;
        }

        private int GetReadyBossMinionCount()
        {
            int count = 0;
            foreach (Ghost ghost in ghosts)
                if (ghost.IsBossMinion && ghost.IsReadyForRespawn)
                    count++;

            return count;
        }

        private IGhostMovementStrategy CreateMinionStrategy(int minionIndex)
        {
            return minionIndex switch
            {
                0 => new RandomGhostMovementStrategy(),
                1 => new RandomGhostMovementStrategy(),
                2 => new RandomGhostMovementStrategy(),
                _ => strategyFactory('W')
            };
        }

        private List<(int row, int column)> FindBossMinionSpawnPositions(int count)
        {
            var candidates = new List<(int row, int column)>();
            for (int distance = 1; distance <= 3; distance++)
                candidates.Add((boss.Row, boss.Col - distance));

            candidates.Add((boss.Row - 1, boss.Col));
            candidates.Add((boss.Row + 1, boss.Col));
            candidates.Add((boss.Row, boss.Col + 1));

            var positions = new List<(int row, int column)>();
            foreach ((int row, int column) candidate in candidates)
            {
                if (positions.Count == count ||
                    !IsWalkableSpawnPosition(candidate.row, candidate.column))
                    continue;

                positions.Add(candidate);
            }

            return positions;
        }

        private bool IsWalkableSpawnPosition(int row, int column)
        {
            if (row < 0 || row >= map.Rows || column < 0 || column >= map.Columns ||
                map.Grid[row, column] == '#')
                return false;

            foreach (Player currentPlayer in players)
                if (currentPlayer.Row == row && currentPlayer.Col == column)
                    return false;

            foreach (Ghost ghost in ghosts)
                if (!ghost.IsDefeated && ghost.Row == row && ghost.Col == column)
                    return false;

            return true;
        }

        private void UpdateRageItem(float dt)
        {
            if (HasRageItem())
            {
                return;
            }

            if (!rageItemSpawned)
                return;

            bool rageModeActive = false;
            foreach (Player player in players)
            {
                if (!player.IsPowerMode)
                    continue;

                rageModeActive = true;
                break;
            }

            if (rageModeActive)
            {
                rageModeWasActive = true;
                rageItemRespawnElapsed = 0f;
                return;
            }

            if (!rageModeWasActive)
                return;

            rageItemRespawnElapsed += dt;
            if (rageItemRespawnElapsed < RageItemRespawnDelay)
                return;

            if (TrySpawnRageItem())
            {
                rageItemRespawnElapsed = 0f;
                rageModeWasActive = false;
            }
        }

        private bool TrySpawnRageItem()
        {
            var emptyCandidates = new List<(int row, int column)>();
            var coinCandidates = new List<(int row, int column)>();
            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    if (!IsWalkableSpawnPosition(row, column))
                        continue;

                    char tile = map.Grid[row, column];
                    if (tile == ' ')
                        emptyCandidates.Add((row, column));
                    else if (tile == '.')
                        coinCandidates.Add((row, column));
                }
            }

            var candidates = emptyCandidates.Count > 0 ? emptyCandidates : coinCandidates;
            if (candidates.Count == 0)
                return false;

            var position = candidates[random.Next(candidates.Count)];
            bool overwroteCoin = map.Grid[position.row, position.column] == '.';
            map.Grid[position.row, position.column] = 'A';
            if (overwroteCoin)
                onCoinOverwritten?.Invoke();
            return true;
        }

        private bool HasRageItem()
        {
            foreach (char tile in map.Grid)
                if (tile == 'A')
                    return true;

            return false;
        }

        private static Ghost? FindBoss(IEnumerable<Ghost> ghosts)
        {
            foreach (Ghost ghost in ghosts)
                if (ghost.IsBoss)
                    return ghost;

            return null;
        }
    }
}
