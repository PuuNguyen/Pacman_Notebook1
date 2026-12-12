using System;
using PacMan.Entities;

namespace PacMan.Strategies
{
    public sealed class AmbushGhostMovementStrategy : IGhostMovementStrategy
    {
        private const int LookAheadTiles = 4;

        public (int dx, int dy) ChooseDirection(
            Ghost ghost,
            Player player,
            char[,] grid,
            Random random)
        {
            var validDirections = GhostMovementHelper.GetValidDirections(ghost, grid);
            if (validDirections.Count == 0)
                return (0, 0);

            var (targetRow, targetCol) = GetAmbushTarget(player, grid);

            var DijkstraDirection = GhostMovementHelper.FindNextDirectionUsingDijkstra(
                ghost.Row,
                ghost.Col,
                targetRow,
                targetCol,
                player,
                grid,
                validDirections);

            if (DijkstraDirection.HasValue)
                return DijkstraDirection.Value;

            return validDirections[random.Next(validDirections.Count)];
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