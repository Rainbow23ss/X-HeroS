using System;
using System.IO;
using UnityEngine;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.App
{
    // The running game and its save file.
    // Page flow: a menu page calls Session.StartStage, then Router.Go("battle").
    // The battle page plays Session.Battle, then calls Game.FinishBattle or Game.LeaveBattle.
    public static class Game
    {
        static GameSession session;

        public static GameSession Session => session ?? (session = Load() ?? GameSession.NewGame(NewSeed()));
        public static bool HasSave => !Quiet && (File.Exists(SavePath) || File.Exists(BackupPath));

        // The play-through check saves into its own folder, never over the player's game.
        public static string TestFolder;
        static bool Quiet => Tour.Active && TestFolder == null;
        static string SavePath => Path.Combine(TestFolder ?? Application.persistentDataPath, "save.json");
        public static void Forget() { if (TestFolder != null) session = null; }
        static string BackupPath => SavePath + ".bak";

        public static void NewGame()
        {
            session = GameSession.NewGame(NewSeed());
            Save();
        }

        // Replaces the running game without touching the save file. Only the self-check tour uses it.
        public static void UseForTour(GameSession s) { if (Tour.Active) session = s; }

        public static void Save()
        {
            if (session == null || Quiet) return;
            try
            {
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, session.ToJson());
                if (File.Exists(SavePath)) File.Replace(temp, SavePath, BackupPath);
                else File.Move(temp, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError("XH_SAVE_FAILED " + e.Message);
                UI.Toast(T("The game could not be saved: |Oyun kaydedilemedi: ") + e.Message, Palette.Bad);
            }
        }

        // The page a mode belongs to.
        public static string PageOf(StageId id) => id.IsCampaign ? "map" : "modes";

        // Starts a stage with its team, or says why not.
        public static void Fight(StageId id)
        {
            var r = Session.StartStage(id);
            if (r.Ok) { Router.Go("battle"); return; }
            Sound.Play("ui_error"); UI.Toast(r.Reason, Palette.Bad);
        }

        public static void FinishBattle()
        {
            var result = Session.FinishBattle();
            Save();
            Router.Go("result", result);
        }

        public static void LeaveBattle()
        {
            var id = Session.BattleStage;
            Session.AbandonBattle();
            Save();
            Router.Go(PageOf(id), id);
        }

        static GameSession Load()
        {
            if (Quiet) return null;
            return Read(SavePath) ?? Read(BackupPath);
        }

        static GameSession Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var s = GameSession.FromJson(File.ReadAllText(path));
                if (s != null) return s;
                Debug.LogWarning("XH_SAVE_DAMAGED " + path);
            }
            catch (Exception e) { Debug.LogWarning("XH_SAVE_UNREADABLE " + path + " " + e.Message); }
            // Kept aside, so a new game can never overwrite the only copy.
            try { File.Copy(path, path + ".damaged", true); } catch (IOException) { }
            return null;
        }

        static ulong NewSeed() => (ulong)DateTime.UtcNow.Ticks;
    }

    // One figure that stands behind a menu page. X in world units (the screen is about -9.6..9.6).
    public struct Stand
    {
        public FighterDef Who; public Element Element; public float X, Scale, Lower; public bool FacesLeft; public int Skin;
        public Stand(FighterDef who, float x, float scale = 1, float lower = 1.1f, bool facesLeft = false, int skin = 0) { Skin = skin; Who = who; Element = who.Element; X = x; Scale = scale; Lower = lower; FacesLeft = facesLeft; }
    }

    // The place and the figures behind a see-through menu page. Battle supplies them, Meta uses them.
    public static class Showcase
    {
        public static Action<string, Element, Stand[]> OnShow;
        public static Action OnHide;

        public static void Show(string background, Element mood, params Stand[] who) => OnShow?.Invoke(background, mood, who);
        public static void Hide() => OnHide?.Invoke();
    }
}
