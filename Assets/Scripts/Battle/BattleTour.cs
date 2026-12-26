using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using XHeroS.App;
using XHeroS.Core;
using Object = UnityEngine.Object;

namespace XHeroS.Battle
{
    // Self-check fights: real battles played by the machine, with a picture of every interesting moment.
    static class BattleTour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Tour.Add("fight_first", () => Run("first", GameSession.NewGame(5), new StageId(0, 0), 40));
            Tour.Add("fight_group", () => Run("group", Make(30, 4, "paladin", "elf", "dancer", "priest"), new StageId(5, 1), 45));
            Tour.Add("fight_boss", () => Run("boss", Make(40, 4, "alper", "witch", "archer", "seer"), new StageId(4, 4), 60));
            Tour.Add("fight_lair", () => Run("lair", Make(50, 5, "trivorax", "isveth", "zephyrax", "craghide"), StageId.Lair(1, 4), 60));
            Tour.Add("fight_arena", () => Run("arena", Make(34, 4, "harper", "briar", "captain", "maestro"), StageId.Arena(1), 45));
            Tour.Add("fight_rebirth", Rebirth);
            Tour.Add("fight_choose", Choose);
            Tour.Add("poster", Poster);
            Tour.Add("film", Film);
            Tour.Add("moves", Moves);
            for (int i = 0; i < 10; i++) { int d = i; Tour.Add("gallery_" + (d + 1), () => Gallery(d)); }
        }

        // A game with exactly this team everywhere and every stage open.
        public static GameSession Make(int level, int rank, params string[] team)
        {
            var s = GameSession.NewGame(7); var g = s.State; g.Level = 40; g.ArenaPoints = 400; g.TowerBest = 6; g.Champions.Clear(); foreach (var t in g.Teams) Array.Clear(t, 0, 4);
            for (int d = 0; d < 1; d++) for (int i = 0; i < 50; i++) g.Stars[d][i] = 3;
            for (int i = 0; i < Lairs.Count; i++) g.LairBest[i] = 9;
            for (int i = 0; i < team.Length; i++) { var c = new Champion { Uid = g.NextUid++, Id = team[i], Level = level, Rank = rank, Ups = 1 }; g.Champions.Add(c); foreach (var t in g.Teams) t[i] = c.Uid; }
            return s;
        }

        static IEnumerator Run(string name, GameSession s, StageId id, float limit)
        {
            Game.UseForTour(s); var start = s.StartStage(id);
            if (!start.Ok) { Debug.LogError("XH_TOUR_START " + start.Reason); yield break; }
            var queue = new Queue<string>(); var seen = new HashSet<string>();
            BattlePage.AutoPlay = true; BattlePage.OnMoment = m => { if (seen.Add(m)) queue.Enqueue(m); };
            yield return Tour.Go("battle", null, 1.6f); yield return Tour.Shot(name + "_0_start");
            float began = Time.unscaledTime, next = 2.5f; int n = 1, skip = 0; var frames = new List<float>();
            while (Router.CurrentName == "battle" && !Router.Busy && Time.unscaledTime - began < limit)
            {
                if (skip-- <= 0) frames.Add(Time.unscaledDeltaTime); // a picture stalls the game, its frames do not count
                bool due = Time.unscaledTime - began > next && n < 6; if (queue.Count > 0 || due) skip = 4;
                if (queue.Count > 0) { string m = queue.Dequeue(); if (m == "best" || m == "victory") yield return new WaitForSecondsRealtime(0.45f); yield return Tour.Shot(name + "_" + m); }
                else if (due) { next += 3.1f; yield return Tour.Shot(name + "_t" + n++); }
                yield return null;
            }
            frames.Sort(); int c = Mathf.Max(1, frames.Count);
            Debug.Log("XH_FIGHT " + name + " " + (Time.unscaledTime - began).ToString("0") + "s phase=" + start.Battle.Phase + " turns=" + start.Battle.Stats.AllyTurns + "+" + start.Battle.Stats.EnemyTurns + " fps=" + (c / Mathf.Max(frames.Sum(), 0.001f)).ToString("0") + " slowest1%=" + (frames.Count > 0 ? 1 / frames[frames.Count - 1 - frames.Count / 100] : 0).ToString("0"));
            BattlePage.OnMoment = null; BattlePage.AutoPlay = false;
            while (Router.Busy) yield return null;
            if (Router.CurrentName == "battle" && name != "rebirth") s.AbandonBattle();
        }

        // An arena fight in which the other side raises its dead: it must go on to the end.
        static IEnumerator Rebirth()
        {
            var s = Make(34, 4, "harper", "briar", "captain", "maestro"); int speed = Settings.Speed;
            for (ulong seed = 1; seed < 4000; seed++) { s.State.ArenaSeeds[1] = seed; if (Arena.Team(seed, s.State.ArenaPoints, 1).Any(c => c.Def.Id == "priest") && RisesAndFalls(GameSession.FromJson(s.ToJson()))) break; if (seed == 3999) Debug.LogError("XH_NO_REBIRTH"); }
            Settings.Speed = 3; yield return Run("rebirth", s, StageId.Arena(1), 45); Settings.Speed = speed;
            if (s.Battle != null) Debug.LogError("XH_FIGHT_STUCK");
        }

        // Plays the fight without pictures: does an enemy die, stand up, take a turn and die again?
        static bool RisesAndFalls(GameSession s)
        {
            var b = s.StartStage(StageId.Arena(1)).Battle; var events = b.Start().ToList(); while (!b.Over) { b.Suggest(out int skill, out int at); events.AddRange(b.Use(skill, at).Events); }
            int up = events.FindIndex(e => e is UnitRevived r && r.UnitId >= 10); if (up < 0) return false; int id = ((UnitRevived)events[up]).UnitId;
            return events.Skip(up).Any(e => e is TurnStarted t && t.UnitId == id) && events.Skip(up).Any(e => e is UnitDied d && d.UnitId == id);
        }

        // The title scene without the menu, for the banner of the README.
        static IEnumerator Poster()
        {
            yield return Tour.Go("menu", null, 1.2f); var canvas = Router.Modals.root.GetComponentInChildren<Canvas>(); canvas.enabled = false;
            yield return null; yield return Tour.Shot("poster"); canvas.enabled = true;
        }

        // Eight seconds of a real fight as single frames, 12 a second, for the moving picture in the README. Pictures are written afterwards, so the fight keeps its speed.
        static IEnumerator Film()
        {
            var s = Make(38, 4, "alper", "witch", "archer", "seer"); Game.UseForTour(s); s.StartStage(new StageId(4, 4)); BattlePage.AutoPlay = true;
            yield return Tour.Go("battle", null, 3); var frames = new List<Texture2D>(); float from = Time.realtimeSinceStartup;
            while (frames.Count < 96 && Router.CurrentName == "battle" && !Router.Busy)
            {
                yield return new WaitForEndOfFrame();
                if (Time.realtimeSinceStartup - from >= frames.Count / 12f) frames.Add(ScreenCapture.CaptureScreenshotAsTexture());
            }
            Debug.Log("XH_FILM " + frames.Count + " pictures in " + (Time.realtimeSinceStartup - from).ToString("0.0") + "s"); BattlePage.AutoPlay = false; s.AbandonBattle();
            for (int i = 0; i < frames.Count; i++) { System.IO.File.WriteAllBytes(System.IO.Path.Combine(Tour.Folder, "film_" + i.ToString("000") + ".png"), frames[i].EncodeToPNG()); Object.Destroy(frames[i]); }
        }

        // The moment the player has to decide.
        static IEnumerator Choose()
        {
            var s = Make(30, 4, "alper", "priest", "archer", "warden"); Game.UseForTour(s); s.StartStage(new StageId(1, 2));
            yield return Tour.Go("battle", null, 4.5f); yield return Tour.Shot("choose_1");
            var hud = Object.FindAnyObjectByType<Hud>(); foreach (var a in hud.GetComponentsInChildren<TipArea>()) if (a.transform.parent.name == "Bar" && a.transform.GetSiblingIndex() == 3) a.On(true);
            yield return new WaitForSecondsRealtime(0.3f); yield return Tour.Shot("choose_2_tip"); s.AbandonBattle();
        }

        static readonly string[] Clips = { "idle", "windup", "hit", "cast", "hurt", "move", "die", "enter" };

        // Every action of every figure and every effect, frozen, on a plain stage.
        static IEnumerator Moves()
        {
            yield return Tour.Go("menu", null, 0.6f);
            Showcase.Hide();
            var stage = Stage.Create("bg_5", Element.Light); var canvas = Router.Modals.root.GetComponentInChildren<Canvas>(); canvas.enabled = false;
            var all = Fighters.Champions.Concat(Fighters.Bosses.Where(b => !Fighters.Champions.Any(c => c.Figure == "Enemies/" + b.Id))).ToList();
            foreach (var d in all) yield return Sheet(stage, "moves_" + d.Id, d, d.Figure.Contains("boss") ? 0.3f : 0.36f);
            for (int k = 0; k < 2; k++)
            {
                for (int i = 0; i < 8; i++) if (k == 0) stage.Fx.Impact((Element)i, new Vector2(-8.3f + i * 2.37f, 1), 0.8f); else stage.Fx.Burst((Element)i, -8.3f + i * 2.37f, 5);
                yield return new WaitForSeconds(0.12f); yield return Tour.Shot("moves_fx_" + k + "_a"); yield return new WaitForSeconds(0.1f); yield return Tour.Shot("moves_fx_" + k + "_b"); yield return new WaitForSeconds(1);
            }
            Object.DestroyImmediate(stage.gameObject); canvas.enabled = true;
        }

        static IEnumerator Sheet(Stage stage, string name, FighterDef d, float scale)
        {
            var made = new List<Puppet>(); var c = Palette.Of(d.Element);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 8; x++)
                {
                    var p = Puppet.Create(d.Figure, stage.transform, y == 0 ? 1 : -1, c, c); p.transform.localScale = Vector3.one * scale; p.transform.position = new Vector3(-9.6f + (x + 0.5f) * 2.4f, 0.9f - y * 4.6f); p.Freeze(Clips[x], y == 0 ? 0.35f : 0.9f); made.Add(p);
                }
            yield return null; yield return Tour.Shot(name);
            foreach (var p in made) Object.Destroy(p.gameObject);
            yield return null;
        }

        // One still per dungeon with its boss, to check size and place of every figure.
        static IEnumerator Gallery(int d)
        {
            var s = Make(50, 5, "paladin", "elf", "dancer", "priest"); Game.UseForTour(s); s.StartStage(new StageId(d, 4));
            yield return Tour.Go("battle", null, 4.2f); yield return Tour.Shot("gallery_" + (d + 1).ToString("00")); s.AbandonBattle();
        }
    }
}
