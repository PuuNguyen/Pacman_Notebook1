using System;
using System.Collections.Generic;
using PacMan.Entities;

namespace PacMan.Strategies
{
    public sealed class RandomGhostMovementStrategy : IGhostMovementStrategy
    {
        private const int RecentHistorySize = 6;
        private readonly Queue<(int row, int col)> _recentTiles = new();

        public (int dx, int dy) ChooseDirection(
            Ghost ghost,
            Player player,
            char[,] grid,
            Random random)
        {
            RecordTile(ghost.Row, ghost.Col);

            var validDirections = GhostMovementHelper.GetValidDirections(ghost, grid);
            if (validDirections.Count == 0)
                return (0, 0);

            var freshDirections = new List<(int dx, int dy)>();
            foreach (var direction in validDirections)
            {
                if (!_recentTiles.Contains((ghost.Row + direction.dy, ghost.Col + direction.dx)))
                    freshDirections.Add(direction);
            }

            var pool = freshDirections.Count > 0 ? freshDirections : validDirections;
            return pool[random.Next(pool.Count)];
        }

        private void RecordTile(int row, int col)
        {
            _recentTiles.Enqueue((row, col));
            while (_recentTiles.Count > RecentHistorySize)
                _recentTiles.Dequeue();
        }
    }
}
