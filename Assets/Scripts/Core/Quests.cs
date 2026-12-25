using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    public sealed class Reward
    {
        public int Gold, Shards, Xp, Medals, Books, Silk; public int[] Stones = new int[Balance.StoneKinds]; public Rarity? Gear;
        internal void Add(Reward w) { Gold += w.Gold; Shards += w.Shards; Xp += w.Xp; Medals += w.Medals; Books += w.Books; Silk += w.Silk; for (int i = 0; i < Stones.Length; i++) Stones[i] += w.Stones[i]; }
        public string Text
        {
            get
            {
                var l = new List<string>();
                if (Xp > 0) l.Add(T($"{Names.Big(Xp)} XP|{Names.Big(Xp)} deneyim"));
                if (Gold > 0) l.Add(T($"{Names.Big(Gold)} gold|{Names.Big(Gold)} altın"));
                if (Shards > 0) l.Add(T($"{Shards} essence|{Shards} öz"));
                for (int i = 0; i < Stones.Length; i++) if (Stones[i] > 0) l.Add($"{Stones[i]} {Names.Of((StoneId)i)}");
                if (Books > 0) l.Add(T($"{Books} skill book{(Books > 1 ? "s" : "")}|{Books} yetenek kitabı"));
                if (Medals > 0) l.Add(T($"{Medals} medals|{Medals} madalya"));
                if (Silk > 0) l.Add(T($"{Silk} moon silk|{Silk} ay ipeği"));
                if (Gear.HasValue) l.Add(T($"{Names.Of(Gear.Value)} gear|{Names.Of(Gear.Value)} ekipman"));
                return string.Join(", ", l);
            }
        }
    }

    public sealed class QuestDef
    {
        public string Id, Key; string name, story, goal;
        public string Name { get { return T(name); } set { name = value; } } public string Story { get { return T(story); } set { story = value; } } public string Goal { get { return T(goal); } set { goal = value; } }
        public long Target;
        /// <summary>Counts from the moment the quest starts instead of from the beginning of the game.</summary>
        public bool FromStart;
        public Reward Reward;
    }

    public enum QuestState { Active, Ready, Claimed, Locked }

    /// <summary>What a quest row on screen needs.</summary>
    public sealed class QuestView
    {
        public string Id, Name, Story, Goal; public long Progress, Target; public QuestState State; public Reward Reward;
        /// <summary>Only for bounties: slot for ClaimBounty and RerollBounty.</summary>
        public int Slot = -1;
    }

    /// <summary>
    /// Quests only look at named counters. Report and ReportMax are the single entry point: everything the player does
    /// becomes a counter there, and the main chain, bounties and achievements are all views of those counters.
    /// </summary>
    public static class Quests
    {
        public const int BountySlots = 3;
        public static void Report(GameState g, string key, long amount = 1)
        {
            if (amount <= 0) return;
            long v = g.Counter(key);
            g.Counters[key] = v > 9000000000000000L - amount ? 9000000000000000L : v + amount;
        }
        public static void ReportMax(GameState g, string key, long value) { if (value > g.Counter(key)) g.Counters[key] = value; }
        public static string ClearKey(StageId s) { return $"clear.{(int)s.Difficulty}.{s.Dungeon + 1}.{s.Stage + 1}"; }

        /// <summary>A champion joined; the collection counts everyone once.</summary>
        public static void Met(GameState g, FighterDef d)
        {
            if (g.Counter("met." + d.Id) == 0) Report(g, "collect");
            Report(g, "met." + d.Id); ReportMax(g, "best", (int)d.Rarity + 1);
        }

        static Reward R(int gold, int shards = 0, int green = 0, int ancient = 0, int sacred = 0, int books = 0, int medals = 0, Rarity? gear = null, int xp = 0, int sun = 0, int moon = 0, int twin = 0, int star = 0, int silk = 0)
        { return new Reward { Gold = gold, Shards = shards, Xp = xp, Stones = new[] { green, ancient, sacred, sun, moon, twin, star }, Books = books, Medals = medals, Gear = gear, Silk = silk }; }
        static QuestDef Q(string id, string name, string goal, string story, string key, long target, bool fromStart, Reward r)
        { return new QuestDef { Id = id, Name = name, Goal = goal, Story = story, Key = key, Target = target, FromStart = fromStart, Reward = r }; }
        static string C(int d, int s, Difficulty diff = Difficulty.Normal) { return ClearKey(new StageId(d - 1, s - 1, diff)); }

        static readonly QuestDef[] MainList =
        {
            Q("m1", "Hot Threshold|Sıcak Eşik", "Clear stage 1-1|1-1 aşamasını tamamla", "The forge is burning. You will be the one to open the door.|Demirhane yanıyor. Kapıyı sen açacaksın.", C(1, 1), 1, false, R(400, green: 1)),
            Q("m2", "Stranger at the Door|Kapıdaki Yabancı", "Summon 1 champion at the portal|Geçitten 1 şampiyon çağır", "The stone grew warm, the light opened: someone heard you.|Taş ısındı, ışık açıldı: biri seni duydu.", "summon", 1, false, R(500, green: 1)),
            Q("m3", "Take Cover|Siper Al", "Clear stage 1-2|1-2 aşamasını tamamla", "The old master: 'You know how to strike. Now learn to strike together.'|Yaşlı usta: 'Vurmayı biliyorsun. Şimdi birlikte vurmayı öğren.'", C(1, 2), 1, false, R(600, 5)),
            Q("m4", "Table for Four|Sofraya Dört Kişi", "Collect 4 different champions|4 farklı şampiyon topla", "Four spoons, one pot. That is what a team is.|Dört kaşık, bir tencere. Takım dediğin budur.", "collect", 4, false, R(600, green: 2)),
            Q("m5", "Voice of the Anvil|Örsün Sesi", "Defeat Narvok, boss of the Ashen Forge|Kül Ocağı bossu Narvok'u yen", "When the anvil falls silent, the village can sleep.|Örs sustuğunda köy uyuyabilecek.", C(1, 5), 1, false, R(1000, 10, ancient: 1, gear: Rarity.Fine, silk: 20)),
            Q("m6", "Whetstone|Bileyi Taşı", "Put on 2 pieces of gear|2 ekipman kuşan", "Narvok's anvil works for you now.|Narvok'un örsü şimdi senin için dövüyor.", "equip", 2, true, R(800, 6)),
            Q("m7", "Reaction|Tepkime", "Trigger 5 elemental reactions|5 element tepkimesi başlat", "The books call it an accident. You will call it tactics.|Kitaplar buna kaza der. Sen buna taktik diyeceksin.", "react", 5, true, R(900, green: 1, twin: 1)),
            Q("m8", "Rimefrost Pass|Kırağı Geçidi", "Clear stage 2-3|2-3 aşamasını tamamla", "There is a familiar face in the frozen caravan.|Buzdaki kervanda tanıdık bir yüz var.", C(2, 3), 1, false, R(1200, 8, green: 1)),
            Q("m9", "On the Sand|Kumun Üstünde", "Win 1 arena battle|Arenada 1 savaş kazan", "The crowd asked for your name. Let your team answer.|Tribün adını sordu. Cevabı takımın versin.", "arena", 1, false, R(900, medals: 10, silk: 15)),
            Q("m10", "Sleep of a Thousand Years|Bin Yılın Uykusu", "Defeat Isveth, Mother of Frost|Ayaz Ana Isveth'i yen", "If the queen wakes, spring will not come.|Kraliçe uyanırsa bahar gelmez.", C(2, 5), 1, false, R(1600, 12, ancient: 1, gear: Rarity.Rare, silk: 25)),
            Q("m11", "One More Star|Bir Yıldız Daha", "Raise a champion's rank|Bir şampiyonun rütbesini yükselt", "Mastery is a ladder, and its rungs are people too.|Ustalık merdivendir; basamağı da yine insandır.", "rankup", 1, false, R(1500, 8, green: 2)),
            Q("m12", "Lord of the Steppe|Bozkırın Efendisi", "Defeat Thunderlord Skarron|Yıldırım Efendisi Skarron'u yen", "The steppe obeys only one lord: the one left standing.|Bozkır yalnızca bir efendiye itaat eder: ayakta kalana.", C(3, 5), 1, false, R(2200, 12, sun: 1, gear: Rarity.Rare)),
            Q("m13", "Same Door, Every Day|Aynı Kapı, Her Gün", "Win 3 battles in boss lairs|Boss inlerinde 3 savaş kazan", "The giant rises every morning. The armour drops every evening.|Dev her sabah kalkıyor. Zırhlar da her akşam düşüyor.", "lair", 3, false, R(2000, 10, green: 2)),
            Q("m14", "Shadow of the Dragon|Ejderin Gölgesi", "Defeat Zephyrax, the Gale Dragon|Bora Ejderi Zephyrax'ı yen", "The oldest dragon of the sky has forgotten to look down.|Göğün en eski ejderi, yere bakmayı unuttu.", C(4, 5), 1, false, R(2800, 14, moon: 1, gear: Rarity.Rare, silk: 25)),
            Q("m15", "Notice Board|İlan Tahtası", "Claim 3 bounties|3 ilan ödülü al", "Heroism does not fill a stomach; bounties do.|Kahramanlık karın doyurmaz; ilanlar doyurur.", "bounty", 3, false, R(2400, 14, books: 1)),
            Q("m16", "The Walking Mountain|Yürüyen Dağ", "Defeat Craghide|Craghide'ı yen", "The quarry stays shut until the mountain sits down.|Dağ yerine oturmadan ocak açılmaz.", C(5, 5), 1, false, R(3400, 16, ancient: 1, gear: Rarity.Rare)),
            Q("m17", "Endless Tower|Sonsuz Kule", "Clear tower floor 5|Kulenin 5. katını geç", "No one has seen the top. Start with the fifth floor.|Kimse tepesini görmedi. Sen beşinci kattan başla.", "tower", 5, false, R(3200, 20, ancient: 1)),
            Q("m18", "Bells in the Water|Sudaki Çanlar", "Defeat Ondra, the Tide Kraken|Derya Krakeni Ondra'yı yen", "When the bells fall silent, the sea will return.|Çanlar sustuğunda deniz geri dönecek.", C(6, 5), 1, false, R(4200, 18, ancient: 2, gear: Rarity.Epic, silk: 25)),
            Q("m19", "The Essence Within|İçindeki Öz", "Ascend a champion twice|Bir şampiyonu 2. uyanışa çıkar", "Essence does not listen to you; it talks with you.|Öz seni dinlemez; seninle konuşur.", "ascend.max", 2, false, R(3800, 24, books: 1)),
            Q("m20", "The Endless Watch|Bitmeyen Nöbet", "Defeat Solmar, the Unfading Guard|Sönmez Muhafız Solmar'ı yen", "Someone must take over the thousand-year watch, or end it.|Bin yıllık nöbeti biri devralmalı ya da bitirmeli.", C(7, 5), 1, false, R(5000, 22, sacred: 1, gear: Rarity.Epic)),
            Q("m21", "Name of the Nightmare|Kâbusun Adı", "Defeat Nocthul, the Nightmare|Karabasan Nocthul'u yen", "Say its name and you will wake. Say it.|Adını söylersen uyanırsın. Söyle.", C(8, 5), 1, false, R(5800, 24, ancient: 2, gear: Rarity.Epic, silk: 25)),
            Q("m22", "A Crowded Table|Kalabalık Sofra", "Collect 12 different champions|12 farklı şampiyon topla", "The pot has grown, and so have the spoons.|Tencere büyüdü, kaşıklar da.", "collect", 12, false, R(5500, 30, star: 1)),
            Q("m23", "Three Heads, One Team|Üç Baş, Bir Takım", "Defeat Trivorax, the Chimera|Kimera Trivorax'ı yen", "Each head has its own excuse. Do not listen.|Üç başın da ayrı bir özrü var. Dinleme.", C(9, 5), 1, false, R(7000, 28, sacred: 1, gear: Rarity.Epic)),
            Q("m24", "King of the Void|Boşluğun Kralı", "Defeat Malvoth, King of the Void|Boşluk Kralı Malvoth'u yen", "Who will sit on the throne? No one.|Tahta kim oturacak? Hiç kimse.", C(10, 5), 1, false, R(12000, 50, sacred: 2, gear: Rarity.Legendary, silk: 40)),
            Q("m25", "The Hero's Road|Kahramanın Yolu", "Clear 3-5 on Heroic difficulty|Kahraman zorluğunda 3-5'i tamamla", "The void closed, but its echo came back angrier.|Boşluk kapandı ama yankısı geri döndü, daha öfkeli.", C(3, 5, Difficulty.Heroic), 1, false, R(15000, 60, ancient: 5, gear: Rarity.Epic)),
            Q("m26", "Mythic|Efsane", "Clear 10-5 on Mythic difficulty|Efsane zorluğunda 10-5'i tamamla", "From here on, others will tell your story.|Bundan sonra hikâyeni başkaları anlatır.", C(10, 5, Difficulty.Mythic), 1, false, R(60000, 200, sacred: 5, gear: Rarity.Legendary)),
        };

        static QuestDef A(string id, string name, string goal, string key, long target, Reward r) { return Q(id, name, goal, "", key, target, false, r); }
        static readonly QuestDef[] AchievementList =
        {
            A("a_win1", "First Victory|İlk Zafer", "Win 1 battle|1 savaş kazan", "win", 1, R(300)), A("a_win50", "Veteran|Gedikli", "Win 50 battles|50 savaş kazan", "win", 50, R(3000, ancient: 1)), A("a_win250", "Tireless|Yorulmaz", "Win 250 battles|250 savaş kazan", "win", 250, R(12000, ancient: 3)), A("a_win1000", "Endless Campaign|Bitmeyen Sefer", "Win 1000 battles|1000 savaş kazan", "win", 1000, R(40000, sacred: 2)),
            A("a_kill100", "Hunter|Avcı", "Defeat 100 enemies|100 düşman yen", "kill", 100, R(2000, 10)), A("a_kill1000", "Reaper|Kırım", "Defeat 1000 enemies|1000 düşman yen", "kill", 1000, R(12000, 60)), A("a_boss10", "Crown Collector|Taç Toplayıcı", "Defeat 10 bosses|10 boss yen", "kill.boss", 10, R(3000, ancient: 1)), A("a_boss100", "Throne Breaker|Taht Yıkan", "Defeat 100 bosses|100 boss yen", "kill.boss", 100, R(20000, sacred: 1)),
            A("a_react50", "Alchemist|Simyacı", "Trigger 50 reactions|50 tepkime başlat", "react", 50, R(2000, 15)), A("a_react500", "Professor of Chemistry|Kimya Profesörü", "Trigger 500 reactions|500 tepkime başlat", "react", 500, R(12000, 70)), A("a_reactkinds", "Atlas of Reactions|Tepkime Atlası", "Discover 12 different reactions|12 farklı tepkimeyi keşfet", "reactions", 12, R(6000, books: 2)),
            A("a_sum10", "Open Door|Açık Kapı", "Summon 10 champions|10 şampiyon çağır", "summon", 10, R(1500, green: 3)), A("a_sum100", "Crowded Court|Kalabalık Avlu", "Summon 100 champions|100 şampiyon çağır", "summon", 100, R(12000, ancient: 3)), A("a_epic", "The Epic Begins|Destan Başlıyor", "Summon an epic champion|Destansı bir şampiyon çağır", "summon.3", 1, R(4000, books: 1)), A("a_leg", "A Legend Found You|Efsane Buldu Seni", "Summon a legendary champion|Efsanevi bir şampiyon çağır", "summon.4", 1, R(10000, books: 2)),
            A("a_col8", "Eight Friends|Sekiz Dost", "Collect 8 different champions|8 farklı şampiyon topla", "collect", 8, R(3000, ancient: 1)), A("a_col16", "Sixteen Friends|On Altı Dost", "Collect 16 different champions|16 farklı şampiyon topla", "collect", 16, R(12000, ancient: 2, star: 1)), A("a_col24", "A Long Table|Uzun Sofra", "Collect 24 different champions|24 farklı şampiyon topla", "collect", 24, R(30000, star: 2)), A("a_colall", "The Whole Table|Bütün Sofra", "Collect every champion|Bütün şampiyonları topla", "collect", Fighters.Champions.Count, R(60000, sacred: 3)),
            A("a_rank4", "Four Stars|Dört Yıldız", "Raise a champion to 4 stars|Bir şampiyonu 4 yıldıza çıkar", "rank", 4, R(5000, ancient: 1)), A("a_rank5", "Five Stars|Beş Yıldız", "Raise a champion to 5 stars|Bir şampiyonu 5 yıldıza çıkar", "rank", 5, R(15000, ancient: 3)), A("a_rank6", "Six Stars|Altı Yıldız", "Raise a champion to 6 stars|Bir şampiyonu 6 yıldıza çıkar", "rank", 6, R(40000, sacred: 2)),
            A("a_asc6", "Fully Awakened|Tam Uyanış", "Ascend a champion 6 times|Bir şampiyonu 6. uyanışa çıkar", "ascend.max", 6, R(25000, sacred: 1)), A("a_ups", "Master's Hand|Usta Eli", "Upgrade skills 10 times|10 yetenek yükselt", "skillup", 10, R(8000, books: 2)),
            A("a_skin1", "New Clothes|Yeni Kıyafet", "Open 1 skin|1 kostüm aç", "skin", 1, R(2000, 10)), A("a_skin10", "Full Wardrobe|Dolu Dolap", "Open 10 skins|10 kostüm aç", "skin", 10, R(15000, 40, ancient: 1)),
            A("a_flaw", "Flawless Battle|Kusursuz Savaş", "Win 5 battles without taking damage|Hiç hasar almadan 5 savaş kazan", "flawless", 5, R(4000, 20)), A("a_whole", "No One Left Behind|Kimse Kalmadı Geride", "Win 100 battles with no one fallen|Kimse düşmeden 100 savaş kazan", "whole", 100, R(9000, ancient: 2)),
            A("a_full1", "Dressed for War|Savaşa Hazır", "Fill all six gear slots of a champion|Bir şampiyonun altı yuvasını da doldur", "worn.full", 1, R(3000, 15)), A("a_full4", "Four in Armour|Dört Zırhlı", "Fill all six gear slots of 4 champions|4 şampiyonun altı yuvasını da doldur", "worn.full", 4, R(15000, twin: 2)), A("a_legend", "Golden Stamp|Altın Damga", "Find a piece of legendary gear|Efsanevi bir ekipman bul", "find.4", 1, R(8000, 40)), A("a_sell50", "Scrap Dealer|Hurdacı", "Sell 50 pieces of gear|50 ekipman sat", "sell", 50, R(4000, 15)),
            A("a_stars75", "Star Map|Yıldız Haritası", "Collect 75 stars|75 yıldız topla", "stars", 75, R(8000, ancient: 2)), A("a_stars150", "The Perfect Path|Kusursuz Yol", "Collect 150 stars|150 yıldız topla", "stars", 150, R(20000, sacred: 1)), A("a_tower25", "Above the Clouds|Bulutların Üstü", "Clear tower floor 25|Kulenin 25. katını geç", "tower", 25, R(15000, ancient: 3)), A("a_tower50", "Gate of the Sky|Göğün Kapısı", "Clear tower floor 50|Kulenin 50. katını geç", "tower", 50, R(40000, sacred: 2)),
            A("a_arena10", "Crowd Favourite|Tribünün Gözdesi", "Win 10 arena battles|Arenada 10 savaş kazan", "arena", 10, R(3000, medals: 20)), A("a_arena100", "Master of the Sand|Kumun Efendisi", "Win 100 arena battles|Arenada 100 savaş kazan", "arena", 100, R(20000, sacred: 1, medals: 60)), A("a_lair50", "Lair Keeper|İn Bekçisi", "Win 50 lair battles|İnlerde 50 savaş kazan", "lair", 50, R(12000, ancient: 2)), A("a_camp20", "Rest Is Work Too|Dinlenmek de İştir", "Empty the camp chest 20 times|Kamp sandığını 20 kez boşalt", "camp", 20, R(6000, 25)), A("a_bounty25", "Bounty Hunter|Kelle Avcısı", "Claim 25 bounties|25 ilan ödülü al", "bounty", 25, R(10000, books: 2)),
        };
        // Experience follows the curve: a fixed share of the level a player usually has at that point.
        static Quests()
        {
            for (int i = 0; i < MainList.Length; i++)
            {
                int level = i < 24 ? 1 + (int)Math.Round(i * 1.25) : i == 24 ? 36 : 58;
                MainList[i].Reward.Xp = (int)Math.Round(Balance.AccountXp(level) * 0.35);
            }
        }
        public static IReadOnlyList<QuestDef> Main { get { return MainList; } }
        public static IReadOnlyList<QuestDef> Achievements { get { return AchievementList; } }

        // ------------------------------------------------------------------ bounties

        sealed class BountyKind { public string Key; string name, goal; public string Name { get { return T(name); } set { name = value; } } public string Goal { get { return T(goal); } set { goal = value; } } public int Count; public double Worth = 1; public int Param, Needs; }
        // Param: 0 none, 1 enemy id, 2 element of a dungeon; Needs: 1 arena, 2 lairs
        static readonly BountyKind[] Kinds =
        {
            new BountyKind { Name = "An Ordinary Day|Sıradan Bir Gün", Goal = "Win {n} battles|{n} savaş kazan", Key = "win", Count = 5 },
            new BountyKind { Name = "Clean-up Work|Temizlik İşi", Goal = "Defeat {n} enemies|{n} düşman yen", Key = "kill", Count = 20 },
            new BountyKind { Name = "{p} Hunt|{p} Avı", Goal = "Defeat {n} {p} enemies|{n} {p} yen", Key = "kill.{p}", Count = 8, Param = 1, Worth = 1.2 },
            new BountyKind { Name = "Against {p}|{p} Elementine Karşı", Goal = "Defeat {n} {p} enemies|{p} elementli {n} düşman yen", Key = "kill.el.{p}", Count = 14, Param = 2, Worth = 1.1 },
            new BountyKind { Name = "Alchemy Lesson|Simya Dersi", Goal = "Trigger {n} reactions|{n} tepkime başlat", Key = "react", Count = 8 },
            new BountyKind { Name = "Crown Hunt|Taç Avı", Goal = "Defeat {n} bosses|{n} boss yen", Key = "kill.boss", Count = 2, Worth = 1.2 },
            new BountyKind { Name = "Sand and Sweat|Kum ve Ter", Goal = "Win {n} arena battles|Arenada {n} savaş kazan", Key = "arena", Count = 3, Worth = 1.2, Needs = 1 },
            new BountyKind { Name = "Lair Watch|İn Nöbeti", Goal = "Win {n} battles in boss lairs|Boss inlerinde {n} savaş kazan", Key = "lair", Count = 3, Worth = 1.2, Needs = 2 },
            new BountyKind { Name = "Keen Eye|Keskin Göz", Goal = "Land {n} critical hits|{n} kritik vuruş yap", Key = "crit", Count = 25 },
            new BountyKind { Name = "A Knock at the Door|Kapı Çalıyor", Goal = "Summon {n} champion|{n} şampiyon çağır", Key = "summon", Count = 1 },
            new BountyKind { Name = "Smith's Apprentice|Demirci Çırağı", Goal = "Find {n} pieces of gear|{n} ekipman bul", Key = "find", Count = 4, Worth = 0.9 },
            new BountyKind { Name = "Let No One Fall|Kimse Düşmesin", Goal = "Win {n} battles with no one fallen|Kimse düşmeden {n} savaş kazan", Key = "whole", Count = 4 },
        };

        static string Fill(string text, Bounty b, bool key)
        {
            string p = "";
            switch (Kinds[b.Template].Param)
            {
                case 1: p = key ? Fighters.Wild[b.Param] : Fighters.WildName(Fighters.Wild[b.Param]); break;
                case 2: p = key ? Elements.Id((Element)b.Param) : Names.Of((Element)b.Param); break;
            }
            return text.Replace("{p}", p).Replace("{n}", b.Target.ToString());
        }

        public static bool ValidBounty(Bounty b)
        {
            if (b.Template < 0 || b.Template >= Kinds.Length || b.Target < 1 || b.Target > 1000) return false;
            int kind = Kinds[b.Template].Param;
            return kind == 0 || (b.Param >= 0 && b.Param < 8);
        }

        public static long CounterOf(GameState g, Bounty b) { return g.Counter(Fill(Kinds[b.Template].Key, b, true)); }

        static Bounty NewBounty(GameState g)
        {
            var rng = g.Rng;
            int reached = 0;
            for (int i = 0; i < Dungeons.Count; i++) if (Unlocks.StageOpen(g, new StageId(i, 0))) reached = i;
            while (true)
            {
                int t = rng.Next(Kinds.Length);
                bool used = false; foreach (var b in g.Bounties) if (b.Template == t) used = true;
                if (used) continue;
                if ((Kinds[t].Needs == 1 && !Unlocks.HasArena(g)) || (Kinds[t].Needs == 2 && !Unlocks.HasLair(g, 0))) continue;
                var k = Kinds[t]; int p = 0;
                var d = Dungeons.Get(rng.Next(reached + 1));
                // Only ask for what the player can already meet.
                if (k.Param == 1) p = Array.IndexOf(Fighters.Wild, d.Pool[rng.Next(2)]);
                else if (k.Param == 2) p = (int)d.Element;
                var x = new Bounty { Template = t, Param = p, Level = g.Level, Target = k.Count };
                x.Start = g.Counter(Fill(k.Key, x, true));
                return x;
            }
        }
        public static void FillBounties(GameState g) { while (g.Bounties.Count < BountySlots) g.Bounties.Add(NewBounty(g)); }
        public static void ReplaceBounty(GameState g, int slot) { g.Bounties[slot] = NewBounty(g); }
        public static int RerollCost(GameState g) { return (int)Math.Round(Balance.Worth(g.Level) * 0.4); }

        public static QuestView View(GameState g, int slot)
        {
            var b = g.Bounties[slot]; var k = Kinds[b.Template];
            long p = Math.Max(0, Math.Min(b.Target, g.Counter(Fill(k.Key, b, true)) - b.Start));
            return new QuestView
            {
                Id = "bounty" + slot, Slot = slot, Name = Fill(k.Name, b, false), Story = "", Goal = Fill(k.Goal, b, false), Progress = p, Target = b.Target,
                State = p >= b.Target ? QuestState.Ready : QuestState.Active,
                Reward = BountyReward(b, k)
            };
        }

        static Reward BountyReward(Bounty b, BountyKind k)
        {
            var r = R((int)Math.Round(Balance.Worth(b.Level) * 2.2 * k.Worth), (int)Math.Round((4 + b.Level / 8) * k.Worth), xp: (int)Math.Round(Balance.AccountXp(b.Level) * 0.16 * k.Worth));
            if (b.Template % 3 == 0) r.Stones[0] = 1; else if (b.Template % 3 == 1 && b.Level >= 8) r.Stones[1] = 1;
            return r;
        }

        /// <summary>The current main quest, or null when the chain is finished.</summary>
        public static QuestView MainView(GameState g) { return g.MainQuest < MainList.Length ? MainView(g, g.MainQuest) : null; }
        public static QuestView MainView(GameState g, int i)
        {
            var q = MainList[i];
            var v = new QuestView { Id = q.Id, Name = q.Name, Story = q.Story, Goal = q.Goal, Target = q.Target, Reward = q.Reward };
            if (i != g.MainQuest) { v.State = i < g.MainQuest ? QuestState.Claimed : QuestState.Locked; v.Progress = i < g.MainQuest ? q.Target : 0; return v; }
            v.Progress = Math.Max(0, Math.Min(q.Target, g.Counter(q.Key) - (q.FromStart ? g.MainStart : 0)));
            v.State = v.Progress >= q.Target ? QuestState.Ready : QuestState.Active;
            return v;
        }
        public static void NextMain(GameState g)
        {
            g.MainQuest++;
            g.MainStart = g.MainQuest < MainList.Length && MainList[g.MainQuest].FromStart ? g.Counter(MainList[g.MainQuest].Key) : 0;
        }
        public static QuestView AchievementView(GameState g, QuestDef q)
        {
            long p = Math.Min(q.Target, g.Counter(q.Key));
            return new QuestView { Id = q.Id, Name = q.Name, Story = "", Goal = q.Goal, Target = q.Target, Reward = q.Reward, Progress = p, State = g.Claimed.Contains(q.Id) ? QuestState.Claimed : p >= q.Target ? QuestState.Ready : QuestState.Active };
        }
    }

    public enum Ware { Green, Ancient, Sacred, Sun, Moon, Twin, Star, Book, Essence }
    public static class Shops
    {
        public const int Slots = 6, RestockEvery = 4, Wares = 9;
        static readonly int[] MedalPrice = { 0, 25, 120, 40, 40, 15, 160, 30, 0 };
        /// <summary>The stone on the shelf, or null for other goods.</summary>
        public static StoneId? StoneOf(Ware w) { return w <= Ware.Star ? (StoneId?)(int)w : null; }
        public static string NameOf(Ware w) { return w <= Ware.Star ? Names.Of((StoneId)(int)w) : w == Ware.Book ? T("Skill Book|Yetenek Kitabı") : T("20 Essence|20 Öz"); }
        /// <summary>Price in medals, or zero when it costs gold.</summary>
        public static int Medals(Ware w) { return MedalPrice[(int)w]; }
        public static int Gold(GameState g, Ware w) { return w == Ware.Green ? (int)Math.Round(Balance.Worth(g.Level) * 4) : w == Ware.Essence ? (int)Math.Round(Balance.Worth(g.Level) * 5) : 0; }
        public static int RefreshCost(GameState g) { return (int)Math.Round(Balance.Worth(g.Level) * 0.8); }
        public static void Restock(GameState g)
        {
            g.Shop.Clear(); g.ShopBattles = 0;
            for (int i = 0; i < Slots; i++) g.Shop.Add(Item.Roll(g.Rng, Loot.RollStars(g.Rng, g.Level), Loot.RollRarity(g.Rng, g.Level, 0.2, false), (SetId)g.Rng.Next(Sets.List.Count), (GearSlot)i));
        }
    }

    public static class Loot
    {
        /// <summary>Weights per rarity; better with level, luck and bosses.</summary>
        public static double[] Weights(int level, double luck, bool boss)
        {
            double t = Math.Min(1.2, level / 50.0), m = (1 + luck) * (boss ? 1.8 : 1);
            return new[] { boss ? 0 : 60 - 45 * Math.Min(1, t), 32, (6 + 24 * t) * m, (level < 6 ? 0 : 1 + 10 * t) * m, (level < 15 ? 0 : 0.3 + 2.7 * t) * m };
        }
        public static Rarity RollRarity(Rng rng, int level, double luck, bool boss) { return (Rarity)rng.Weighted(Weights(level, luck, boss)); }
        public static int RollStars(Rng rng, int level) { return Math.Max(1, Math.Min(6, (int)(1 + level / 11.0 + rng.NextDouble() * 0.9))); }
        /// <summary>Two sets drop per chapter of the campaign.</summary>
        public static SetId CampaignSet(Rng rng, int dungeon) { return (SetId)((dungeon * 2 + rng.Next(2)) % Sets.List.Count); }
    }
}
