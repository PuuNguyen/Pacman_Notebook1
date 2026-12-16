using PacMan.Core;
using PacMan.Entities;
using PacMan.GameModes;
using PacMan.Maps;
using PacMan.Strategies;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace PacMan.Scenes
{
    public class PlayScene : IScene
    {
        private readonly Map map;
        private readonly InputManager input;
        private readonly Player player;
        private readonly Player? secondPlayer;
        private readonly List<Player> players = new();
        private readonly bool twoPlayerMode;
        private readonly bool computerOpponent;
        private readonly IReadOnlyDictionary<char, Image> ghostSprites;
        private readonly Func<char, IGhostMovementStrategy> strategyFactory;
        private readonly Random random = new();
        private readonly List<Ghost> ghosts = new();
        private Level4BossMode? bossMode;
        private readonly bool timedChallenge;
        private readonly float challengeDuration;
        private float challengeElapsed;
        private float dotDecayElapsed;
        private bool timedOut;
        private readonly bool fogMode;
        private readonly FogOfWar? fog;
        private readonly int tileSize;
        // Đổi thành true nếu Player.PixelX/PixelY đã là TÂM của Pacman (không phải góc trên-trái)
        private const bool PixelIsCenter = false;

        private CollisionSystem? collision;
        public bool IsGameOver => timedOut || (collision?.IsGameOver ?? false);
        public bool IsLevelCleared => collision?.IsLevelCleared ?? false;
        public bool IsDying => collision?.IsDying ?? false;
        public bool HasTimedOut => timedOut;
        public float TimeRemaining => timedChallenge ? Math.Max(0f, challengeDuration - challengeElapsed) : 0f;
        public float RageModeTimeRemaining
        {
            get
            {
                float remaining = 0f;
                foreach (Player currentPlayer in players)
                    remaining = Math.Max(remaining, currentPlayer.IsPowerMode ? currentPlayer.PowerModeTimer : 0f);

                return remaining;
            }
        }
        public event Action? Won;
        public event Action? Lost;

        public Player Player => player;
        public Player? SecondPlayer => secondPlayer;
        public IReadOnlyList<Player> Players => players;
        public IReadOnlyList<Ghost> Ghosts => ghosts;

        public PlayScene(
            Map map,
            InputManager input,
            Image playerImage,
            IReadOnlyDictionary<char, Image> ghostSprites,
            Func<char, IGhostMovementStrategy>? strategyFactory = null,
            int tileSize = 30,
            bool timedChallenge = false,
            float challengeDuration = 120f,
            bool twoPlayerMode = false,
            bool computerOpponent = false,
            bool fogMode = false)
        {
            this.tileSize = tileSize;
            this.fogMode = fogMode;
            if (fogMode) fog = new FogOfWar(tileSize);
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            this.input = input ?? throw new ArgumentNullException(nameof(input));
            this.ghostSprites = ghostSprites ?? throw new ArgumentNullException(nameof(ghostSprites));
            this.strategyFactory = strategyFactory ?? (_ => new RandomGhostMovementStrategy());
            if (timedChallenge && challengeDuration <= 0f)
                throw new ArgumentOutOfRangeException(nameof(challengeDuration));
            this.timedChallenge = timedChallenge;
            this.challengeDuration = challengeDuration;
            this.twoPlayerMode = twoPlayerMode;
            this.computerOpponent = computerOpponent;
            if (computerOpponent && !twoPlayerMode)
                throw new ArgumentException("Chế độ máy cần bật đối thủ thứ hai.", nameof(computerOpponent));
            player = new Player(tileSize, sprite: playerImage);
            players.Add(player);
            if (twoPlayerMode)
            {
                secondPlayer = new Player(tileSize, sprite: playerImage, outlineColor: Color.Cyan);
                players.Add(secondPlayer);
            }
        }

        public void Init()
        {
            ghosts.Clear();
            bossMode = null;
            bool playerFound = false;

            Ghost? bossGhost = null;
            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    if (map.Grid[row, column] == 'P')
                    {
                        player.SpawnAt(row, column);
                        map.Grid[row, column] = '.';
                        playerFound = true;
                    }
                }
            }

            if (!playerFound)
                throw new InvalidOperationException("Map không có vị trí bắt đầu 'P'.");

            if (secondPlayer != null)
            {
                (int row, int column) secondStart = FindSecondPlayerSpawn();
                secondPlayer.SpawnAt(secondStart.row, secondStart.column);
                map.Grid[secondStart.row, secondStart.column] = '.';
            }

            for (int row = 0; row < map.Rows; row++)
            {
                for (int column = 0; column < map.Columns; column++)
                {
                    char symbol = map.Grid[row, column];
                    if (!ghostSprites.TryGetValue(symbol, out Image? sprite))
                        continue;

                    var ghost = new Ghost(
                        player.TileSize,
                        sprite,
                        strategyFactory(symbol),
                        random,
                        isBoss: symbol == 'B');
                    ghost.SpawnAt(row, column);
                    ghost.SetPlayerTarget(player);
                    ghosts.Add(ghost);
                    if (ghost.IsBoss)
                        bossGhost = ghost;
                    map.Grid[row, column] = '.';
                }
            }

            var starts = new List<(int row, int col)> { (player.Row, player.Col) };
            if (secondPlayer != null)
                starts.Add((secondPlayer.Row, secondPlayer.Col));
            CollisionSystem newCollision = new CollisionSystem(map, players, ghosts, random, starts);
            collision = newCollision;

            if (bossGhost != null)
            {
                bossMode = new Level4BossMode(
                    map,
                    players,
                    ghosts,
                    ghostSprites,
                    strategyFactory,
                    random,
                    newCollision.RegisterGhostStart);
            }

            if (fog != null)
            {
                fog.Reset();
                collision.LightMode = true;
                collision.LightCollected += fog.CollectLight;
            }
        }

        private RectangleF MapRect => new(0, 0, map.Columns * tileSize, map.Rows * tileSize);

        private PointF FogCenter => PixelIsCenter
            ? new PointF(player.PixelX, player.PixelY)
            : new PointF(player.PixelX + tileSize / 2f, player.PixelY + tileSize / 2f);

        public void Update(float dt)
        {
            if (collision == null || IsGameOver || IsLevelCleared) return;

            if (fog != null)
            {
                fog.Update(dt, FogCenter, MapRect);
                if (fog.State == FogState.Preview) return; // đứng yên trong lúc xem map
            }

            bossMode?.Update(dt);

            if (timedChallenge)
            {
                challengeElapsed = Math.Min(challengeDuration, challengeElapsed + dt);
                if (challengeElapsed >= challengeDuration)
                {
                    timedOut = true;
                    Lost?.Invoke();
                    return;
                }

                float difficulty = challengeElapsed / challengeDuration;
                foreach (Ghost ghost in ghosts)
                    ghost.Speed = 100f + 120f * difficulty;

                dotDecayElapsed += dt;
                while (dotDecayElapsed >= 0.4f)
                {
                    dotDecayElapsed -= 0.4f;
                    collision.RemoveRandomCoin();
                }
            }

            if (player.Lives > 0 && !collision.IsPlayerDying(player))
            {
                var (dx, dy) = input.GetMovementDirection(twoPlayerMode: twoPlayerMode && !computerOpponent);
                player.SetDesiredDirection(dx, dy);
                player.Update(dt, map.Grid);
            }

            if (secondPlayer is { Lives: > 0 } && !collision.IsPlayerDying(secondPlayer))
            {
                var (dx, dy) = computerOpponent
                    ? ChooseComputerDirection(secondPlayer)
                    : input.GetMovementDirection(playerTwo: true, twoPlayerMode: true);
                secondPlayer.SetDesiredDirection(dx, dy);
                secondPlayer.Update(dt, map.Grid);
            }

            bool hasActivePlayer = false;
            foreach (Player currentPlayer in players)
                if (currentPlayer.Lives > 0 && !collision.IsPlayerDying(currentPlayer))
                {
                    hasActivePlayer = true;
                    break;
                }

            if (hasActivePlayer)
            {
                foreach (Ghost ghost in ghosts)
                {
                    Player target = secondPlayer is { Lives: > 0 } && player.Lives > 0 &&
                        DistanceSquared(ghost, secondPlayer) < DistanceSquared(ghost, player)
                        ? secondPlayer
                        : secondPlayer is { Lives: > 0 } && player.Lives <= 0 ? secondPlayer : player;
                    ghost.SetPlayerTarget(target);
                    ghost.Update(dt, map.Grid);
                }
            }

            collision.Update(dt);
            if (IsGameOver) Lost?.Invoke();
            else if (IsLevelCleared) Won?.Invoke();
        }

        public void Render(Graphics g)
        {
            foreach (Player currentPlayer in players)
            {
                bool hidePlayer = collision?.IsPlayerDying(currentPlayer) == true && (Environment.TickCount / 150) % 2 == 0;
                if (!hidePlayer && currentPlayer.Lives > 0)
                    currentPlayer.Render(g);
            }

            foreach (Ghost ghost in ghosts)
                ghost.Render(g);

            if (fog != null)
            {
                fog.Draw(g, FogCenter, MapRect);
                fog.DrawPreviewHint(g, MapRect);
            }
        }

        private (int row, int column) FindSecondPlayerSpawn()
        {
            var distances = new int[map.Rows, map.Columns];
            for (int row = 0; row < map.Rows; row++)
                for (int column = 0; column < map.Columns; column++)
                    distances[row, column] = -1;

            var queue = new Queue<(int row, int column)>();
            queue.Enqueue((player.Row, player.Col));
            distances[player.Row, player.Col] = 0;
            (int row, int column) best = (-1, -1);
            int bestDistance = -1;
            (int row, int column)[] directions = { (0, 1), (1, 0), (0, -1), (-1, 0) };

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                char tile = map.Grid[current.row, current.column];
                if ((current.row != player.Row || current.column != player.Col) &&
                    tile != '#' && tile is not ('G' or 'R' or 'O' or 'Y') && distances[current.row, current.column] > bestDistance)
                {
                    best = current;
                    bestDistance = distances[current.row, current.column];
                }

                foreach (var direction in directions)
                {
                    int nextRow = current.row + direction.row;
                    int nextColumn = current.column + direction.column;
                    if (nextRow < 0 || nextRow >= map.Rows || nextColumn < 0 || nextColumn >= map.Columns ||
                        distances[nextRow, nextColumn] >= 0 || map.Grid[nextRow, nextColumn] == '#')
                        continue;
                    distances[nextRow, nextColumn] = distances[current.row, current.column] + 1;
                    queue.Enqueue((nextRow, nextColumn));
                }
            }

            if (bestDistance < 2)
                throw new InvalidOperationException("Bản đồ không có đủ không gian để đặt Pac-Man thứ hai.");
            return best;
        }

        private (int dx, int dy) ChooseComputerDirection(Player computer)
        {
            var previous = new (int row, int column)?[map.Rows, map.Columns];
            var queue = new Queue<(int row, int column)>();
            queue.Enqueue((computer.Row, computer.Col));
            previous[computer.Row, computer.Col] = (computer.Row, computer.Col);
            (int row, int column)? target = null;
            (int row, int column)[] directions = { (0, 1), (1, 0), (0, -1), (-1, 0) };

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if ((current.row != computer.Row || current.column != computer.Col) &&
                    (map.Grid[current.row, current.column] is '.' or 'S'))
                {
                    target = current;
                    break;
                }

                foreach (var direction in directions)
                {
                    int nextRow = current.row + direction.row;
                    int nextColumn = current.column + direction.column;
                    if (nextRow < 0 || nextRow >= map.Rows || nextColumn < 0 || nextColumn >= map.Columns ||
                        previous[nextRow, nextColumn].HasValue || map.Grid[nextRow, nextColumn] == '#')
                        continue;
                    previous[nextRow, nextColumn] = current;
                    queue.Enqueue((nextRow, nextColumn));
                }
            }

            if (target.HasValue)
            {
                var step = target.Value;
                while (previous[step.row, step.column] is { } parent &&
                       (parent.row != computer.Row || parent.column != computer.Col))
                    step = parent;
                return (step.column - computer.Col, step.row - computer.Row);
            }

            int startIndex = random.Next(directions.Length);
            for (int i = 0; i < directions.Length; i++)
            {
                var direction = directions[(startIndex + i) % directions.Length];
                if (computer.Row + direction.row >= 0 && computer.Row + direction.row < map.Rows &&
                    computer.Col + direction.column >= 0 && computer.Col + direction.column < map.Columns &&
                    map.Grid[computer.Row + direction.row, computer.Col + direction.column] != '#')
                    return (direction.column, direction.row);
            }
            return (0, 0);
        }

        private static float DistanceSquared(Player playerA, Player playerB)
        {
            float dx = playerA.PixelX - playerB.PixelX;
            float dy = playerA.PixelY - playerB.PixelY;
            return dx * dx + dy * dy;
        }

        private static float DistanceSquared(Ghost ghost, Player player)
        {
            float dx = ghost.PixelX - player.PixelX;
            float dy = ghost.PixelY - player.PixelY;
            return dx * dx + dy * dy;
        }
    }
}