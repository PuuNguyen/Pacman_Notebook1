using System;
using System.IO;

namespace PacMan.Strategies
{
    public static class GhostStrategyFactory
    {
        private const int MaxChaseBots = 4;

        public static Func<char, IGhostMovementStrategy> CreateForMap(
            string mapTitle)
        {
            string mapName = string.IsNullOrWhiteSpace(mapTitle)
                ? string.Empty
                : Path.GetFileNameWithoutExtension(mapTitle);

            return mapName.ToUpperInvariant() switch
            {
                "MAP1" => CreateMap1Strategy(),
                "MAP2" => CreateMap2Strategy(),
                "MAP3" => CreateMap3Strategy(),
                "MAP4" => CreateMap4Strategy(),
                _ => CreateDefaultStrategy()
            };
        }

        // ADD MOVEMENT CHO GHOST Ở TỪNG MAP

        // add cho map 1
        private static Func<char, IGhostMovementStrategy>
            CreateMap1Strategy()
        {
            int chaseCount = 0;

            return ghostType => ghostType switch
            {
                'G' => new RandomGhostMovementStrategy(),
                'R' => new RandomGhostMovementStrategy(),
                'O' => new RandomGhostMovementStrategy(),
                'Y' => new RandomGhostMovementStrategy(),
                _ => new RandomGhostMovementStrategy()
            };
        }

        // add cho map 2
        private static Func<char, IGhostMovementStrategy>
            CreateMap2Strategy()
        {
            int chaseCount = 0;

            return ghostType => ghostType switch
            {
                'G' => new RandomGhostMovementStrategy(),
                'R' => CreateChaseOrFallback(ref chaseCount, useHybrid: false),
                'O' => new AmbushGhostMovementStrategy(),
                'Y' => CreateChaseOrFallback(ref chaseCount, useHybrid: true),
                _ => new RandomGhostMovementStrategy()
            };
        }

        // add cho map 3
        private static Func<char, IGhostMovementStrategy>
            CreateMap3Strategy()
        {
            int chaseCount = 0;

            return ghostType => ghostType switch
            {
                'G' => new RandomGhostMovementStrategy(),
                'R' => CreateChaseOrFallback(ref chaseCount, useHybrid: false),
                'O' => new AmbushGhostMovementStrategy(),
                'Y' => CreateChaseOrFallback(ref chaseCount, useHybrid: true),
                _ => new RandomGhostMovementStrategy()
            };
        }

        // add cho map 4
        private static Func<char, IGhostMovementStrategy>
            CreateMap4Strategy()
        {
            int chaseCount = 0;

            return ghostType => ghostType switch
            {
                'G' => CreateChaseOrFallback(ref chaseCount, useHybrid: true),
                'R' => CreateChaseOrFallback(ref chaseCount, useHybrid: false),
                'O' => new RandomGhostMovementStrategy(),
                'Y' => new RandomGhostMovementStrategy(),
                _ => new RandomGhostMovementStrategy()
            };
        }

        private static Func<char, IGhostMovementStrategy>
            CreateDefaultStrategy()
        {
            return _ => new RandomGhostMovementStrategy();
        }

        private static IGhostMovementStrategy CreateChaseOrFallback(
            ref int chaseCount,
            bool useHybrid)
        {
            if (chaseCount >= MaxChaseBots)
                return new RandomGhostMovementStrategy();

            int slot = chaseCount++;
            return useHybrid
                ? new HybridChaseGhostMovementStrategy()
                : new ChaseDFSGhostMovementStrategy(slot);
        }
    }
}