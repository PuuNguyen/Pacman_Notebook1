using System;
using System.Collections.Generic;
using System.Text;

namespace PacMan.Strategies
{
    public class GhostStrategyFactory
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

        private static Func<char, IGhostMovementStrategy>
            CreateMap2Strategy()
        {
            return _ => new RandomGhostMovementStrategy();
        }

        private static Func<char, IGhostMovementStrategy>
            CreateMap3Strategy()
        {
            return ghostType => ghostType switch
            {
                'G' => new RandomGhostMovementStrategy(),
                'R' => new RandomGhostMovementStrategy(),
                'O' => new RandomGhostMovementStrategy(),
                'Y' => new RandomGhostMovementStrategy(),
                _ => new RandomGhostMovementStrategy()
            };
        }

        private static Func<char, IGhostMovementStrategy>
            CreateMap4Strategy()
        {
            return ghostType => ghostType switch
            {
                'G' => new RandomGhostMovementStrategy(),
                'R' => new RandomGhostMovementStrategy(),
                'O' => new RandomGhostMovementStrategy(),
                'Y' => new RandomGhostMovementStrategy(),
                _ => new RandomGhostMovementStrategy()
            };
        }

        private static Func<char, IGhostMovementStrategy>
            CreateDefaultStrategy()
        {
            return ghostType => ghostType switch
            {
                'G' => new RandomGhostMovementStrategy(),
                'R' => new RandomGhostMovementStrategy(),
                'O' => new RandomGhostMovementStrategy(),
                'Y' => new RandomGhostMovementStrategy(),
                _ => new RandomGhostMovementStrategy()
            };
        }
    }
}
