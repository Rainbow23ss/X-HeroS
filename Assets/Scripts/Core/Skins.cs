using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    /// <summary>
    /// Other clothes: two for every champion, for looks only. Each opens in one of two ways, whichever comes first: paid with moon silk,
    /// or by mastering the champion. Mastery belongs to the champion's name, not to one copy, so training away a twin loses nothing.
    /// </summary>
    public static class Skins
    {
        public const int Count = 2;

        static readonly Dictionary<string, string[]> names = new Dictionary<string, string[]>
        {
            { "alper", new[] { "Frostforged|Ayazda Dövülen", "Phoenix Heir|Anka Varisi" } },
            { "archer", new[] { "Autumn Hunter|Güz Avcısı", "Moon Huntress|Ay Avcısı" } },
            { "dancer", new[] { "Desert Rose|Çöl Gülü", "Butterfly Queen|Kelebek Kraliçe" } },
            { "elf", new[] { "Autumn Court|Güz Sarayı", "Star Reader|Yıldız Okuyan" } },
            { "monk", new[] { "Straw Wanderer|Hasırlı Gezgin", "Thunder Elder|Yıldırım Atası" } },
            { "orc", new[] { "Head Chef|Baş Aşçı", "Bone Chief|Kemik Reis" } },
            { "paladin", new[] { "Night Oath|Gece Yemini", "Dragonsworn|Ejder Yeminli" } },
            { "priest", new[] { "Spring Bloom|Bahar Çiçeği", "Eclipse Saint|Tutulma Azizesi" } },
            { "rogue", new[] { "Red Fox|Kızıl Tilki", "Silver Phantom|Gümüş Hayalet" } },
            { "seer", new[] { "Coral Reef|Mercan Resifi", "Jellyfish Oracle|Denizanası Kâhini" } },
            { "smith", new[] { "Winter Elder|Kış Baba", "Magma King|Magma Kralı" } },
            { "warden", new[] { "Snow Watch|Kar Nöbeti", "Forest King|Orman Kralı" } },
            { "witch", new[] { "Crimson Moon|Kızıl Ay", "Candy Witch|Şeker Cadısı" } },
            { "harper", new[] { "Cherry Wind|Kiraz Rüzgârı", "Swan Song|Kuğu Şarkısı" } },
            { "briar", new[] { "Snow Rose|Kar Gülü", "Poison Garden|Zehir Bahçesi" } },
            { "captain", new[] { "Red Admiral|Kızıl Amiral", "Ghost Ship|Hayalet Gemi" } },
            { "maestro", new[] { "Crimson Opera|Kızıl Opera", "Clockwork|Saat Ustası" } },
            { "slime", new[] { "Strawberry Jelly|Çilekli Jöle", "Slime King|Balçık Kral" } },
            { "imp", new[] { "Jester|Soytarı", "Little Dragon|Minik Ejder" } },
            { "wolf", new[] { "Ember Fang|Kor Dişi", "Moon Wolf|Ay Kurdu" } },
            { "golem", new[] { "Snowman|Kardan Adam", "Crystal Heart|Kristal Yürek" } },
            { "wraith", new[] { "Pumpkin Reaper|Balkabağı Tırpancısı", "Gilded Reaper|Altın Tırpancı" } },
            { "beetle", new[] { "Ladybird|Uğur Böceği", "Silk Queen|İpek Kraliçe" } },
            { "knight", new[] { "Black Knight|Kara Şövalye", "Lion Knight|Aslan Şövalye" } },
            { "shaman", new[] { "Mushroom Cap|Mantar Şapka", "Spirit Fire|Ruh Ateşi" } },
            { "narvok", new[] { "Cold Iron|Soğuk Demir", "Golden Furnace|Altın Ocak" } },
            { "isveth", new[] { "Spring Thaw|Bahar Suyu", "Black Ice|Kara Buz" } },
            { "cakar", new[] { "Snow Owl|Kar Baykuşu", "Night Raven|Gece Kuzgunu" } },
            { "zephyrax", new[] { "Cherry Dragon|Kiraz Ejderi", "Golden Dragon|Altın Ejder" } },
            { "craghide", new[] { "Autumn Hill|Güz Tepesi", "Waking Volcano|Uyanan Yanardağ" } },
            { "abra", new[] { "Coral Queen|Mercan Kraliçesi", "Light of the Deep|Derinlerin Işığı" } },
            { "solmar", new[] { "Moon Guard|Ay Muhafızı", "Fallen Sun|Sönen Güneş" } },
            { "nocthul", new[] { "Red Nightmare|Kızıl Kâbus", "Sweet Dream|Tatlı Rüya" } },
            { "trivorax", new[] { "Snow Lion|Kar Aslanı", "Jade Guardian|Yeşim Bekçi" } },
            { "malvoth", new[] { "Blood Throne|Kan Tahtı", "First King|İlk Kral" } },
        };

        public static bool Exists(string id, int skin) { return id != null && skin >= 1 && skin <= Count && names.ContainsKey(id); }
        /// <summary>0 is what the champion always wore.</summary>
        public static string Name(string id, int skin) { return Exists(id, skin) ? T(names[id][skin - 1]) : T("Classic|Klasik"); }
        /// <summary>What a picture or figure of that skin is called after the plain one.</summary>
        public static string Suffix(int skin) { return skin > 0 ? "_s" + skin : ""; }

        // By rarity, common to legendary. The second skin costs twice the silk and three times the mastery.
        static readonly int[] silk = { 50, 60, 70, 85, 100 }, wins = { 25, 30, 36, 44, 52 };
        public static int Price(FighterDef d, int skin) { return silk[(int)d.Rarity] * (skin == 2 ? 2 : 1); }
        /// <summary>Mastery points that open the skin for free.</summary>
        public static int Need(FighterDef d, int skin) { return wins[(int)d.Rarity] * (skin == 2 ? 3 : 1); }

        static bool Hard(StageId s) { return s.IsBoss || s.Mode == Mode.Arena; }
        /// <summary>Mastery for a fight the player watched and won. Multi-battles are over at once, so they give neither mastery nor silk.</summary>
        public static int Points(StageId s) { return Hard(s) ? 2 : 1; }
        public static int Silk(StageId s, bool first) { return (Hard(s) ? 3 : 1) + (first && s.Mode != Mode.Arena ? s.IsBoss ? 7 : 1 : 0); }
        public const int OldSaveSilk = 200;
    }
}
