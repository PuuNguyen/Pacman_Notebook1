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
        private const float BossMinionSpawnDelay = 2f;
        private const int BossMinionCount = 3;
        private const float RageItemRollInterval = 1f;
        private const double RageItemSpawnChance = 0.05;

        private readonly Map map;
        private readonly IReadOnlyList<Player> players;
        private readonly List<Ghost> ghosts;
        private readonly IReadOnlyDictionary<char, Image> ghostSprites;
        private readonly Func<char, IGhostMovementStrategy> strategyFactory;
        private readonly Random random;
        private readonly Ghost boss;
        private float spawnElapsed;
        private float rageItemRollElapsed;
        private bool minionsSpawned;

        public Level4BossMode(
            Map map,
            IReadOnlyList<Player> players,
            List<Ghost> ghosts,
            IReadOnlyDictionary<char, Image> ghostSprites,
            Func<char, IGhostMovementStrategy> strategyFactory,
            Random random)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            this.players = players ?? throw new ArgumentNullException(nameof(players));
            if (players.Count == 0)
                throw new ArgumentException("Level4BossMode cần ít nhất một Player.", nameof(players));
            this.ghosts = ghosts ?? throw new ArgumentNullException(nameof(ghosts));
            this.ghostSprites = ghostSprites ?? throw new ArgumentNullException(nameof(ghostSprites));
            this.strategyFactory = strategyFactory ?? throw new ArgumentNullException(nameof(strategyFactory));
            this.random = random ?? throw new ArgumentNullException(nameof(random));

            boss = FindBoss(ghosts) ?? throw new ArgumentException(
                "Level4BossMode cần một Boss trong danh sách Ghost.", nameof(ghosts));

            TrySpawnRageItem();
        }

        public void Update(float dt)
        {
            UpdateRageItem(dt);

            if (minionsSpawned)
                return;

            spawnElapsed += dt;
            if (spawnElapsed < BossMinionSpawnDelay)
                return;

            if (!ghostSprites.TryGetValue('W', out Image? sprite))
                throw new InvalidOperationException("Không tìm thấy sprite WhiteGhost cho Boss.");

            var spawnPositions = FindBossMinionSpawnPositions();
            if (spawnPositions.Count != BossMinionCount)
                throw new InvalidOperationException("Không đủ vị trí để Boss sinh 3 enemy.");

            for (int minionIndex = 0; minionIndex < spawnPositions.Count; minionIndex++)
            {
                (int row, int column) position = spawnPositions[minionIndex];
                var minion = new Ghost(
                    players[0].TileSize,
                    sprite,
                    CreateMinionStrategy(minionIndex),
                    random);
                minion.SpawnAt(position.row, position.column);
                minion.SetPlayerTarget(players[0]);
                ghosts.Add(minion);
            }

            boss.CompleteSpawn();
            minionsSpawned = true;
        }

        private IGhostMovementStrategy CreateMinionStrategy(int minionIndex)
        {
            return minionIndex switch
            {
                0 => new ChaseDFSGhostMovementStrategy(slot: 0),
                1 => new RandomGhostMovementStrategy(),
                2 => new HybridChaseGhostMovementStrategy(),
                _ => strategyFactory('W')
            };
        }

        private List<(int row, int column)> FindBossMinionSpawnPositions()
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
                if (positions.Count == BossMinionCount ||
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
                if (ghost.Row == row && ghost.Col == column)
                    return false;

            return true;
        }

        private void UpdateRageItem(float dt)
        {
            if (HasRageItem())
            {
                rageItemRollElapsed = 0f;
                return;
            }

            rageItemRollElapsed += dt;
            if (rageItemRollElapsed < RageItemRollInterval)
                return;

            rageItemRollElapsed -= RageItemRollInterval;
            if (random.NextDouble() <= RageItemSpawnChance)
                TrySpawnRageItem();
        }

        private bool TrySpawnRageItem()
        {
            var candidates = new List<(int row, int column)>();
            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    if ((map.Grid[row, column] == '.' || map.Grid[row, column] == ' ') &&
                        IsWalkableSpawnPosition(row, column))
                        candidates.Add((row, column));
                }
            }

            if (candidates.Count == 0)
                return false;

            var position = candidates[random.Next(candidates.Count)];
            map.Grid[position.row, position.column] = 'A';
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
