using System;
using System.Collections.Generic;
using PacMan.Entities;

namespace PacMan.Strategies
{
    public sealed class AmbushGhostMovementStrategy : IGhostMovementStrategy
    {
        private const int LookAheadTiles = 4;
        private const int DirectChaseDistance = 3;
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

            int distToPlayer = Math.Abs(ghost.Row - player.Row) + Math.Abs(ghost.Col - player.Col);
            if (distToPlayer <= DirectChaseDistance)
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

            var (targetRow, targetCol) = GetAmbushTarget(player, grid);

            var dijkstraDirection = GhostMovementHelper.FindNextDirectionUsingDijkstra(
                ghost.Row,
                ghost.Col,
                targetRow,
                targetCol,
                player,
                grid,
                validDirections);

            if (dijkstraDirection.HasValue)
            {
                var d = dijkstraDirection.Value;
                bool revisitsRecent = _recentTiles.Contains((ghost.Row + d.dy, ghost.Col + d.dx));
                if (!revisitsRecent)
                    return d;

                var freshDirections = new List<(int dx, int dy)>();
                foreach (var dir in validDirections)
                {
                    if (!_recentTiles.Contains((ghost.Row + dir.dy, ghost.Col + dir.dx)))
                        freshDirections.Add(dir);
                }

                if (freshDirections.Count > 0)
                {
                    var escapeBfs = GhostMovementHelper.FindNextDirectionUsingBfs(
                        ghost.Row,
                        ghost.Col,
                        player.Row,
                        player.Col,
                        grid,
                        freshDirections);

                    if (escapeBfs.HasValue)
                        return escapeBfs.Value;
                }

                return d;
            }

            var fallbackBfs = GhostMovementHelper.FindNextDirectionUsingBfs(
                ghost.Row,
                ghost.Col,
                player.Row,
                player.Col,
                grid,
                validDirections);

            if (fallbackBfs.HasValue)
                return fallbackBfs.Value;

            return validDirections[random.Next(validDirections.Count)];
        }

        private void RecordTile(int row, int col)
        {
            _recentTiles.Enqueue((row, col));
            while (_recentTiles.Count > RecentHistorySize)
                _recentTiles.Dequeue();
        }

        private static (int row, int col) GetAmbushTarget(Player player, char[,] grid)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);

            if (rows == 0 || cols == 0)
                return (player.Row, player.Col);

            if (player.DirX == 0 && player.DirY == 0)
                return (Math.Clamp(player.Row, 0, rows - 1), Math.Clamp(player.Col, 0, cols - 1));

            for (int step = LookAheadTiles; step >= 0; step--)
            {
                int candidateRow = Math.Clamp(player.Row + player.DirY * step, 0, rows - 1);
                int candidateCol = Math.Clamp(player.Col + player.DirX * step, 0, cols - 1);

                if (grid[candidateRow, candidateCol] != '#')
                    return (candidateRow, candidateCol);
            }

            return (Math.Clamp(player.Row, 0, rows - 1), Math.Clamp(player.Col, 0, cols - 1));
        }
    }
}