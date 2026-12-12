using System;
using System.Collections.Generic;
using PacMan.Entities;

namespace PacMan.Strategies
{
    public sealed class HybridChaseGhostMovementStrategy : IGhostMovementStrategy
    {
        private const int MaxDfsDepth = 25;

        public (int dx, int dy) ChooseDirection(
            Ghost ghost,
            Player player,
            char[,] grid,
            Random random)
        {
            var validDirections = GhostMovementHelper.GetValidDirections(ghost, grid);
            if (validDirections.Count == 0)
                return (0, 0);

            // 1. Ưu tiên BFS để tìm bước đi ngắn nhất
            var bfsDirection = GhostMovementHelper.FindNextDirectionUsingBfs(
                ghost.Row,
                ghost.Col,
                player.Row,
                player.Col,
                grid,
                validDirections);

            if (bfsDirection.HasValue)
                return bfsDirection.Value;

            // 2. Fallback sang DFS nếu BFS không tìm được đường
            var dfsDirection = FindNextDirectionUsingDfs(
                ghost.Row,
                ghost.Col,
                player.Row,
                player.Col,
                grid,
                validDirections,
                MaxDfsDepth);

            if (dfsDirection.HasValue)
                return dfsDirection.Value;

            // 3. Fallback cuối cùng sang Random
            return validDirections[random.Next(validDirections.Count)];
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