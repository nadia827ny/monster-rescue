using System.Collections.Generic;
using MonsterRescue.Core;

namespace MonsterRescue.Game
{
    /// <summary>
    /// Everything that happens in one run (from Play until the last life is lost).
    /// The results screen (step 6) reads this.
    /// </summary>
    public class RunStats
    {
        public int Lives = GameTiming.StartingLives;
        public int Score;
        public int Streak;
        public int BestStreak;
        public float Speed = 1f;
        public int GamesPlayed;
        public int FriendsSaved;

        /// <summary>Learning objectives cleared at least once. Each one is a Rescue Badge.</summary>
        public readonly HashSet<LearningObjective> Badges = new HashSet<LearningObjective>();

        public readonly Dictionary<LearningObjective, int> FailsPerObjective = new Dictionary<LearningObjective, int>();

        /// <summary>Points from the most recent save (0 after a fail), for the result banner.</summary>
        public int LastPoints;
        public int LastMultiplier = 1;

        /// <summary>True if this save earned a badge for the first time.</summary>
        public bool LastEarnedBadge;

        public int Round => GamesPlayed / GameTiming.GamesPerRound + 1;

        public void RecordSave(LearningObjective objective, float timeLeft)
        {
            Streak++;
            if (Streak > BestStreak)
            {
                BestStreak = Streak;
            }

            LastMultiplier = GameTiming.StreakMultiplier(Streak);
            LastPoints = (GameTiming.SavePoints + UnityEngine.Mathf.RoundToInt(timeLeft * GameTiming.PointsPerSecondLeft))
                         * LastMultiplier;
            Score += LastPoints;
            FriendsSaved++;
            LastEarnedBadge = Badges.Add(objective);
        }

        public void RecordFail(LearningObjective objective)
        {
            Lives--;
            Streak = 0;
            LastPoints = 0;
            LastMultiplier = 1;
            LastEarnedBadge = false;

            FailsPerObjective.TryGetValue(objective, out int fails);
            FailsPerObjective[objective] = fails + 1;
        }

        /// <summary>Counts the game as played. Returns true if this finished a round and the game sped up.</summary>
        public bool FinishGame()
        {
            GamesPlayed++;
            if (GamesPlayed % GameTiming.GamesPerRound == 0)
            {
                Speed *= GameTiming.SpeedUpPerRound;
                return true;
            }
            return false;
        }

        /// <summary>The objective failed most often, or null if there were no fails.</summary>
        public LearningObjective? WeakestObjective()
        {
            LearningObjective? weakest = null;
            int most = 0;
            foreach (var pair in FailsPerObjective)
            {
                if (pair.Value > most)
                {
                    most = pair.Value;
                    weakest = pair.Key;
                }
            }
            return weakest;
        }
    }
}
