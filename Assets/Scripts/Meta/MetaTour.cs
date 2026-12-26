using System.Collections;
using System.Linq;
using UnityEngine;
using XHeroS.App;
using XHeroS.Core;

namespace XHeroS.Meta
{
    // Self-check of the menu pages with a fresh game and with a rich one.
    static class MetaTour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Tour.Add("meta_new", () => Pages("new", GameSession.NewGame(5)));
            Tour.Add("meta_rich", () => Pages("rich", Rich()));
            Tour.Add("meta_more", More);
            Tour.Add("meta_result", Results);
            Tour.Add("meta_help", Help);
            Tour.Add("meta_teams", Teams);
            Tour.Add("meta_odds", Odds);
            Tour.Add("meta_close", Close);
            Tour.Add("meta_skins", SkinTour);
            Tour.Add("skins_all", AllSkins);
        }

        // A player in the middle of the game: twenty champions, a trained team, gear and some money.
        public static GameSession Rich(int level = 38)
        {
            var s = GameSession.NewGame(11); var g = s.State; g.Level = level; g.Xp = 900; g.Gold = 90000000; g.Shards = 9000; g.Books = 12; g.Medals = 90; g.TowerBest = 12; g.MainQuest = 14; g.ArenaPoints = 512; g.CampSince = (long)(System.DateTime.Now - new System.DateTime(1970, 1, 1)).TotalSeconds - 7 * 3600;
            for (int i = 0; i < 50; i++) g.Stars[0][i] = i % 4 == 3 ? 2 : 3;
            for (int i = 0; i < 7; i++) g.Stars[1][i] = 1;
            for (int i = 0; i < 5; i++) g.LairBest[i] = 5 - i;
            for (int i = 0; i < 3; i++) g.Stones[i] = 60; s.Summon(StoneId.Sacred, 10); s.Summon(StoneId.Ancient, 10); s.Summon(StoneId.Green, 10);
            for (int d = 0; d < 6; d++) for (int t = 0; t < 3; t++) s.ClaimStarChest(d, Difficulty.Normal, t);
            for (int r = 0; r < 9; r++) { while (g.Shop.Count > 0 && s.BuyItem(0).Ok) { } s.RefreshShop(); }
            int n = 0; foreach (var c in g.Champions) { if (c.Def.Rarity < Rarity.Rare && n > 14) continue; n++; c.Rank = c.Def.Rarity >= Rarity.Rare ? 4 : 2; c.Level = c.Cap - n % 7; c.Ascend = n % 4; }
            for (int m = 0; m < 4; m++) s.AutoTeam(m == 0 ? new StageId(6, 2) : m == 1 ? StageId.Tower(13) : m == 2 ? StageId.Lair(0, 5) : StageId.Arena(1));
            foreach (var c in g.TeamOf(Mode.Campaign)) { s.EquipBest(c.Uid); }
            g.Gold = 48250; g.Shards = 320; for (int i = 0; i < Balance.StoneKinds; i++) g.Stones[i] = 14 - i * 2;
            Quests.Report(g, "react", 400); Quests.Report(g, "win", 120); Quests.Report(g, "kill", 430);
            return s;
        }

        // The gear window (a worn piece, a bare slot) and the camp chest close with their button.
        static IEnumerator Close()
        {
            var s = GameSession.NewGame(5); Game.UseForTour(s);
            foreach (int slot in new[] { 0, 2 })
            {
                yield return Tour.Go("champs", "2", 0.4f); var slots = Object.FindObjectsByType<UnityEngine.UI.Button>().Where(b => Mathf.Approximately(((RectTransform)b.transform).sizeDelta.x, 150)).OrderByDescending(b => b.transform.position.y).ThenBy(b => b.transform.position.x).ToList();
                if (slots.Count != 6) Debug.LogError("XH_SLOTS " + slots.Count); else slots[slot].onClick.Invoke(); yield return Shut("close_gear_" + slot);
            }
            var rich = Rich(); Game.UseForTour(rich); MapPage.Reset(); yield return Tour.Go("map", new StageId(6, 2), 0.4f); Press("Camp chest|Kamp sandığı"); yield return Shut("close_camp");
        }
        static IEnumerator Shut(string shot)
        {
            yield return new WaitForSecondsRealtime(0.5f); if (!Router.ModalOpen) Debug.LogError("XH_NOT_OPEN " + shot); yield return Tour.Shot(shot);
            Press("Close|Kapat"); yield return null; yield return null; if (Router.ModalOpen) Debug.LogError("XH_NOT_CLOSED " + shot);
        }

        // The chances a new player and a collector see for the two stones that look at who is known.
        static IEnumerator Odds()
        {
            var s = GameSession.NewGame(5); Game.UseForTour(s); yield return Tour.Go("shop", null, 0.4f); yield return Tour.Shot("odds_shop");
            foreach (var k in new[] { StoneId.Green, StoneId.Ancient, StoneId.Sun, StoneId.Twin, StoneId.Star }) { yield return Tour.Go("portal", k, 0.4f); yield return Tour.Shot("odds_new_" + k); }
            foreach (var d in Fighters.Champions) if (d.Rarity <= Rarity.Rare) s.State.Counters["met." + d.Id] = 1;
            foreach (var k in new[] { StoneId.Twin, StoneId.Star }) { yield return Tour.Go("portal", k, 0.4f); yield return Tour.Shot("odds_half_" + k); }
        }

        static IEnumerator Pages(string name, GameSession s)
        {
            Game.UseForTour(s); MapPage.Reset();
            foreach (var p in new[] { "map", "modes", "champs", "portal", "bag", "shop", "quests", "index" }) { yield return Tour.Go(p, null, 0.6f); yield return Tour.Shot(name + "_" + p); }
        }

        static IEnumerator More()
        {
            var s = Rich(); Game.UseForTour(s); MapPage.Reset();
            yield return Tour.Go("map", new StageId(6, 4), 0.6f); yield return Tour.Shot("more_map_boss");
            yield return Tour.Go("team", new StageId(6, 2), 0.6f); yield return Tour.Shot("more_team");
            yield return Tour.Go("modes", StageId.Lair(1, 3), 0.6f); yield return Tour.Shot("more_lairs");
            yield return Tour.Go("modes", StageId.Tower(13), 0.6f); yield return Tour.Shot("more_tower");
            yield return Tour.Go("champs", "1", 0.6f); yield return Tour.Shot("more_skills");
            yield return Tour.Go("champs", "2", 0.6f); yield return Tour.Shot("more_gear");
            yield return Tour.Go("champs", "0", 0.3f);
            foreach (var text in new[] { "Camp", "Claim", "Train", "Summon 10", "Multi\n×10" })
            {
                if (text == "Camp") yield return Tour.Go("map", new StageId(6, 2), 0.4f); if (text == "Train") yield return Tour.Go("champs", "0", 0.3f); if (text == "Summon 10") yield return Tour.Go("portal", null, 0.3f); if (text.StartsWith("Multi")) yield return Tour.Go("map", new StageId(0, 0), 0.3f);
                foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>()) { var t = b.GetComponentInChildren<UnityEngine.UI.Text>(); if (t != null && (t.text == text || text == "Camp" && t.text == "Camp chest") && b.interactable) { b.onClick.Invoke(); break; } }
                yield return new WaitForSecondsRealtime(text == "Summon 10" ? 6 : 0.7f); yield return Tour.Shot("more_dialog_" + (text == "Camp" ? "camp" : text == "Claim" ? "spoils" : text == "Train" ? "train" : text == "Summon 10" ? "summon" : "many"));
                if (text != "Camp") while (Router.ModalOpen) { UI.CloseModal(); yield return null; }
            }
        }

        static void Press(string start) { foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>()) { var t = b.GetComponentInChildren<UnityEngine.UI.Text>(); if (t != null && b.interactable && t.text.StartsWith(XHeroS.Core.Lang.T(start))) { b.onClick.Invoke(); return; } } Debug.LogError("XH_NO_BUTTON " + start); }
        static IEnumerator Say(string start, string shot)
        {
            foreach (var h in Object.FindObjectsByType<Hint>()) { if (h.Title != XHeroS.Core.Lang.T(start)) continue; h.Show(); var c = new Vector3[4]; ((RectTransform)h.transform).GetWorldCorners(c); Pointer.Held = (c[0] + c[2]) / 2; yield return new WaitForSecondsRealtime(0.4f); yield return Tour.Shot(shot); Pointer.Held = null; yield break; }
            Debug.LogError("XH_NO_HINT " + start);
        }

        // The helpers: explanations, elements, the pointer, claim all, auto raise, dressing, the summoning show.
        static IEnumerator Help()
        {
            var s = Rich(); Game.UseForTour(s); MapPage.Reset(); var g = s.State;
            yield return Tour.Go("champs", "0", 0.6f); yield return Say("Ascend|Uyandır", "help_ascend"); yield return Say("Skill book|Yetenek kitabı", "help_book"); yield return Say("Auto raise|Oto yükselt", "help_auto");
            foreach (var h in Object.FindObjectsByType<Hint>()) if (h.GetComponentsInChildren<UnityEngine.UI.Image>().Length == 2 && h.transform.parent.name == "panel_dark") { h.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); break; }
            yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("help_element"); UI.CloseModal(); yield return null;
            // Copies and weak kin to feed
            var c = g.TeamOf(Mode.Campaign)[1]; for (int i = 0; i < 2; i++) g.Champions.Add(new Champion { Uid = 9000 + i, Id = c.Id, Rank = 1, Level = 1 }); int n = 0; foreach (var d in Fighters.Champions) if (d.Element == c.Def.Element && d.Rarity <= Rarity.Rare) for (int i = 0; i < 4; i++) g.Champions.Add(new Champion { Uid = 9100 + n++, Id = d.Id, Rank = 1, Level = 1 }); c.Level = 5;
            yield return Tour.Go("champs", c.Uid, 0.5f); Press("Auto|Oto"); yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("help_raise"); Press("Raise|Yükselt"); yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("help_raised");
            Press("Dress|En güç"); yield return new WaitForSecondsRealtime(0.4f); yield return Tour.Shot("help_dressed");
            yield return Tour.Go("quests", null, 0.4f); Press("Claim all|Hepsini"); yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("help_claimed"); UI.CloseModal(); yield return null;
            yield return Tour.Go("team", new StageId(6, 2), 0.4f); yield return Say("Synergy|Sinerji", "help_synergy"); yield return Say("Auto best|Oto en iyi", "help_best");
            yield return Tour.Go("shop", null, 0.4f); yield return Say("Green Stone|Yeşil Taş", "help_price_stone"); yield return Say("20 Essence|20 Öz", "help_price_essence");
            yield return Tour.Go("index", null, 0.4f); foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>()) if (b.name == "Card" && b.GetComponent<Hint>() == null) { b.onClick.Invoke(); break; } yield return new WaitForSecondsRealtime(0.4f); yield return Tour.Shot("help_index_open"); UI.CloseModal(); yield return null;
            // The stones, and one summoning from start to end
            foreach (var k in new[] { StoneId.Sun, StoneId.Moon, StoneId.Star }) { yield return Tour.Go("portal", k, 0.4f); yield return Tour.Shot("help_stone_" + k); }
            Press("Summon 1|1 çağır"); foreach (var at in new[] { 0.6f, 0.45f, 0.35f, 0.3f, 1.6f }) { yield return new WaitForSecondsRealtime(at); yield return Tour.Shot("help_call_" + ++n); }
            UI.CloseModal(); yield return null; yield return Tour.Go("portal", StoneId.Ancient, 0.3f);
            int frames = 0; float from = Time.realtimeSinceStartup; Press(XHeroS.Core.Lang.Turkish ? "|10 çağır" : "Summon 10|"); while (Time.realtimeSinceStartup - from < 6) { frames++; if (frames == 110) yield return Tour.Shot("help_ten_mid"); yield return null; }
            Debug.Log("XH_SUMMON fps=" + (frames / (Time.realtimeSinceStartup - from)).ToString("0")); yield return Tour.Shot("help_ten");
        }

        // Building teams, the one click for all modes, and choosing a team where the fight is.
        static IEnumerator Teams()
        {
            var fresh = GameSession.NewGame(5); Game.UseForTour(fresh); yield return Tour.Go("team", null, 0.6f); yield return Tour.Shot("teams_new");
            var s = Rich(); Game.UseForTour(s); MapPage.Reset(); var g = s.State; for (int m = 0; m < 4; m++) s.UseTeam((Mode)m, 0); for (int n = GameState.SavedTeams; n < g.Teams.Length; n++) System.Array.Clear(g.Teams[n], 0, 4);
            yield return Tour.Go("team", null, 0.6f); yield return Tour.Shot("teams_before"); float from = Time.realtimeSinceStartup, worst = 0; Press("Auto set|Bütün modları"); for (int f = 0; f < 600 && (g.Use[3] != GameState.AutoTeamOf(Mode.Arena) || Router.ModalOpen); f++) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            Debug.Log("XH_AUTOALL " + (Time.realtimeSinceStartup - from).ToString("0.00") + "s worst frame " + worst.ToString("0.00") + "s"); for (int m = 0; m < 4; m++) if (g.Use[m] != GameState.AutoTeamOf((Mode)m)) Debug.LogError("XH_AUTOALL mode " + m + " kept its team");
            yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("teams_all"); Press("Team 2|Takım 2"); yield return new WaitForSecondsRealtime(0.3f); yield return Tour.Shot("teams_empty"); Press("Auto best|Oto en iyi"); if (g.TeamAt(1).Count != 4) Debug.LogError("XH_FILL team 2 is not full"); yield return new WaitForSecondsRealtime(0.4f); yield return Tour.Shot("teams_filled");
            yield return Tour.Go("map", new StageId(6, 2), 0.4f); Press("Choose team: |Takım seç: "); yield return new WaitForSecondsRealtime(0.4f); yield return Tour.Shot("teams_pick"); Press("Edit teams|Takımları düzenle"); while (Router.Busy) yield return null; yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("teams_from_stage"); if (Router.CurrentName != "team") Debug.LogError("XH_EDIT stayed on " + Router.CurrentName);
            Press("Back to the fight|Savaşa dön"); while (Router.Busy) yield return null; if (Router.CurrentName != "map") Debug.LogError("XH_BACK went to " + Router.CurrentName); yield return Tour.Go("modes", StageId.Arena(0), 0.4f); Press("Choose team: |Takım seç: "); yield return new WaitForSecondsRealtime(0.4f); yield return Tour.Shot("teams_pick_arena"); UI.CloseModal(); yield return null;
            // The longer Turkish words must fit as well.
            bool was = XHeroS.Core.Lang.Turkish; XHeroS.Core.Lang.Turkish = true; yield return Tour.Go("team", new StageId(6, 2), 0.4f); yield return Tour.Shot("teams_tr"); yield return Tour.Go("champs", "0", 0.4f); yield return Tour.Shot("teams_tr_champs");
            yield return Tour.Go("modes", StageId.Lair(0, 3), 0.4f); yield return Tour.Shot("teams_tr_lair"); Press("Choose team: |Takım seç: "); yield return new WaitForSecondsRealtime(0.4f); yield return Tour.Shot("teams_tr_pick"); UI.CloseModal(); XHeroS.Core.Lang.Turkish = was; yield return null;
        }

        // Trying on, buying, wearing, and a skin that mastery opened, in both languages.
        static IEnumerator SkinTour()
        {
            var s = Rich(); Game.UseForTour(s); MapPage.Reset(); var g = s.State; g.Silk = 130; g.Champions.RemoveAll(x => x.Id == "alper"); g.Champions.Add(new Champion { Uid = 9100, Id = "alper", Rank = 3, Level = 20 }); var c = g.Champions.First(x => x.Id == "alper"); g.Counters[GameState.MasteryKey("alper")] = 17;
            yield return Tour.Go("champs", c.Uid, 0.3f); yield return Tour.Go("champs", "3", 0.6f); yield return Tour.Shot("skins_before"); Press(XHeroS.Core.Lang.T("or buy for |ya da satın al: ") + Skins.Price(c.Def, 1)); yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("skins_buy");
            Press("Buy and wear|Al ve giydir"); yield return new WaitForSecondsRealtime(0.6f); yield return Tour.Shot("skins_bought"); if (g.SkinOf("alper") != 1 || g.Silk != 130 - Skins.Price(c.Def, 1)) Debug.LogError("XH_SKIN not bought");
            Press(XHeroS.Core.Lang.T("or buy for |ya da satın al: ") + Skins.Price(c.Def, 2)); yield return new WaitForSecondsRealtime(0.5f); yield return Tour.Shot("skins_poor"); if (g.OwnsSkin("alper", 2)) Debug.LogError("XH_SKIN given away");
            Press("Wear|Giydir"); yield return new WaitForSecondsRealtime(0.3f); if (g.SkinOf("alper") != 0) Debug.LogError("XH_SKIN classic not worn"); s.WearSkin("alper", 1); yield return Say("Mastery|Ustalık", "skins_hint"); yield return Tour.Go("map", new StageId(0, 0), 0.4f); yield return Say("Multi-battle|Çoklu savaş", "skins_multi");
            bool was = XHeroS.Core.Lang.Turkish; XHeroS.Core.Lang.Turkish = !was; yield return Tour.Go("champs", "3", 0.6f); yield return Tour.Shot("skins_other"); XHeroS.Core.Lang.Turkish = was;
            // A fight in the new clothes, with a skin that opens at the end.
            foreach (var x in g.TeamOf(Mode.Campaign)) g.Counters[GameState.MasteryKey(x.Id)] = Skins.Need(x.Def, 1) - 1; var id = new StageId(0, 0); s.StartStage(id).Battle.RunAuto(); yield return Tour.Go("result", s.FinishBattle(), 2.2f); yield return Tour.Shot("skins_result");
            foreach (var x in g.TeamOf(Mode.Campaign)) s.WearSkin(x.Id, 1); s.StartStage(id); yield return Tour.Go("battle", null, 3); yield return Tour.Shot("skins_battle"); s.AbandonBattle();
        }

        // Every skin once on the live stage: a drawing that is missing or broken shows up here.
        static IEnumerator AllSkins()
        {
            var s = Rich(); Game.UseForTour(s); var g = s.State; int n = 0; foreach (var d in Fighters.Champions) { g.Champions.Add(new Champion { Uid = 9200 + n++, Id = d.Id, Rank = 5, Level = 40 }); g.Bought[d.Id] = 3; } n = 0;
            yield return Tour.Go("champs", "3", 0.5f);
            foreach (var c in g.Champions.Where(x => x.Uid >= 9200).ToList()) for (int i = 1; i <= Skins.Count; i++) { s.WearSkin(c.Id, i); yield return Tour.Go("champs", c.Uid, 0.15f); if (n++ % 5 == 0) yield return Tour.Shot("wear_" + c.Id + "_" + i); }
            Debug.Log("XH_SKINS shown=" + n);
        }

        static IEnumerator Results()
        {
            var s = Rich(); Game.UseForTour(s);
            foreach (bool win in new[] { true, false })
            {
                var id = win ? new StageId(1, 2, Difficulty.Heroic) : new StageId(9, 4);
                if (!win) for (int i = 1; i < 4; i++) s.SetTeam(Mode.Campaign, i, 0);
                s.StartStage(id).Battle.RunAuto();
                yield return Tour.Go("result", s.FinishBattle(), 2.4f);
                yield return Tour.Shot(win ? "result_win" : "result_loss");
            }
        }
    }
}
