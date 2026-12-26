using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Battle
{
    // Plays the start of the game through its real buttons and checks saving, loading, losing and leaving.
    static class PlayTest
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { Tour.Add("playthrough", Run); Tour.Add("auto_toggle", Watch); }

        static void Check(bool ok, string what) { if (ok) Debug.Log("XH_PLAY ok " + what); else Debug.LogError("XH_PLAY FAIL " + what); }
        static string Disk => File.ReadAllText(Path.Combine(Tour.Folder, "save.json"));
        static bool Saved => Disk == Game.Session.ToJson();
        static GameState G => Game.Session.State;

        static Button Find(string text) => Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude)
            .Where(b => b.interactable && b.GetComponentsInChildren<Text>().Any(t => t.text.StartsWith(text))).OrderByDescending(b => b.GetComponentsInParent<Transform>().Any(t => t == Router.Modals)).ThenBy(b => b.GetComponentInChildren<Text>().text.Length).FirstOrDefault();

        static IEnumerator Click(string text, float wait = 0.4f)
        {
            while (Router.Busy) yield return null;
            var b = Find(text); Check(b != null, "button '" + text + "' on " + Router.CurrentName);
            if (b == null) yield break;
            b.onClick.Invoke(); yield return null;
            while (Router.Busy) yield return null;
            yield return new WaitForSecondsRealtime(wait);
        }

        static IEnumerator Until(string page, float limit)
        {
            float t = Time.unscaledTime;
            while ((Router.CurrentName != page || Router.Busy) && Time.unscaledTime - t < limit) yield return null;
            Check(Router.CurrentName == page, "reached " + page + " after " + (Time.unscaledTime - t).ToString("0") + "s"); yield return new WaitForSecondsRealtime(1.4f);
        }

        static IEnumerator Run()
        {
            Game.TestFolder = Tour.Folder; Game.Forget(); Settings.Speed = 3; BattlePage.AutoPlay = true;
            yield return Tour.Go("menu"); Check(!Game.HasSave && Find(T("Continue|Devam Et")) == null, "fresh start has no Continue");
            yield return Click(T("New Game|Yeni Oyun")); Check(Router.CurrentName == "map" && Game.HasSave, "new game opens the map and is saved");
            yield return Click(T("Battle|Savaş"), 0); yield return Until("result", 60); yield return Tour.Shot("play_1_result"); Check(G.IsCleared(new StageId(0, 0)) && Saved, "1-1 cleared and on disk");
            yield return Click(T("Next|Sonraki"), 0); yield return Until("result", 60); Check(G.IsCleared(new StageId(0, 1)), "1-2 cleared");
            yield return Click(T("Back|Geri dön")); yield return Click(T("Quests|Görevler")); int quest = G.MainQuest; yield return Click(T("Claim|Ödülü al")); yield return Tour.Shot("play_2_reward"); if (Router.ModalOpen) UI.CloseModal(); yield return null;
            Check(G.MainQuest == quest + 1 && Saved, "main quest claimed and saved");
            // Summon, train, equip
            int had = G.Champions.Count; yield return Click(T("Summon|Çağrı")); yield return Click(T("Summon 1|1 çağır"), 2.5f); yield return Tour.Shot("play_3_summon"); Check(G.Champions.Count == had + 1 && Saved, "summoned a champion and saved"); UI.CloseModal(); yield return null;
            yield return Click(T("Champions|Şampiyonlar")); yield return Click(T("Gear|Ekipman")); yield return Click(T("Equip best|En iyisini kuşan")); Check(Saved, "gear saved"); yield return Tour.Shot("play_4_gear");
            bool CanTrain() => Router.Modals.GetComponentsInChildren<Button>().Any(b => b.interactable && b.GetComponentInChildren<Text>()?.text == T("Train|Eğit"));
            yield return Click(T("Train|Eğit")); Check(CanTrain() == G.Champions.Count > 4, "training suggests nobody of the last four"); while (Router.ModalOpen) { UI.CloseModal(); yield return null; }
            yield return Click(T("Summon|Çağrı")); yield return Click(T("Summon 1|1 çağır"), 2.5f); UI.CloseModal(); yield return null; yield return Click(T("Champions|Şampiyonlar"));
            yield return Click(T("Train|Eğit")); int before = G.Champions.Count; Check(before >= 5 && CanTrain(), "training suggests a spare champion"); yield return Click(T("Train|Eğit")); Check(G.Champions.Count < before && G.Champions.Count >= 4 && Saved, "training uses champions and saves"); while (Router.ModalOpen) { UI.CloseModal(); yield return null; }
            yield return Click(T("Campaign|Sefer")); yield return Click(T("Choose team: 1|Takım seç: 1")); yield return Click(T("Auto best|Oto en iyi")); Check(G.InUse(GameState.AutoTeamOf(Mode.Campaign)) && G.TeamOf(Mode.Campaign).Count == Mathf.Min(4, G.Champions.Select(c => c.Id).Distinct().Count()) && Saved, "best team fills every place it can"); yield return Tour.Shot("play_5_team");
            // Leave a fight half way
            yield return Click(T("Battle|Savaş"), 2); Check(Router.CurrentName == "battle", "fight starts with the chosen team");
            Object.FindAnyObjectByType<BattlePage>().Back(); yield return null; Check(Router.ModalOpen, "Escape opens the pause window"); yield return null; Check(Time.timeScale == 0, "the fight stands still"); yield return Tour.Shot("play_6_pause");
            yield return Click(T("Leave the battle|Savaştan çekil")); Check(Router.CurrentName == "map" && Game.Session.Battle == null && Saved, "left the fight, back on the map");
            // Lose against a far too strong boss
            for (int i = 0; i < 49; i++) G.Stars[0][i] = 1;
            Game.Fight(new StageId(9, 4)); yield return Until("result", 60); yield return Tour.Shot("play_7_loss"); Check(!G.IsCleared(new StageId(9, 4)) && G.Resolve > 0 && Saved, "defeat gives Resolve and is saved");
            yield return Click(T("Try again|Yeniden dene"), 1.5f); Check(Router.CurrentName == "battle", "retry starts the fight"); Game.LeaveBattle(); yield return Until("map", 5);
            // The same game comes back, also from the backup when the save is damaged
            string all = Game.Session.ToJson(); Game.Forget(); yield return Tour.Go("menu"); yield return Tour.Shot("play_8_menu"); yield return Click(T("Continue|Devam Et")); Check(Router.CurrentName == "map" && Game.Session.ToJson() == all, "Continue brings back the same game");
            File.WriteAllText(Path.Combine(Tour.Folder, "save.json"), all.Substring(0, all.Length / 2)); int count = G.Champions.Count; Game.Forget(); Check(G.Champions.Count == count && G.IsCleared(new StageId(0, 1)), "damaged save falls back to the backup");
            BattlePage.AutoPlay = false; Settings.Speed = 1; Game.TestFolder = null;
        }

        // Without auto the fight waits; the button hands the team over and takes it back.
        static IEnumerator Watch()
        {
            Game.TestFolder = Tour.Folder; Game.Forget(); BattlePage.AutoPlay = false; Settings.AutoBattle = false; Settings.Speed = 2;
            yield return Tour.Go("menu"); yield return Click(T("New Game|Yeni Oyun")); yield return Click(T("Battle|Savaş"), 0); yield return new WaitForSecondsRealtime(5);
            var sim = Game.Session.Battle; int turns = sim.Stats.SkillsUsed; yield return new WaitForSecondsRealtime(2); Check(!sim.Over && sim.Stats.SkillsUsed == turns && sim.Phase == BattlePhase.Choice, "without auto the fight waits for the player"); yield return Tour.Shot("auto_1_waiting");
            var hud = Object.FindAnyObjectByType<Hud>(); hud.Chosen(0); float t = Time.unscaledTime; while (!sim.Over && sim.Stats.SkillsUsed == turns && Time.unscaledTime - t < 5) yield return null; Check(sim.Stats.SkillsUsed == turns + 1, "pressing the chosen power again uses it");
            yield return new WaitForSecondsRealtime(3); turns = sim.Stats.SkillsUsed;
            yield return Click(T("Auto: Off|Oto: Kapalı"), 0); Check(Settings.AutoBattle, "the button turns auto on"); t = Time.unscaledTime; while (!sim.Over && sim.Stats.SkillsUsed <= turns && Time.unscaledTime - t < 15) yield return null; Check(sim.Stats.SkillsUsed > turns || sim.Over, "the team fights alone");
            if (!sim.Over) { yield return Click(T("Auto: On|Oto: Açık"), 0); Check(!Settings.AutoBattle, "the button turns auto off"); yield return new WaitForSecondsRealtime(4); if (!sim.Over) { turns = sim.Stats.SkillsUsed; yield return new WaitForSecondsRealtime(2); Check(sim.Stats.SkillsUsed == turns, "off means the player decides again"); yield return Click(T("Auto: Off|Oto: Kapalı"), 0); } }
            yield return Until("result", 60); Check(G.IsCleared(new StageId(0, 0)) && Saved, "auto wins 1-1 and the win is saved"); Settings.AutoBattle = false; Settings.Speed = 1; Game.TestFolder = null;
        }
    }
}
