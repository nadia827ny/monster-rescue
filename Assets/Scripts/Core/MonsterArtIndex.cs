using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// List of every monster sprite sheet in Assets/Art, so the game can load them at run time.
    /// Built automatically by the editor script Assets/Editor/MonsterArtTools.cs and saved as
    /// Assets/Resources/MonsterArtIndex.asset. Menu: Monster Rescue > Rebuild Art Index.
    /// </summary>
    public class MonsterArtIndex : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            /// <summary>File name without extension, e.g. "blue_party".</summary>
            public string Key;
            public Texture2D Texture;
        }

        public List<Entry> Entries = new List<Entry>();

        public Texture2D Find(string key)
        {
            foreach (var entry in Entries)
            {
                if (entry.Key == key)
                {
                    return entry.Texture;
                }
            }
            return null;
        }
    }
}
