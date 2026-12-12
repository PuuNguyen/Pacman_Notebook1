using System;
using System.Collections.Generic;
using PacMan.Entities;

namespace PacMan.Strategies
{
    public sealed class ChaseDFSGhostMovementStrategy : IGhostMovementStrategy
    {
        private const int OffsetDistance = 3;
        private const int MaxDfsDepth = 30;

        private readonly int _slot;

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
            var validDirections = GhostMovementHelper.GetValidDirections(ghost, grid);
            if (validDirections.Count == 0)
                return (0, 0);

            var (targetRow, targetCol) = ResolveTarget(player, grid);

            var dfsDirection = FindNextDirectionUsingDfs(
                ghost.Row,
                ghost.Col,
                targetRow,
                targetCol,
                grid,
                validDirections,
                MaxDfsDepth);

            if (dfsDirection.HasValue)
                return dfsDirection.Value;

            return validDirections[random.Next(validDirections.Count)];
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

        private static (int dx, int dy)? FindNextDirectionUsingDfs(
            int startRow,
            int startCol,
            int targetRow,
            int targetCol,
            char[,] grid,
            List<(int dx, int dy)> allowedFirstDirections,
            int maxDepth)
        {
            if (startRow == targetRow && startCol == targetCol)
                return null;

            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            if (rows == 0 || cols == 0)
                return null;

            if (startRow < 0 || startRow >= rows || startCol < 0 || startCol >= cols)
                return null;

            var visited = new bool[rows, cols];
            visited[startRow, startCol] = true;

            foreach (var firstDir in allowedFirstDirections)
            {
                int nextRow = startRow + firstDir.dy;
                int nextCol = startCol + firstDir.dx;

                if (!GhostMovementHelper.CanMoveTo(nextRow, nextCol, grid) || visited[nextRow, nextCol])
                    continue;

                visited[nextRow, nextCol] = true;

                if (nextRow == targetRow && nextCol == targetCol)
                    return firstDir;

                if (DfsSearch(
                    nextRow,
                    nextCol,
                    targetRow,
                    targetCol,
                    grid,
                    visited,
                    depth: 1,
                    maxDepth: maxDepth))
                {
                    return firstDir;
                }

                visited[nextRow, nextCol] = false;
            }

            return null;
        }

        private static bool DfsSearch(
            int currRow,
            int currCol,
            int targetRow,
            int targetCol,
            char[,] grid,
            bool[,] visited,
            int depth,
            int maxDepth)
        {
            if (currRow == targetRow && currCol == targetCol)
                return true;

            if (depth >= maxDepth)
                return false;

            foreach (var dir in GhostMovementHelper.Directions)
            {
                int nextRow = currRow + dir.dy;
                int nextCol = currCol + dir.dx;

                if (!GhostMovementHelper.CanMoveTo(nextRow, nextCol, grid) || visited[nextRow, nextCol])
                    continue;

                visited[nextRow, nextCol] = true;

                if (DfsSearch(
                    nextRow,
                    nextCol,
                    targetRow,
                    targetCol,
                    grid,
                    visited,
                    depth + 1,
                    maxDepth))
                {
                    return true;
                }

                visited[nextRow, nextCol] = false;
            }

            return false;
        }
    }
}