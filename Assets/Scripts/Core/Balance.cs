using System;

namespace XHeroS.Core
{
    /// <summary>Every tunable number of the rules. Change here, then run the balance suites in tests/.</summary>
    public static class Balance
    {
        public const int TeamSize = 4, MaxLevel = 60, MaxRank = 6, MaxAscend = 6, MaxSkillUps = 4, StoneKinds = 7;
        public const int RosterCap = 150, InventoryCap = 300;

        // Elements
        public const double WeakMult = 1.3, ResistMult = 0.75;

        // Turn gauge 0..100; whoever is fullest above 100 acts
        public const double GaugeMax = 100, BossGauge = 0.5;
        // Fights that drag on get deadlier for the player, so none goes on forever
        public const int LongFight = 90; public const double LongFightStep = 0.05;

        public const double BaseCrit = 0.15, BaseCritDmg = 0.50, BaseRes = 30, BaseAcc = 0, Variance = 0.05, CounterPower = 0.75, ReactionPierce = 0.4;

        /// <summary>Share of a champion's full strength (level 60, six stars) at a level and rank.</summary>
        public static double Grow(int level, int rank) { return 0.10 + 0.78 * (level - 1) / 59.0 + 0.024 * (rank - 1); }
        public const double AscendStep = 0.04;
        public static int LevelCap(int rank) { return rank * 10; }
        public static int RankFor(int level) { return Math.Max(1, Math.Min(MaxRank, (level + 9) / 10)); }

        /// <summary>Damage kept after defence.</summary>
        public static double AfterDefense(double defense, double attackerGrow)
        {
            double k = 1100 * attackerGrow;
            return k / (k + Math.Max(0, defense));
        }
        /// <summary>Chance that a harmful effect is shaken off.</summary>
        public static double ResistChance(double acc, double res) { return Math.Max(0.05, Math.Min(0.85, 0.10 + (res - acc) * 0.005)); }

        // Growth and prices
        public static int XpToNext(int level) { return (int)Math.Round(60 + 26 * level + 1.9 * level * level); }
        public static int AccountXp(int level) { return (int)Math.Round(80 + 60 * level + 3.5 * level * level); }
        /// <summary>What one won fight is worth in gold at a level; prices are multiples of it.</summary>
        public static double Worth(int level) { return 110 + 32 * level; }
        public static int RankUpGold(int rank) { return 900 * rank * rank; }
        public static int RankUpFood(int rank) { return rank; }
        /// <summary>Training: a champion's own copies and its own element give more experience than strangers.</summary>
        public const double FeedTwin = 2.0, FeedKin = 1.5;
        /// <summary>Food for a rank-up may be two stars lower than the champion.</summary>
        public static int FoodRank(int rank) { return Math.Max(1, rank - 2); }
        static readonly int[] Ascend = { 10, 25, 50, 90, 150, 240 };
        public static int AscendCost(int ascend) { return Ascend[ascend]; }
        public static double RarityMult(Rarity r) { return new[] { 0.80, 0.87, 0.94, 1.0, 1.07 }[(int)r]; }

        // Resolve: every loss in a row on the same stage makes the team stronger there, so nobody hits a wall
        public const int MaxResolve = 8;
        public const double ResolveBonus = 0.05;

        // Camp chest, per hour, in units of one won fight; a full chest is worth about a dozen fights
        public const double CampGold = 1.0, CampXp = 0.18;

        // Enemies
        /// <summary>How much better equipped the player's team usually is at a level; enemies grow by the same amount.</summary>
        public static double EnemyGear(int level) { return 1 + 0.12 * Math.Min(1, level / 6.0) + 1.05 * Math.Min(1.4, level / 60.0); }
        public const double ArenaHp = 1.45, ArenaAtk = 2.3;
        static readonly double[] DungeonHp = { 0.80, 1.05, 1.20, 1.30, 1.35, 1.40, 1.45, 1.50, 1.50, 1.55 }, DungeonAtk = { 1.00, 1.65, 2.00, 2.25, 2.40, 2.60, 2.50, 2.80, 2.75, 2.85 };
        static readonly double[] BossHpAt = { 4.2, 6.0, 6.5, 6.8, 6.6, 7.2, 7.2, 7.4, 7.4, 7.2 }, BossAtkAt = { 1.9, 3.1, 3.4, 3.7, 3.2, 3.8, 2.8, 3.5, 3.3, 3.0 };
        static readonly double[] HarderHp = { 1, 1.12, 1.28 }, HarderAtk = { 1, 1.15, 1.38 };
        static bool Opening(StageId s) { return s.Difficulty == Difficulty.Normal && s.Dungeon == 0 && s.Stage < 2; }
        public static double StageHp(StageId s) { return s.IsCampaign ? DungeonHp[s.Dungeon] * HarderHp[(int)s.Difficulty] * (Opening(s) ? 0.75 : 1) : 1.45; }
        public static double StageAtk(StageId s) { return s.IsCampaign ? DungeonAtk[s.Dungeon] * HarderAtk[(int)s.Difficulty] * (Opening(s) ? 0.8 : 1) : 2.5; }
        public static double BossHp(StageId s) { return s.IsCampaign ? BossHpAt[s.Dungeon] * HarderHp[(int)s.Difficulty] : s.Mode == Mode.Lair ? 8 + 0.6 * s.Stage : 6.5; }
        public static double BossAtk(StageId s) { return s.IsCampaign ? BossAtkAt[s.Dungeon] * HarderAtk[(int)s.Difficulty] : s.Mode == Mode.Lair ? 3.1 + 0.30 * s.Stage : 3.2; }
    }
}
