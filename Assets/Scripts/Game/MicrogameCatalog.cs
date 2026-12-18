using System;
using MonsterRescue.Core;
using MonsterRescue.Microgames.CallForHelp;
using MonsterRescue.Microgames.DontMix;
using MonsterRescue.Microgames.MysteryPill;
using MonsterRescue.Microgames.NarcanRush;
using MonsterRescue.Microgames.RollEmOver;
using MonsterRescue.Microgames.SpotTheSigns;
using UnityEngine;

namespace MonsterRescue.Game
{
    /// <summary>
    /// Every microgame in the game, in the design doc's chart order.
    /// To add one: write the Microgame class, then add a line here.
    /// </summary>
    public static class MicrogameCatalog
    {
        public static readonly (string name, Func<GameObject, Microgame> create)[] All =
        {
            ("Spot the Signs", go => go.AddComponent<SpotTheSignsGame>()),
            ("Narcan Rush", go => go.AddComponent<NarcanRushGame>()),
            ("Call for Help", go => go.AddComponent<CallForHelpGame>()),
            ("Roll 'Em Over", go => go.AddComponent<RollEmOverGame>()),
            ("Mystery Pill", go => go.AddComponent<MysteryPillGame>()),
            ("Don't Mix", go => go.AddComponent<DontMixGame>())
        };

        /// <summary>Random microgame, never the same as the last one (design doc: no repeats back to back).</summary>
        public static int PickNext(int lastIndex)
        {
            if (All.Length <= 1)
            {
                return 0;
            }

            if (lastIndex < 0)
            {
                return UnityEngine.Random.Range(0, All.Length); // first game: any of them
            }

            int index = UnityEngine.Random.Range(0, All.Length - 1);
            if (index >= lastIndex)
            {
                index++; // skip over the last one
            }
            return index;
        }
    }
}
