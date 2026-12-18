namespace MonsterRescue.Core
{
    /// <summary>
    /// Timing and scoring numbers for the whole game, in one place so they are easy to tune after playtests.
    /// Values come from the design doc unless a comment says otherwise.
    /// </summary>
    public static class GameTiming
    {
        /// <summary>How long the command ("SPOT IT!") shows before play starts.</summary>
        public const float CommandSeconds = 1f;

        /// <summary>How long the scene stays visible after a save or fail, before the lesson card. Raised from 1.2 s after playtesting.</summary>
        public const float ResultSeconds = 2.5f;

        /// <summary>How long the "What just happened" card stays up. Skippable with Space or a click.</summary>
        public const float CardSeconds = 5f;

        public const int StartingLives = 3;

        /// <summary>Points for a save, before the speed bonus and streak multiplier.</summary>
        public const int SavePoints = 100;

        /// <summary>Bonus points per second left on the timer.</summary>
        public const int PointsPerSecondLeft = 20;

        /// <summary>Every this many microgames, the game speeds up.</summary>
        public const int GamesPerRound = 6;

        /// <summary>Speed is multiplied by this each round; timers are baseTime / speed (about 10% shorter).</summary>
        public const float SpeedUpPerRound = 1.1f;

        /// <summary>x1 below 3 in a row, x2 from 3, x3 from 6.</summary>
        public static int StreakMultiplier(int streak)
        {
            if (streak >= 6)
            {
                return 3;
            }
            return streak >= 3 ? 2 : 1;
        }
    }
}
