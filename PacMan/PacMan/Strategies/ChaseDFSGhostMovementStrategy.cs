using System;
using System.Collections.Generic;
using PacMan.Entities;

namespace PacMan.Strategies
{
    public sealed class ChaseDFSGhostMovementStrategy : IGhostMovementStrategy
    {
        private const int OffsetDistance = 3;
        private const int RecentHistorySize = 6;

        private readonly int _slot;
        private readonly Queue<(int row, int col)> _recentTiles = new();

        public ChaseDFSGhostMovementStrategy(int slot = 0)
        {
            _slot = slot;
        }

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

            var (targetRow, targetCol) = ResolveTarget(player, grid);
            if (ghost.Row == targetRow && ghost.Col == targetCol)
            {
                targetRow = player.Row;
                targetCol = player.Col;
            }

            var bfsDirection = GhostMovementHelper.FindNextDirectionUsingBfs(
                ghost.Row,
                ghost.Col,
                targetRow,
                targetCol,
                grid,
                validDirections);

            if (bfsDirection.HasValue)
                return bfsDirection.Value;

            if (targetRow != player.Row || targetCol != player.Col)
            {
                var directDirection = GhostMovementHelper.FindNextDirectionUsingBfs(
                    ghost.Row,
                    ghost.Col,
                    player.Row,
                    player.Col,
                    grid,
                    validDirections);

                if (directDirection.HasValue)
                    return directDirection.Value;
            }

            var freshDirections = FilterOutRecentDirections(ghost, validDirections);
            var pool = freshDirections.Count > 0 ? freshDirections : validDirections;
            return pool[random.Next(pool.Count)];
        }

        private void RecordTile(int row, int col)
        {
            _recentTiles.Enqueue((row, col));
            while (_recentTiles.Count > RecentHistorySize)
                _recentTiles.Dequeue();
        }

        private List<(int dx, int dy)> FilterOutRecentDirections(
            Ghost ghost,
            List<(int dx, int dy)> validDirections)
        {
            var fresh = new List<(int dx, int dy)>();
            foreach (var dir in validDirections)
            {
                if (!_recentTiles.Contains((ghost.Row + dir.dy, ghost.Col + dir.dx)))
                    fresh.Add(dir);
            }
            return fresh;
        }

        private (int targetRow, int targetCol) ResolveTarget(Player player, char[,] grid)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);

            if (rows == 0 || cols == 0)
                return (player.Row, player.Col);

            int clampedPlayerRow = Math.Clamp(player.Row, 0, rows - 1);
            int clampedPlayerCol = Math.Clamp(player.Col, 0, cols - 1);

            int dirX = player.DirX;
            int dirY = player.DirY;

            if (dirX == 0 && dirY == 0)
            {
                dirX = 1;
                dirY = 0;
            }

            (int offsetCol, int offsetRow) = (_slot % 3) switch
            {
                1 => (dirX, dirY),
                2 => (-dirY, dirX),
                _ => (0, 0)
            };

            for (int step = OffsetDistance; step >= 1; step--)
            {
                int candidateRow = Math.Clamp(clampedPlayerRow + offsetRow * step, 0, rows - 1);
                int candidateCol = Math.Clamp(clampedPlayerCol + offsetCol * step, 0, cols - 1);

                if (grid[candidateRow, candidateCol] != '#')
                    return (candidateRow, candidateCol);
            }

            return (clampedPlayerRow, clampedPlayerCol);
        }
    }
}