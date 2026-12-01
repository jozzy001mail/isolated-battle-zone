// Isolated: Battle Zone — Player progression
// XP, levels and ranks. Pure data + curve math; persistence (PlayerPrefs /
// backend) is a Stage 2 step. The Battle Pass and store read from this.

using UnityEngine;

namespace IsolatedBattleZone.Progression
{
    [CreateAssetMenu(menuName = "Isolated/Progression Config", fileName = "ProgressionConfig")]
    public class ProgressionConfig : ScriptableObject
    {
        [Header("XP curve — cumulative XP needed to reach each level (index = level - 1)")]
        public int[] XpToLevel =
        {
            0, 100, 250, 450, 700, 1000, 1400, 1900, 2500, 3200,
            4000, 5000, 6200, 7600, 9200, 11000, 13000, 15500, 18500, 22000
        };

        [Header("Ranks (one per 5 levels)")]
        public string[] RankNames = { "Recruit", "Scout", "Ranger", "Veteran", "Elite", "Legend" };

        [Header("Match XP rewards")]
        public int XpPerElimination = 50;
        public int XpPerWin = 200;
        public int XpPerTop10 = 100;
        public int XpPerMatchPlayed = 20;

        public int LevelFromXp(int xp)
        {
            int level = 1;
            for (int i = 0; i < XpToLevel.Length; i++)
            {
                if (xp >= XpToLevel[i]) level = i + 1;
                else break;
            }
            return level;
        }

        public string RankFromLevel(int level)
        {
            int index = Mathf.Clamp((level - 1) / 5, 0, RankNames.Length - 1);
            return RankNames[index];
        }
    }

    /// <summary>Runtime progression state for one player. Attach to a
    /// persistent GameObject in the bootstrap scene; load/save in Stage 2.</summary>
    public class PlayerProgression : MonoBehaviour
    {
        [SerializeField] private ProgressionConfig config;

        public int TotalXp { get; private set; }
        public int Level => config != null ? config.LevelFromXp(TotalXp) : 1;
        public string Rank => config != null ? config.RankFromLevel(Level) : "Recruit";

        public void AddXp(int amount)
        {
            TotalXp = Mathf.Max(0, TotalXp + amount);
        }

        public void AddMatchResult(int eliminations, int placement, bool won)
        {
            if (config == null) return;
            int xp = config.XpPerMatchPlayed + eliminations * config.XpPerElimination;
            if (placement <= 10) xp += config.XpPerTop10;
            if (won) xp += config.XpPerWin;
            AddXp(xp);
        }
    }
}
