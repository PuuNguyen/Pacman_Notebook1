using System.Collections.Generic;
using PacMan.Entities;

namespace PacMan.Strategies
{
    internal static class GhostMovementHelper
    {
        public static readonly (int dx, int dy)[] Directions =
        [
            (0, -1),
            (0, 1),
            (-1, 0),
            (1, 0)
        ];

        public static List<(int dx, int dy)> GetValidDirections(Ghost ghost, char[,] grid)
        {
            var validDirections = new List<(int dx, int dy)>();

            foreach (var direction in Directions)
            {
                int nextRow = ghost.Row + direction.dy;
                int nextColumn = ghost.Col + direction.dx;

                if (CanMoveTo(nextRow, nextColumn, grid))
                    validDirections.Add(direction);
            }

            if (validDirections.Count > 1)
            {
                int oppositeDx = -ghost.DirX;
                int oppositeDy = -ghost.DirY;
                validDirections.RemoveAll(direction =>
                    direction.dx == oppositeDx && direction.dy == oppositeDy);
            }

            return validDirections;
        }

        public static (int dx, int dy)? FindNextDirectionUsingBfs(
            int startRow,
            int startCol,
            int targetRow,
            int targetCol,
            char[,] grid,
            List<(int dx, int dy)> allowedFirstDirections)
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
            var firstStep = new (int dx, int dy)?[rows, cols];
            var queue = new Queue<(int row, int col)>();

            visited[startRow, startCol] = true;

            foreach (var dir in allowedFirstDirections)
            {
                int nextRow = startRow + dir.dy;
                int nextCol = startCol + dir.dx;

                if (CanMoveTo(nextRow, nextCol, grid) && !visited[nextRow, nextCol])
                {
                    visited[nextRow, nextCol] = true;
                    firstStep[nextRow, nextCol] = dir;
                    queue.Enqueue((nextRow, nextCol));
                }
            }

            while (queue.Count > 0)
            {
                var (currRow, currCol) = queue.Dequeue();

                if (currRow == targetRow && currCol == targetCol)
                    return firstStep[currRow, currCol];

                foreach (var dir in Directions)
                {
                    int nextRow = currRow + dir.dy;
                    int nextCol = currCol + dir.dx;

                    if (CanMoveTo(nextRow, nextCol, grid) && !visited[nextRow, nextCol])
                    {
                        visited[nextRow, nextCol] = true;
                        firstStep[nextRow, nextCol] = firstStep[currRow, currCol];
                        queue.Enqueue((nextRow, nextCol));
                    }
                }
            }

            return null;
        }

        public static bool CanMoveTo(int row, int column, char[,] grid)
        {
            return row >= 0 &&
                   row < grid.GetLength(0) &&
                   column >= 0 &&
                   column < grid.GetLength(1) &&
                   grid[row, column] != '#';
        }

        public static (int dx, int dy)? FindNextDirectionUsingDijkstra(
        int startRow,
        int startCol,
        int targetRow,
        int targetCol,
        Player player,
        char[,] grid,
        List<(int dx, int dy)> allowedFirstDirections)
        {
            if (startRow == targetRow && startCol == targetCol)
                return null;

            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            var dist = new int[rows, cols];
            var firstStep = new (int dx, int dy)?[rows, cols];

            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    dist[r, c] = int.MaxValue;

            dist[startRow, startCol] = 0;
            var pq = new PriorityQueue<(int row, int col), int>();

            foreach (var dir in allowedFirstDirections)
            {
                int nextRow = startRow + dir.dy;
                int nextCol = startCol + dir.dx;

                if (GhostMovementHelper.CanMoveTo(nextRow, nextCol, grid))
                {
                    int cost = GetTileAmbushCost(nextRow, nextCol, player);
                    dist[nextRow, nextCol] = cost;
                    firstStep[nextRow, nextCol] = dir;
                    pq.Enqueue((nextRow, nextCol), cost);
                }
            }

            while (pq.Count > 0)
            {
                pq.TryDequeue(out var curr, out int currDist);
                int currRow = curr.row;
                int currCol = curr.col;

                if (currDist > dist[currRow, currCol])
                    continue;

                if (currRow == targetRow && currCol == targetCol)
                    return firstStep[currRow, currCol];

                foreach (var dir in GhostMovementHelper.Directions)
                {
                    int nextRow = currRow + dir.dy;
                    int nextCol = currCol + dir.dx;

                    if (!GhostMovementHelper.CanMoveTo(nextRow, nextCol, grid))
                        continue;

                    int newDist = currDist + GetTileAmbushCost(nextRow, nextCol, player);
                    if (newDist < dist[nextRow, nextCol])
                    {
                        dist[nextRow, nextCol] = newDist;
                        firstStep[nextRow, nextCol] = firstStep[currRow, currCol];
                        pq.Enqueue((nextRow, nextCol), newDist);
                    }
                }
            }

            return null;
        }

        private static int GetTileAmbushCost(int row, int col, Player player)
        {
            int cost = 1;

            // Tính khoảng cách Manhattan tới vị trí hiện tại của Player
            int distToPlayer = Math.Abs(row - player.Row) + Math.Abs(col - player.Col);

            // Phạt nặng các ô sát vị trí hiện tại của Player để ép bot đi đường vòng đánh úp phía trước
            if (distToPlayer <= 2)
                cost += 8;
            else if (distToPlayer <= 4)
                cost += 4;

            return cost;
        }
    }
}