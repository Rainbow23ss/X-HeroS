using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    public sealed class StageText { string name, story; public string Name { get { return T(name); } set { name = value; } } public string Story { get { return T(story); } set { story = value; } } }

    public sealed class DungeonDef
    {
        /// <summary>0..9</summary>
        public int Index;
        public string Background, BossId; string name, story;
        public string Name { get { return T(name); } set { name = value; } } public string Story { get { return T(story); } set { story = value; } }
        /// <summary>Main element and a second one that shows up from stage 2 on.</summary>
        public Element Element, Second;
        /// <summary>Four enemy ids that live here.</summary>
        public string[] Pool;
        public StageText[] Stages;
    }

    public enum Mode { Campaign, Tower, Lair, Arena }

    /// <summary>
    /// Address of a fight. Campaign: Dungeon 0..9, Stage 0..4 (4 = boss) and a difficulty. Tower: Floor from 1.
    /// Lair: Dungeon = which lair, Stage = its level 0..9. Arena: Stage = which opponent on the board.
    /// </summary>
    public struct StageId : IEquatable<StageId>
    {
        public Mode Mode; public Difficulty Difficulty; public int Dungeon, Stage, Floor;
        public bool IsTower { get { return Mode == Mode.Tower; } }
        public bool IsCampaign { get { return Mode == Mode.Campaign; } }
        public bool IsBoss { get { return Mode == Mode.Lair || (IsTower ? Floor % 5 == 0 : IsCampaign && Stage == Dungeons.StagesPerDungeon - 1); } }
        public int Index { get { return Dungeon * Dungeons.StagesPerDungeon + Stage; } }
        public StageId(int dungeon, int stage, Difficulty difficulty = Difficulty.Normal) { Mode = Mode.Campaign; Difficulty = difficulty; Dungeon = dungeon; Stage = stage; Floor = 0; }
        public static StageId Tower(int floor) { return new StageId { Mode = Mode.Tower, Floor = Math.Max(1, floor) }; }
        public static StageId Lair(int lair, int level) { return new StageId { Mode = Mode.Lair, Dungeon = lair, Stage = level }; }
        public static StageId Arena(int slot) { return new StageId { Mode = Mode.Arena, Stage = slot }; }
        public bool Valid
        {
            get
            {
                switch (Mode)
                {
                    case Mode.Tower: return Floor > 0; case Mode.Lair: return Dungeon >= 0 && Dungeon < Lairs.Count && Stage >= 0 && Stage < Lairs.Levels; case Mode.Arena: return Stage >= 0 && Stage < XHeroS.Core.Arena.Opponents;
                    default: return Dungeon >= 0 && Dungeon < Dungeons.Count && Stage >= 0 && Stage < Dungeons.StagesPerDungeon && Difficulty >= Difficulty.Normal && Difficulty <= Difficulty.Mythic;
                }
            }
        }
        /// <summary>"2-4", "Kat 7", "Kademe 3" or "Arena".</summary>
        public string Label { get { return IsTower ? T("Floor |Kat ") + Floor : Mode == Mode.Lair ? T("Stage |Kademe ") + (Stage + 1) : Mode == Mode.Arena ? "Arena" : (Dungeon + 1) + "-" + (Stage + 1); } }
        public bool Equals(StageId o) { return Mode == o.Mode && Difficulty == o.Difficulty && Dungeon == o.Dungeon && Stage == o.Stage && Floor == o.Floor; }
        public override bool Equals(object o) { return o is StageId s && Equals(s); }
        public override int GetHashCode() { return (int)Mode * 100000 + Floor * 1000 + (int)Difficulty * 100 + Index; }
    }

    public static class Dungeons
    {
        public const int Count = 10, StagesPerDungeon = 5, StageCount = 50;
        static StageText St(string name, string story) { return new StageText { Name = name, Story = story }; }
        static DungeonDef D(int i, string name, Element e, Element second, string boss, string pool, string story, params StageText[] stages)
        { return new DungeonDef { Index = i, Name = name, Element = e, Second = second, BossId = boss, Pool = pool.Split(' '), Story = story, Stages = stages, Background = "bg_" + (i + 1) }; }

        static readonly DungeonDef[] All =
        {
            D(0, "Ashen Forge|Kül Ocağı", Element.Fire, Element.Earth, "boss_ember", "slime imp beetle wolf", "The village forge fell to fire in one night; inside, someone is still striking the anvil.|Köyün demirhanesi bir gecede ateşe teslim oldu; içeride hâlâ biri örs dövüyor.",
                St("Hot Threshold|Sıcak Eşik", "Even the door handle burns. Someone giggles inside.|Kapı kolu bile yakıyor. İçeriden kıkırdama geliyor."), St("Coal Corridor|Kömür Koridoru", "The soot on the walls is walking towards you.|Duvarlardaki isler sana doğru yürüyor."),
                St("Bellows Room|Körük Odası", "Every breath of the bellows wakes something new.|Körük her nefesinde yeni bir şey uyandırıyor."), St("Slag Pit|Cüruf Çukuru", "The crust at the bottom of the pit is stirring.|Çukurun dibindeki kabuk kıpırdıyor."), St("Narvok's Anvil|Narvok'un Örsü", "The smith looks up: you are next on the anvil.|Demirci başını kaldırıyor: sıradaki dövülecek şey sensin.")),
            D(1, "Rimefrost Pass|Kırağı Geçidi", Element.Ice, Element.Water, "boss_frost", "wolf slime wraith golem", "The mountain pass froze at midsummer; the caravans still stand inside the ice.|Dağ geçidi yaz ortasında dondu; kervanlar buzun içinde hâlâ ayakta duruyor.",
                St("Frozen Caravan|Donmuş Kervan", "The faces in the ice are blinking.|Buzdaki yüzler gözlerini kırpıyor."), St("Howling of Wolves|Kurt Uluması", "The howls come from all four sides, and all of them are hungry.|Uluma dört bir yandan geliyor; hepsi aç."),
                St("Bridge of Ice|Buz Köprüsü", "The ice answers every step you take.|Her adımda altındaki buz bir ses çıkarıyor."), St("Breathing Cave|Nefes Mağarası", "The cave is breathing. Its breath is ice.|Mağara nefes alıyor. Nefesi buz."), St("Isveth's Throne|Isveth'in Tahtı", "The queen opened her eyes; a thousand years of sleep are broken.|Kraliçe gözlerini açtı; bin yılın uykusu bölündü.")),
            D(2, "Thunder Steppe|Yıldırım Bozkırı", Element.Lightning, Element.Wind, "boss_storm", "beetle imp wolf knight", "The storm has not stopped for forty days; every bolt hits the same hill.|Bozkırda fırtına kırk gündür dinmiyor; her yıldırım aynı tepeye düşüyor.",
                St("Burnt Grass|Yanık Otlar", "The grass crackles and your hair stands on end.|Otların ucu çıtırdıyor, tüylerin diken diken."), St("Copper Spiders|Bakır Örümcekler", "Lightning crawls over the shells of the spiders.|Örümceklerin kabuğunda şimşek geziniyor."),
                St("Skarron's Raiders|Skarron'un Akıncıları", "Raiders without horses ride down out of the cloud.|Atsız akıncılar, bulutun içinden iniyor."), St("Ring of Fallen Stones|Düşen Taş Halkası", "An armoured shadow waits among the stones.|Taşların ortasında zırhlı bir gölge bekliyor."), St("Skarron's Tent|Skarron'un Otağı", "The lord stood up, and the sky rose with him.|Efendi ayağa kalktı; gök onunla birlikte doğruldu.")),
            D(3, "Howling Canyon|Uğultu Kanyonu", Element.Wind, Element.Lightning, "boss_gale", "wraith wolf imp shaman", "The canyon wind whispers the names of the lost. Today it learned yours.|Kanyonun rüzgârı kaybolanların adını fısıldıyor. Bugün seninkini de öğrendi.",
                St("Mouth of Whispers|Fısıltı Ağzı", "The wind says your name wrong. On purpose.|Rüzgâr adını yanlış söylüyor, bilerek."), St("Rope Bridge|Asma Köprü", "Something is shaking the far end of the bridge.|Köprünün öbür ucunu bir şey sallıyor."),
                St("Shaman's Fire|Şaman Ateşi", "The fire burns against the wind; the one beside it is watching you.|Ateş rüzgâra karşı yanıyor; başındaki sana bakıyor."), St("Rain of Scales|Pul Yağmuru", "Scales fall from the sky and stick in the stone.|Gökten düşen pullar taşa saplanıyor."), St("Nest of Zephyrax|Zephyrax'ın Yuvası", "That is no rock, it is a body. All of it, one body.|Kaya değil bu, gövde. Hepsi tek bir gövde.")),
            D(4, "Forgotten Quarry|Unutulmuş Taşocağı", Element.Earth, Element.Fire, "boss_quarry", "golem beetle slime knight", "The workers left the quarry in a day; the pickaxes never stopped.|İşçiler ocağı bir günde terk etti; kazma sesleri ise hiç durmadı.",
                St("Rusty Rails|Paslı Raylar", "There is no cart on the rails, yet they tremble.|Raylarda vagon yok ama titriyorlar."), St("The Stone Wakes|Taşın Uyanışı", "The face in the wall was never a carving.|Duvardaki yüz oyma değilmiş."),
                St("Lower Gallery|Alt Galeri", "Your torch is not dying, the dark is gnawing at it.|Meşalen sönmüyor, karanlık onu kemiriyor."), St("Last Shift|Son Vardiya", "The foreman still wears armour. Still on duty.|Vardiya şefi hâlâ zırhlı, hâlâ görevde."), St("Craghide's Pit|Craghide'ın Çukuru", "The hill at the bottom of the pit moved. It was no hill.|Çukurun dibindeki tepe kıpırdadı. Tepe değilmiş.")),
            D(5, "Sunken Temple|Batık Tapınak", Element.Water, Element.Shadow, "boss_tide", "slime shaman beetle knight", "The sea drew back and showed the temple; its bells still ring under water.|Deniz çekilince tapınak göründü; çanları su altında çalmaya devam ediyor.",
                St("Wet Steps|Islak Basamaklar", "The steps go down, the water comes up.|Basamaklar aşağı iniyor, su yukarı çıkıyor."), St("Bell Tower|Çan Kulesi", "With every toll something rises from the water.|Çan çaldıkça sudan bir şeyler doğruluyor."),
                St("Coral Altar|Mercan Mihrap", "The priests are covered in moss, their prayers still fresh.|Rahipler yosunla kaplı, duaları hâlâ taze."), St("Drowned Guards|Boğulmuş Muhafızlar", "Water runs out of their armour, not breath.|Zırhlarının içinden su akıyor, nefes değil."), St("Ondra's Coil|Ondra'nın Halkası", "It was never pillars that held the temple up. It was arms.|Tapınağı ayakta tutan sütunlar değilmiş; kollarmış.")),
            D(6, "Sun Palace|Güneş Sarayı", Element.Light, Element.Fire, "boss_sun", "knight shaman golem wraith", "Night never came to this palace. Its guard has forgotten sleep.|Bu sarayda gece hiç olmadı. Muhafızı uyku nedir unuttu.",
                St("Golden Court|Altın Avlu", "In this court your shadow walks ahead of you.|Avluda gölgen senden önce yürüyor."), St("Gallery of Mirrors|Ayna Galerisi", "The ones in the mirrors do not stop when you do.|Aynalardakiler seninle aynı anda durmuyor."),
                St("Hall of the Sworn|Yeminliler Salonu", "The sworn stand in line; the oath does not include you.|Yemin edenler dizilmiş; yemin seni içermiyor."), St("Scales of Light|Işık Terazisi", "You are standing on one side of the scales.|Terazinin bir kefesinde sen varsın."), St("Solmar's Watch|Solmar'ın Nöbeti", "The guard lowers the sword for the first time in a thousand years: at you.|Bekçi bin yıldır ilk kez kılıcını indiriyor: sana doğru.")),
            D(7, "Gloomwood|Zifir Ormanı", Element.Shadow, Element.Ice, "boss_umbra", "wraith wolf shaman imp", "They say no one leaves the forest rested. A lie: no one leaves.|Ormana giren uykusuz çıkar derler. Yalan: kimse çıkmadı.",
                St("Black Path|Kara Patika", "The path closes behind you.|Patika arkandan kapanıyor."), St("Tree of Eyes|Göz Ağacı", "The leaves are blinking.|Yapraklar kırpışıyor."),
                St("Circle of Sleepers|Uyuyanlar Çemberi", "They sleep standing, facing you.|Uyuyorlar, ayakta, sana dönük."), St("Lullaby|Ninni", "It sings the lullaby in your mother's voice.|Ninniyi annenin sesiyle söylüyor."), St("Nocthul's Bed|Nocthul'un Yatağı", "The weight on your chest is not a dream.|Göğsündeki ağırlık bir rüya değil.")),
            D(8, "Chimera Pit|Kimera Çukuru", Element.Fire, Element.Lightning, "boss_chimera", "golem knight wolf shaman", "The mages stitched three beasts into one body, then locked the door from outside.|Büyücüler üç canavarı tek bedene dikti, sonra kapıyı dışarıdan kilitlediler.",
                St("Locked Door|Kilitli Kapı", "The scratches on the door were made from inside.|Kapıdaki çizikler içeriden yapılmış."), St("Stitching Room|Dikiş Odası", "Something unfinished is breathing on the table.|Masada yarım kalmış bir şey nefes alıyor."),
                St("Elemental Cauldrons|Element Kazanları", "The cauldrons freeze and boil at the same time.|Kazanlar aynı anda hem donuyor hem kaynıyor."), St("Failed Attempts|Başarısız Denemeler", "They did not throw the failures away. They fed them.|Başarısız olanları atmamışlar. Beslemişler."), St("Trivorax", "Three heads turn to you at once, all of them hungry.|Üç baş aynı anda sana dönüyor; üçü de aç.")),
            D(9, "Gate of the Void|Boşluğun Kapısı", Element.Shadow, Element.Light, "boss_void", "knight wraith golem shaman", "The place where every wound opens. Behind the gate waits the king no one names.|Bütün yaraların açıldığı yer. Kapının ardında adı söylenmeyen kral bekliyor.",
                St("Starless Stair|Yıldızsız Merdiven", "Stop counting the steps; the number runs backwards.|Basamak saymayı bırak; sayı geri gidiyor."), St("Soldiers of Nothing|Hiçliğin Askerleri", "Their armour is empty, their anger is not.|Zırhların içi boş, öfkeleri dolu."),
                St("River Running Back|Tersine Akan Nehir", "Everyone you have beaten drifts in this river.|Nehirde bugüne kadar yendiklerin yüzüyor."), St("Last Lantern|Son Kandil", "You are the last light. They want that too.|Son ışık sensin. Onu da istiyorlar."), St("Malvoth's Throne|Malvoth'un Tahtı", "The king smiles: 'If you beat me, who will sit on this throne?'|Kral gülümsüyor: 'Beni yenersen, bu tahta kim oturacak?'")),
        };
        public static IReadOnlyList<DungeonDef> List { get { return All; } }
        public static DungeonDef Get(int i) { return i >= 0 && i < All.Length ? All[i] : null; }
        public const string TowerBackground = "bg_tower";
        public static string TowerName { get { return T("Endless Tower|Sonsuz Kule"); } }
        public static string TowerStory { get { return T("Each floor makes you forget the last. No one has seen the top.|Her katı bir öncekini unutturur. Kimse tepesini görmedi."); } }

        public static string NameOf(StageId s) { return s.IsTower ? TowerName + " · " + s.Label : s.Mode == Mode.Lair ? Lairs.Get(s.Dungeon).Name + " · " + s.Label : s.Mode == Mode.Arena ? "Arena" : All[s.Dungeon].Stages[s.Stage].Name; }
        public static string StoryOf(StageId s) { return s.IsTower ? TowerStory : s.Mode == Mode.Lair ? Lairs.Get(s.Dungeon).Story : s.Mode == Mode.Arena ? T("The sand is hot and the stands are full. The other team wants to win too.|Kum sıcak, tribün dolu. Karşındaki takım da kazanmak istiyor.") : All[s.Dungeon].Stages[s.Stage].Story; }
        public static string BackgroundOf(StageId s) { return s.IsTower ? TowerBackground : s.Mode == Mode.Lair ? Lairs.Get(s.Dungeon).Background : s.Mode == Mode.Arena ? "bg_7" : All[s.Dungeon].Background; }

        /// <summary>Level the team should have. Arena opponents are measured against the league instead.</summary>
        public static int RecommendedLevel(StageId s)
        {
            if (s.IsTower) return 10 + (int)Math.Round(s.Floor * 0.9);
            if (s.Mode == Mode.Lair) return 10 + (int)Math.Round(s.Stage * 5.5);
            int i = s.Index;
            if (s.Difficulty == Difficulty.Normal) return 1 + (int)Math.Round(i * 0.592);
            return s.Difficulty == Difficulty.Heroic ? 32 + (int)Math.Round(i * 0.30) : 47 + (int)Math.Round(i * 0.265);
        }
        /// <summary>The third star asks to win within this many turns of the team.</summary>
        public static int ParTurns(StageId s) { return s.IsBoss ? 40 : 14 + 7 * Encounters.WaveCount(s); }
    }

    public sealed class LairDef { public int Index, OpensAfter; public string BossId, Background; string name, story; public string Name { get { return T(name); } set { name = value; } } public string Story { get { return T(story); } set { story = value; } } public Element Element; public SetId[] Sets; }
    /// <summary>Boss fights that can be repeated for one kind of gear.</summary>
    public static class Lairs
    {
        public const int Levels = 10;
        static LairDef L(int i, int after, string name, string boss, Element e, string bg, string story, params SetId[] sets) { return new LairDef { Index = i, OpensAfter = after, Name = name, BossId = boss, Element = e, Background = bg, Story = story, Sets = sets }; }
        static readonly LairDef[] All =
        {
            L(0, 1, "Stone Giant's Pit|Taş Devin Çukuru", "boss_quarry", Element.Earth, "bg_5", "Rises from the same spot every morning and falls on it every evening.|Her sabah aynı yerden kalkar, her akşam aynı yere yıkılır.", SetId.Life, SetId.Defense, SetId.Riposte, SetId.Aegis),
            L(1, 2, "Dragon's Nest|Ejder Yuvası", "boss_gale", Element.Wind, "bg_4", "The bones in the nest are sorted into sets.|Yuvadaki kemikler set set dizilmiş.", SetId.Offense, SetId.Cruel, SetId.Savage, SetId.Stun),
            L(2, 3, "Ice Castle|Buz Kalesi", "boss_frost", Element.Ice, "bg_2", "The gate is open. The cold itself leads you in.|Kapı açık. Soğuk seni içeri kendisi alıyor.", SetId.Focus, SetId.Ward, SetId.Regen, SetId.Speed),
            L(3, 5, "Sun Gate|Güneş Kapısı", "boss_sun", Element.Light, "bg_7", "The guard here keeps the time and writes down how long you last.|Bekçi burada saat tutar: ne kadar dayandığını yazar.", SetId.Keen, SetId.Speed, SetId.Leech, SetId.Savage),
            L(4, 6, "Essence Cauldron|Öz Kazanı", "boss_chimera", Element.Fire, "bg_9", "Each of the three heads drips another essence. No gear here, but plenty of essence and books.|Üç başın her biri başka bir öz damlatıyor. Ekipman yok; bol öz ve kitap var."),
        };
        public const int Count = 5;
        public static IReadOnlyList<LairDef> List { get { return All; } }
        public static LairDef Get(int i) { return i >= 0 && i < All.Length ? All[i] : null; }
        public static bool GivesEssence(int i) { return i == 4; }
    }

    public static class Arena
    {
        public const int Opponents = 3; public const int MaxPoints = 2000;
        static readonly string[] Leagues = { "Bronze|Bronz", "Silver|Gümüş", "Gold|Altın", "Platinum|Platin", "Diamond|Elmas" };
        static readonly int[] From = { 0, 150, 400, 750, 1200 };
        public static int League(int points) { int l = 0; for (int i = 0; i < From.Length; i++) if (points >= From[i]) l = i; return l; }
        public static string LeagueName(int points) { return T(Leagues[League(points)]) + T(" League| Lig"); }
        /// <summary>Points where the next league starts, or 0 at the top.</summary>
        public static int NextAt(int points) { int l = League(points); return l + 1 < From.Length ? From[l + 1] : 0; }
        public static int Level(int points, int slot) { return Math.Max(4, Math.Min(66, 8 + points / 22 + (slot - 1) * 3)); }
        public static int WinPoints(int slot) { return 14 + 6 * slot; }
        public static int LossPoints(int slot) { return 9 - 3 * slot; }
        public static int Medals(int points, int slot) { return 3 + slot + League(points); }
        static readonly string[] A = { "Steppe|Bozkır", "Crimson|Kızıl", "Sleeping|Uyuyan", "Salt|Tuz", "Night|Gece", "Copper|Bakır", "Windy|Rüzgârlı", "Seven|Yedi", "Silent|Sessiz", "Broken|Kırık" }, B = { "Wolves|Kurtlar", "Eagles|Kartallar", "Spears|Mızraklar", "Sentries|Nöbetçiler", "Foxes|Tilkiler", "Lanterns|Fenerler", "Wheels|Çarklar", "Shadows|Gölgeler", "Bells|Çanlar", "Manes|Yeleler" };
        public static string TeamName(ulong seed) { var r = new Rng(seed); return T(r.Pick(A)) + " " + T(r.Pick(B)); }
        /// <summary>An opponent is made from its seed alone, so the board can be saved as numbers.</summary>
        public static List<Combatant> Team(ulong seed, int points, int slot)
        {
            var r = new Rng(seed); r.NextULong(); r.NextULong(); int level = Level(points, slot); var team = new List<Combatant>(); var used = new HashSet<string>();
            while (team.Count < Balance.TeamSize)
            {
                var d = r.Pick(Fighters.Champions);
                int most = level < 14 ? 2 : level < 26 ? 3 : 4; if ((int)d.Rarity > most || (level > 34 && d.Rarity < Rarity.Rare) || !used.Add(d.Id)) continue;
                if (team.Count == 3 && !team.Exists(x => x.Def.Role == Role.Support) && d.Role != Role.Support) { used.Remove(d.Id); continue; }
                team.Add(Encounters.Enemy(d, d.Element, level, false, Balance.ArenaHp, Balance.ArenaAtk));
            }
            Encounters.Lead(team); Bonds.Apply(team); return team;
        }
    }

    /// <summary>Builds the enemies of a stage. The same stage always has the same enemies.</summary>
    public static class Encounters
    {
        /// <summary>An enemy at a level. Its numbers grow a little faster than a bare champion's, because the player's team also collects gear.</summary>
        public static Combatant Enemy(FighterDef d, Element e, int level, bool elite, double hp, double atk)
        {
            int rank = Balance.RankFor(level); var s = Stats.Base(d, level, rank); double gear = Balance.EnemyGear(level);
            s.Hp *= hp * gear * (elite ? 1.6 : 1); s.Atk *= atk * gear * (elite ? 1.15 : 1); s.Def *= 0.75 + 0.35 * gear; s.Acc += level * 1.1; s.Res += level * 0.7; s.Spd *= 0.97 + level * 0.0022;
            return new Combatant { Def = d, Element = e, Level = level, Rank = rank, Elite = elite, Stats = s };
        }
        /// <summary>Applies the leader's aura of a finished team.</summary>
        public static void Lead(List<Combatant> team)
        {
            var a = team.Count > 0 ? team[0].Def.Aura : null; if (a == null) return;
            foreach (var c in team)
            {
                if (a.Only.HasValue && a.Only.Value != c.Element) continue;
                if (a.Stat <= StatId.Spd) c.Stats[a.Stat] *= 1 + a.Amount; else c.Stats[a.Stat] += a.Amount;
            }
        }

        struct Slot { public string Id; public Element Element; public bool Elite; }
        public static int WaveCount(StageId s) { return s.Mode == Mode.Arena || s.Mode == Mode.Lair ? 1 : Waves(s).Count; }

        /// <summary>Arena opponents come from Arena.Team. The two factors are for the balance tests.</summary>
        public static List<List<Combatant>> Build(StageId s, double hpFactor = 1, double atkFactor = 1)
        {
            int level = Dungeons.RecommendedLevel(s); var result = new List<List<Combatant>>();
            foreach (var w in Waves(s))
            {
                var list = new List<Combatant>();
                double crowd = w.Count <= 1 ? 1.25 : w.Count == 2 ? 1.12 : w.Count == 3 ? 1 : 0.88;
                foreach (var e in w)
                {
                    var d = Fighters.Get(e.Id); double hp, atk;
                    if (d.Boss) { hp = Balance.BossHp(s); atk = Balance.BossAtk(s); } else { hp = Balance.StageHp(s) * crowd; atk = Balance.StageAtk(s) * crowd; }
                    list.Add(Enemy(d, e.Element, level, e.Elite, hp * hpFactor, atk * atkFactor));
                }
                result.Add(list);
            }
            return result;
        }
        /// <summary>What the bosses of a stage can call: weaker versions of a creature.</summary>
        public static Dictionary<string, Combatant> Helpers(StageId s)
        {
            var d = new Dictionary<string, Combatant>(); int level = Dungeons.RecommendedLevel(s);
            foreach (var id in new[] { "wraith", "knight" }) d[id] = Enemy(Fighters.Get(id), Element.Shadow, level, false, Balance.StageHp(s) * 0.7, Balance.StageAtk(s) * 0.7);
            return d;
        }

        static List<List<Slot>> Waves(StageId s)
        {
            var waves = new List<List<Slot>>();
            if (s.Mode == Mode.Lair) { var l = Lairs.Get(s.Dungeon); waves.Add(new List<Slot> { new Slot { Id = l.BossId, Element = l.Element } }); return waves; }
            if (s.IsTower) { TowerWaves(s.Floor, waves); return waves; }
            var d = Dungeons.Get(s.Dungeon); bool hard = s.Difficulty != Difficulty.Normal, first = s.Dungeon == 0 && !hard;
            Slot N(int i, bool second = false, bool elite = false) { return new Slot { Id = d.Pool[i], Element = second ? d.Second : d.Element, Elite = elite }; }
            void W(params Slot[] w) { waves.Add(new List<Slot>(w)); }
            switch (s.Stage)
            {
                case 0: if (first) W(N(0), N(1)); else { W(N(0), N(1)); W(N(1), N(0, true, hard), N(1)); } break;
                case 1: if (first) W(N(1), N(0), N(1)); else { W(N(1), N(0, true), N(1)); W(N(0), N(2, false, hard), N(1)); } break;
                case 2: W(N(0), N(2)); W(N(1), N(2, true, hard), N(1)); break;
                case 3: W(N(1), N(2, true), N(0)); W(N(0), N(3, false, true), N(1)); break;
                default: if (!first) W(N(0), N(3, true), N(1)); W(new Slot { Id = d.BossId, Element = d.Element }); break;
            }
            return waves;
        }

        static void TowerWaves(int floor, List<List<Slot>> waves)
        {
            var rng = new Rng((ulong)floor * 7919UL + 17UL); rng.NextULong();
            if (floor % 5 == 0)
            {
                var boss = Dungeons.Get((floor / 5 - 1) % Dungeons.Count);
                waves.Add(new List<Slot> { new Slot { Id = boss.BossId, Element = floor > 50 ? (Element)rng.Next(8) : boss.Element } });
                return;
            }
            var main = (Element)rng.Next(8); var second = (Element)rng.Next(8); int waveCount = rng.Chance(0.4) ? 2 : 1;
            for (int w = 0; w < waveCount; w++)
            {
                var list = new List<Slot>(); int count = 2 + rng.Next(3);
                for (int i = 0; i < count; i++) list.Add(new Slot { Id = Fighters.Wild[rng.Next(8)], Element = rng.Chance(0.6) ? main : second, Elite = rng.Chance(0.15) });
                waves.Add(list);
            }
        }
    }

    /// <summary>What becomes available when a stage is cleared for the first time.</summary>
    public static class Unlocks
    {
        public static readonly StageId ForArena = new StageId(1, 2), ForTower = new StageId(1, 4);
        public static StageId ForLair(int i) { return new StageId(Lairs.Get(i).OpensAfter - 1, 4); }
        public static bool HasTower(GameState g) { return g.IsCleared(ForTower); }
        public static bool HasArena(GameState g) { return g.IsCleared(ForArena); }
        public static bool HasLair(GameState g, int i) { return g.IsCleared(ForLair(i)); }
        /// <summary>Lines for the result screen after a first clear.</summary>
        public static List<string> At(StageId s)
        {
            var l = new List<string>();
            if (s.Equals(ForArena)) l.Add(T("Arena unlocked|Arena açıldı")); if (s.Equals(ForTower)) l.Add(T("Endless Tower unlocked|Sonsuz Kule açıldı"));
            foreach (var x in Lairs.List) if (s.Equals(ForLair(x.Index))) l.Add(x.Name + T(" unlocked| açıldı"));
            if (s.IsCampaign && s.Index == Dungeons.StageCount - 1 && s.Difficulty != Difficulty.Mythic) l.Add(Names.Of(s.Difficulty + 1) + T(" difficulty unlocked| zorluğu açıldı"));
            return l;
        }
        public static bool StageOpen(GameState g, StageId s) { return WhyStage(g, s) == null; }
        /// <summary>Line for a closed stage, null when it is open.</summary>
        public static string WhyStage(GameState g, StageId s)
        {
            if (!s.Valid) return T("There is no such stage.|Böyle bir aşama yok.");
            switch (s.Mode)
            {
                case Mode.Tower: return !HasTower(g) ? T($"The tower opens after {ForTower.Label}.|Kule, {ForTower.Label} tamamlanınca açılır.") : s.Floor > g.TowerBest + 1 ? T("Clear the previous floor first.|Önce önceki katı geç.") : null;
                case Mode.Arena: return HasArena(g) ? null : T($"The arena opens after {ForArena.Label}.|Arena, {ForArena.Label} tamamlanınca açılır.");
                case Mode.Lair: return !HasLair(g, s.Dungeon) ? T($"Opens after {ForLair(s.Dungeon).Label}.|{ForLair(s.Dungeon).Label} tamamlanınca açılır.") : s.Stage > g.LairBest[s.Dungeon] ? T("Clear the previous stage first.|Önce önceki kademeyi geç.") : null;
            }
            if (s.Index > 0) return g.IsCleared(new StageId((s.Index - 1) / 5, (s.Index - 1) % 5, s.Difficulty)) ? null : T("Clear the previous stage first.|Önce bir önceki aşamayı tamamla.");
            return s.Difficulty == Difficulty.Normal || g.IsCleared(new StageId(9, 4, s.Difficulty - 1)) ? null : T($"Clear 10-5 on {Names.Of(s.Difficulty - 1)} difficulty first.|Önce {Names.Of(s.Difficulty - 1)} zorluğunda 10-5 aşamasını tamamla.");
        }
    }
}
