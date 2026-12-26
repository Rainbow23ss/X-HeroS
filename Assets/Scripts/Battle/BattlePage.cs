using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Battle
{
    // Plays one BattleSim: asks for the orders of the team and turns the events into animation. No rules live here.
    public class BattlePage : Page
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<BattlePage>("battle");

        // The self-check tour lets the machine play and listens for moments worth a picture.
        public static bool AutoPlay;
        public static Action<string> OnMoment;

        BattleSim sim;
        Stage stage;
        Hud hud;
        readonly List<UnitView> units = new List<UnitView>();
        readonly List<int> order = new List<int>();
        BattleSnapshot last;
        float stopUntil;
        int picked, target = -1, acting = -1;
        bool choosing, teach;
        IReadOnlyList<int> can = new int[0];
        (int skill, int target)? choice;

        static bool Auto => AutoPlay || Settings.AutoBattle;
        Fx Fx => stage.Fx;
        UnitView Find(int id) => units.Find(u => u.Id == id);
        IEnumerable<UnitView> Foes => units.Where(u => !u.Data.Ally && !u.Dead);

        public override void Open(object arg)
        {
            sim = Game.Session.Battle;
            if (sim == null) { StartCoroutine(NoBattle()); return; }
            var id = Game.Session.BattleStage;
            teach = Game.Session.State.Counter("win") < 3;
            stage = Stage.Create(Dungeons.BackgroundOf(id), id.IsCampaign ? Dungeons.Get(id.Dungeon).Element : id.Mode == Mode.Lair ? Lairs.Get(id.Dungeon).Element : Element.Light);
            Sound.Music(id.IsBoss || id.Mode == Mode.Lair ? "boss" : id.IsTower ? "tower" : id.Dungeon % 2 == 0 ? "battle_a" : "battle_b");
            hud = Hud.Create(Root, (id.IsCampaign ? id.Label + "  " : "") + Dungeons.NameOf(id), Pause, ToggleSpeed, SpeedText, ToggleAuto);
            hud.Auto(Settings.AutoBattle); hud.Chosen = Press;
            StartCoroutine(Fight(Dungeons.NameOf(id), id.IsCampaign ? Dungeons.StoryOf(id) : null));
        }

        IEnumerator NoBattle() { while (Router.Busy) yield return null; Router.Go("map"); }

        void OnDestroy() { Time.timeScale = 1; if (stage != null) DestroyImmediate(stage.gameObject); }

        public override bool Back() { Pause(); return true; }
        void Pause() { if (sim != null && !sim.Over) Settings.Open(T("Leave the battle|Savaştan çekil"), Game.LeaveBattle); }
        string SpeedText => "×" + Settings.Speed;
        string ToggleSpeed() { Settings.Speed = Settings.Speed % 3 + 1; return SpeedText; }
        void ToggleAuto() { Settings.AutoBattle = !Settings.AutoBattle; }
        void Stop(float seconds) => stopUntil = Time.unscaledTime + seconds / Settings.Speed;

        void Update()
        {
            if (sim == null) return;
            if (!Router.ModalOpen)
            {
                if (Input.GetKeyDown(KeyCode.T)) { Sound.Play("ui_click"); ToggleAuto(); }
                if (Input.GetKeyDown(KeyCode.Space)) { Sound.Play("ui_click"); hud.Speed(ToggleSpeed()); }
                for (int i = 0; i < 3; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) Press(i);
                if (choosing && can.Count > 1 && Input.GetKeyDown(KeyCode.Tab)) { target = can[(can.ToList().IndexOf(target) + 1) % can.Count]; Sound.Play("ui_hover"); Mark(); }
                if (choosing && Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()) { var u = Under(); if (u != null) Tap(u); }
            }
            hud.Auto(Settings.AutoBattle); // the settings window can change it too
            Time.timeScale = Router.ModalOpen ? 0 : Time.unscaledTime < stopUntil ? 0.03f : Settings.Speed * 1.15f;
            foreach (var u in units)
                if (u.Plate != null && !u.Data.Boss)
                {
                    var top = Stage.Flat(new Vector3(u.Home.x, Stage.Ground + u.Puppet.Height * 0.89f + 0.12f, u.Depth)); u.Plate.Rect.anchoredPosition = new Vector2(top.x * 100 - 14, Mathf.Min(360, top.y * 100));
                }
            if (acting >= 0) { var u = Find(acting); if (u != null && !u.Dead && !u.Away) Fx.Ring(new Vector3(u.Home.x, 0, u.Depth), u.Data.Ally ? Palette.Accent : Palette.Bad, 2.3f * Mathf.Max(1, u.Puppet.Height / 4)); }
            if (choosing) foreach (int id in can) { var u = Find(id); if (u != null) Fx.Ring(new Vector3(u.Home.x, 0, u.Depth), id == target ? u.Data.Ally ? Palette.Good : Palette.Bad : Palette.Alpha(Palette.Bone, 0.35f), (id == target ? 2.5f : 1.9f) * Mathf.Max(1, u.Puppet.Height / 4)); }
        }

        UnitView Under()
        {
            var p = Stage.Under(Input.mousePosition); UnitView best = null; float far = 9;
            foreach (var u in units)
            {
                if (u.Dead && !can.Contains(u.Id)) continue;
                var feet = Stage.Flat(new Vector3(u.Home.x, Stage.Ground, u.Depth)); float h = u.Puppet.Height, d = Mathf.Abs(p.x - feet.x);
                if (d < h * 0.3f && p.y > feet.y - 0.3f && p.y < feet.y + h && d < far) { far = d; best = u; }
            }
            return best;
        }

        // ---------------------------------------------------------------- the player's orders

        // First press shows whom the power can reach; a second one, or a tap on a fighter, sends it.
        void Press(int skill)
        {
            if (!choosing) return;
            var u = last.Get(last.Acting); if (skill >= u.Skills.Count) return;
            if (!u.Skills[skill].Usable) { Sound.Play("ui_error"); hud.Tip(u.Skills[skill].Reason); return; }
            if (!u.Skills[skill].Skill.NeedsTarget || picked == skill) { choice = (skill, target); return; }
            Sound.Play("ui_click"); Pick(skill);
        }

        void Pick(int skill)
        {
            picked = skill; can = sim.Targets(skill); var s = last.Get(last.Acting).Skills[skill].Skill;
            if (!can.Contains(target)) target = can.Count == 0 ? -1 : s.Aim == Aim.Enemy ? can.OrderByDescending(i => Elements.Multiplier(Find(last.Acting).Element, Find(i).Element)).ThenBy(i => Find(i).Hp).First() : can.OrderBy(i => (float)Find(i).Hp / Find(i).Data.MaxHp).First();
            Mark();
        }

        void Mark()
        {
            hud.Turn(last.Get(last.Acting), picked); var e = Find(last.Acting).Element;
            foreach (var u in units)
            {
                if (u.Plate == null) continue;
                double m = Elements.Multiplier(e, u.Element); u.Plate.Selected(choosing && u.Id == target);
                u.Plate.Fit(!choosing || u.Data.Ally || u.Dead ? "" : m > 1.05 ? T("Strong|Güçlü") : m < 0.95 ? T("Resisted|Dirençli") : "", m > 1 ? Palette.Good : Palette.Bad);
            }
            hud.Tip(!teach ? "" : last.Get(last.Acting).Skills[picked].Skill.NeedsTarget ? T("Tap a target. Green text means your element is strong.|Hedefe dokun. Yeşil yazı elementinin güçlü olduğunu gösterir.") : "");
        }

        void Tap(UnitView u)
        {
            if (!choosing) return;
            if (can.Contains(u.Id)) { target = u.Id; choice = (picked, target); }
            else if (!u.Data.Ally) { Sound.Play("ui_error"); hud.Tip(T("Beat the taunting enemy first.|Önce kışkırtan düşmanı yen.")); }
        }

        void Hover(UnitView u, bool on)
        {
            if (!on) { hud.Tooltip(null, null); return; }
            string text = Names.Of(u.Element) + ", " + Names.Of(u.Data.Def.Role) + T(". Weak to: |. Zayıf olduğu element: ") + string.Join(", ", Elements.WeakTo(u.Element).Select(Names.Of)) + ".";
            foreach (var s in u.Statuses) { var d = Statuses.Get(s.Id); text += "\n" + d.Name + (s.Stacks > 1 ? " ×" + s.Stacks : "") + " (" + s.Duration + T(" turns): | tur): ") + d.Description; }
            hud.Tooltip(u.Data.Name + "  " + Names.Big(u.Hp) + " / " + Names.Big(u.Data.MaxHp) + T(" health| can"), text);
        }

        // ---------------------------------------------------------------- flow

        IEnumerator Fight(string title, string story)
        {
            var events = sim.Start(); last = sim.Snapshot();
            var team = last.Units.Where(u => u.Ally).ToList();
            foreach (var u in team) Add(u);
            Place(true); foreach (var v in units) { v.Puppet.transform.position = v.Home; v.Puppet.Depth = v.Depth; }
            while (Router.Busy) yield return null;
            hud.Banner(title, story, Palette.Accent, 1.6f);
            yield return new WaitForSeconds(0.7f);
            yield return Play(events);
            while (!sim.Over)
            {
                Sync();
                yield return Ask();
                var (skill, at) = choice.Value; choice = null; var r = sim.Use(skill, at);
                if (!r.Ok) { Sound.Play("ui_error"); hud.Tip(r.Reason); continue; }
                last = sim.Snapshot(); yield return Play(r.Events);
            }
            Sync();
            yield return Finish();
        }

        IEnumerator Ask()
        {
            choice = null; acting = sim.Acting; sim.Suggest(out int skill, out int at);
            if (Auto) { hud.Turn(last.Get(acting), skill, false); yield return new WaitForSeconds(0.15f); choice = (skill, at); yield break; }
            Sound.Play("turn_ready", 0.6f); choosing = true; Pick(0);
            while (choice == null)
            {
                if (Auto) { sim.Suggest(out skill, out at); choice = (skill, at); }
                yield return null;
            }
            choosing = false; can = new int[0]; picked = choice.Value.skill; Mark(); hud.Turn(last.Get(acting), picked, false); hud.Tip("");
        }

        void Sync()
        {
            last = sim.Snapshot();
            foreach (var s in last.Units)
            {
                var v = Find(s.Id); if (v == null || v.Plate == null) continue;
                v.Data = s; v.Hp = s.Hp; v.Shield = s.Shield; v.Element = s.Element; v.Statuses = s.Statuses.ToList(); v.Plate.Health(s.Hp, s.Shield); v.Plate.Gauge(s.Id == last.Acting ? 100 : s.Gauge); v.Plate.Statuses(v.Statuses);
            }
            order.Clear(); order.AddRange(last.TurnOrder); ShowOrder(); hud.Wave(last.Wave, last.WaveCount);
        }

        void ShowOrder() => hud.Order(order.Select(Find).Where(v => v != null && !v.Dead).Select(v => v.Data).ToList());

        IEnumerator Finish()
        {
            hud.Turn(null, 0); acting = -1; bool won = sim.Phase == BattlePhase.Victory;
            Sound.Music(won ? "map" : "tower"); Sound.Play(won ? "victory" : "defeat");
            foreach (var v in units) if (!v.Dead && (v.Data.Ally == won)) { if (v.Puppet.Has("victory")) v.Puppet.Play("victory", 0.15f); else v.Puppet.Once("cast", 0.15f); }
            hud.Banner(won ? T("VICTORY|ZAFER") : T("DEFEAT|YENİLGİ"), won ? null : T("The team fell. Resolve grows and makes the next try easier.|Takım düştü. Azim artar, sonraki deneme kolaylaşır."), won ? Palette.Accent : Palette.Bad, 1.9f);
            OnMoment?.Invoke(won ? "victory" : "defeat");
            yield return new WaitForSeconds(1.7f);
            Game.FinishBattle();
        }

        // ---------------------------------------------------------------- places

        // Where a fighter stands as the camera sees it, and how deep in the scene.
        static readonly Vector2[] Spots = { new Vector2(2.7f, 0.1f), new Vector2(4.35f, 3.9f), new Vector2(5.75f, -0.3f), new Vector2(7.35f, 3.7f) };

        void Add(UnitSnapshot s)
        {
            bool ownBoss = !s.Boss && s.Def.Figure.StartsWith("Enemies/boss");
            var v = new UnitView { Data = s, Hp = s.MaxHp, Element = s.Element, Scale = s.Boss ? 0.74f : (s.Elite ? 0.58f : 0.52f) * (ownBoss ? 0.93f : 1) };
            Embody(v); units.Add(v);
        }

        // The figure on the stage and its health bar.
        void Embody(UnitView v)
        {
            var s = v.Data; var c = Palette.Of(s.Element);
            v.Puppet = Puppet.Create(s.Def.Figure, stage.transform, v.Face, c, Color.Lerp(c, Palette.Bone, 0.2f), s.Skin); v.Puppet.transform.localScale = Vector3.one * v.Scale; Fx.Warm(s.Element);
            v.Plate = Plate.Create(s.Boss ? hud.Top : hud.World, s, () => Tap(v), on => Hover(v, on)); v.Plate.transform.SetAsFirstSibling(); v.Plate.Health(v.Hp, 0, true); v.Plate.Gauge(0, true);
        }

        void Place(bool ally)
        {
            var l = units.Where(u => u.Data.Ally == ally && (ally || !u.Dead)).ToList(); var boss = l.Find(u => u.Data.Boss); if (boss != null) l.Remove(boss);
            float side = ally ? -1 : 1;
            for (int i = 0; i < l.Count; i++)
            {
                var s = boss != null ? new[] { new Vector2(1.7f, -0.4f), new Vector2(8, 0), new Vector2(2.4f, 4.2f), new Vector2(8.2f, 4) }[i % 4] : l.Count == 1 ? new Vector2(4, 0.6f) : l.Count == 2 ? new[] { new Vector2(3.1f, 0), new Vector2(5.6f, 2.4f) }[i] : Spots[i % 4];
                l[i].Depth = s.y; l[i].Home = new Vector2(side * s.x * (1 + s.y / Stage.Distance), Stage.Ground);
            }
            if (boss != null) { boss.Depth = 1.4f; boss.Home = new Vector2(side * 5.1f, Stage.Ground); }
        }

        void Arrive(IReadOnlyList<int> ids)
        {
            foreach (int id in ids) { var s = last.Get(id); if (s != null && Find(id) == null) Add(s); }
            Place(false);
            foreach (var v in Foes)
            {
                if (!ids.Contains(v.Id)) { v.Puppet.Depth = v.Depth; StartCoroutine(Move(v, v.Home, v.Depth, 0.3f)); continue; }
                v.Puppet.Depth = v.Depth; var off = v.Puppet.Drops ? Vector2.up * 3.5f : Vector2.right * 7; v.Puppet.transform.position = v.Home + off; v.Puppet.Once("enter", 0); StartCoroutine(Land(v, off));
                if (v.Data.Boss) { Sound.Play("boss_roar"); stage.Shake(0.4f); hud.Banner(v.Data.Name, v.Data.Def.Story, Palette.Of(v.Element), 1.9f); }
            }
        }

        // The clip holds the jump itself; this only brings the figure in from outside the picture.
        IEnumerator Land(UnitView v, Vector2 off)
        {
            float air = v.Puppet.Mark("enter");
            for (float t = 0; t < air; t += Time.deltaTime) { if (v.Dead || v.Puppet == null) yield break; float u = t / air; v.Puppet.transform.position = v.Home + off * (1 - u * u); yield return null; }
            if (v.Dead || v.Puppet == null) yield break;
            v.Puppet.transform.position = v.Home; Fx.Dust(Stage.Flat(v.Puppet.Feet), v.Data.Boss ? 6 : 2.4f); if (v.Data.Boss) stage.Shake(0.35f);
        }

        IEnumerator Move(UnitView v, Vector2 to, float depth, float seconds, Func<float, float> ease = null)
        {
            Vector2 from = v.Puppet.transform.position; float d = v.Puppet.Depth;
            return Tween.Routine(seconds, t => { if (v.Puppet != null) { v.Puppet.transform.position = Vector2.LerpUnclamped(from, to, t); v.Puppet.Depth = Mathf.LerpUnclamped(d, depth, t); } }, ease ?? Ease.OutCubic, false);
        }

        IEnumerator Return(UnitView v)
        {
            v.Puppet.Play("move", 0.1f, 1.2f); yield return Move(v, v.Home, v.Depth, 0.3f);
            v.Away = false; if (!v.Dead && v.Puppet != null) v.Puppet.Rest(0.15f);
        }

        // ---------------------------------------------------------------- events to animation

        IEnumerator Play(IReadOnlyList<BattleEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                while (Router.ModalOpen) yield return null;
                if (events[i] is SkillUsed s)
                {
                    var body = new List<BattleEvent>();
                    while (i + 1 < events.Count && !(events[i + 1] is SkillUsed || events[i + 1] is TurnStarted || events[i + 1] is TurnEnded || events[i + 1] is WaveStarted || events[i + 1] is BattleEnded || events[i + 1] is StatusTicked)) body.Add(events[++i]);
                    yield return Act(s, body);
                }
                else yield return Show(events[i]);
            }
            acting = -1;
        }

        IEnumerator Act(SkillUsed s, List<BattleEvent> body)
        {
            var u = Find(s.UnitId); if (u == null) { foreach (var e in body) yield return Show(e); yield break; }
            var k = s.Skill; var c = Palette.Of(s.Element); var on = s.TargetIds.Select(Find).Where(v => v != null).ToList(); var main = Find(s.TargetId) ?? u;
            bool big = !s.Counter && k.Index > 0, best = !s.Counter && k.Index >= 2;
            if (big && (!best || u.Data.Boss)) hud.Pop(u.Hit + Vector2.up * (u.Puppet.Height * 0.62f), k.Name, u.Data.Boss ? 38 : 27, Color.Lerp(c, Color.white, 0.45f), 1.1f, 30);
            if (s.Counter) hud.Pop(u.Hit + Vector2.up * 1.2f, T("Counter|Karşılık"), 26, Palette.Bone);
            if (best) { stage.Darken(0.42f); Sound.Play("ult_charge", 0.55f); if (!u.Data.Boss) hud.CutIn(u.Data.Def, s.Element, k.Name, u.Data.Ally, u.Data.Skin); OnMoment?.Invoke("best"); }

            if (!k.Strikes)
            {
                u.Puppet.Play("windup", 0.1f); Sound.Play("windup", 0.6f);
                for (float t = 0; t < (best ? 0.5f : 0.3f); t += Time.deltaTime) { Fx.Gather(u.Puppet.Anchor("cast"), c, 1.1f); yield return null; }
                u.Puppet.Once("cast", 0.07f); Sound.Play("cast_" + Elements.Id(s.Element), 0.7f); Fx.Bless(u.Hit, c, u.Depth, 5); yield return new WaitForSeconds(0.16f);
                foreach (var e in body) yield return Show(e);
                stage.Darken(0); yield return new WaitForSeconds(0.32f); yield break;
            }

            bool many = k.Aim != Aim.Enemy, far = k.Far || u.Puppet.Rooted || s.Counter && Vector2.Distance(u.Home, main.Home) > 4.5f && !main.Away; float mark = u.Puppet.Mark("hit"), power = (many ? 0.72f : 0.8f) * (k.Hits > 1 ? 0.8f : 1) * (best ? 1.35f : big ? 1.12f : 1) * (u.Data.Boss ? 1.25f : 1);
            if (far)
            {
                u.Puppet.Play("windup", 0.08f); float draw = s.Counter ? 0.12f : best ? 0.55f : 0.3f;
                for (float t = 0; t < draw; t += Time.deltaTime) { Fx.Gather(u.Puppet.Anchor("cast"), c, 1); Fx.Orb(s.Element, u.Puppet.Anchor("cast"), (best ? 0.75f : 0.5f) * Mathf.Clamp01(t * 5), t); yield return null; }
            }
            else if (!s.Counter)
            {
                u.Away = true; float reach = (many ? 0 : main.Data.Boss ? 2.4f : 1.15f) + (u.Data.Boss ? 1.5f : 0);
                var to = many ? new Vector2(u.Face * (u.Data.Boss ? -0.2f : 0.5f), Stage.Ground) : new Vector2(main.Puppet.transform.position.x - u.Face * reach, Stage.Ground); float depth = many ? 1.2f : main.Puppet.Depth - 0.35f;
                if (best) { u.Puppet.Play("windup", 0.08f); for (float t = 0; t < 0.4f; t += Time.deltaTime) { Fx.Gather(u.Puppet.Anchor("weapon_tip"), c, 1.1f); yield return null; } }
                u.Puppet.Play("move", 0.06f, 1.3f); Fx.Dust(Stage.Flat(u.Puppet.Feet), u.Data.Boss ? 3.4f : 1.8f); yield return Move(u, to, depth, 0.26f, Ease.InOut);
                u.Puppet.Play("windup", 0.04f, 2.2f, 0.08f); yield return new WaitForSeconds(0.08f);
            }

            int hit = -1;
            foreach (var e in body)
            {
                int h = e is DamageDealt d && d.SourceId == u.Id && (d.Kind == DamageKind.Hit || d.Kind == DamageKind.Counter) ? d.HitIndex : e is AttackMissed m && m.SourceId == u.Id ? m.HitIndex : hit;
                if (h != hit)
                {
                    bool first = hit < 0; hit = h; float pace = first ? 1 : 1.5f;
                    if (!first) yield return new WaitForSeconds(0.05f);
                    bool other = h % 2 == 1 && u.Puppet.Has("slash_hit2"); string clip = other ? "slash_hit2" : "hit"; u.Puppet.Play(clip, 0.03f, pace); float wait = (other ? u.Puppet.Mark(clip) : mark) / pace;
                    if (far)
                    {
                        yield return new WaitForSeconds(wait * 0.6f); Sound.Play("cast_" + Elements.Id(s.Element), first ? 0.6f : 0.4f);
                        foreach (var v in on) if (!v.Dead) StartCoroutine(Fx.Fly(s.Element, s.Element, u.Puppet.Anchor("cast"), v.Hit, 0.2f, (best ? 0.8f : 0.55f) * (u.Data.Boss ? 1.4f : 1)));
                        yield return new WaitForSeconds(0.2f);
                    }
                    else { Sound.Play(big ? "slash_heavy" : "slash", first ? 0.7f : 0.5f); yield return new WaitForSeconds(wait); }
                    // The element breaks out under everybody at once.
                    if (big && (first || many)) foreach (var v in on) if (!v.Dead) Fx.Burst(s.Element, v.Home.x, (best ? 4.6f : 3.4f) * (v.Data.Boss ? 1.5f : 1) * (first ? 1 : 0.75f), many ? 0.03f * on.IndexOf(v) : 0, Fx.Front, v.Depth);
                    stage.Shake((best ? 0.2f : big ? 0.13f : 0.07f) * (u.Data.Boss ? 1.6f : 1)); Stop(best ? 0.07f : 0.035f);
                    foreach (var v in on) if (!v.Dead) Fx.Impact(s.Element, v.Hit, power * (v.Data.Boss ? 1.3f : 1));
                    Sound.Play("hit_" + Elements.Id(s.Element), first ? 0.8f : 0.5f);
                }
                yield return Show(e);
            }
            if (best) OnMoment?.Invoke("hit");
            stage.Darken(0); yield return new WaitForSeconds(0.16f);
            if (u.Away) StartCoroutine(Return(u)); else if (!u.Dead) u.Puppet.Rest(0.2f);
            yield return new WaitForSeconds(u.Data.Ally ? 0.24f : 0.3f);
        }

        IEnumerator Show(BattleEvent ev)
        {
            switch (ev)
            {
                case WaveStarted w:
                    foreach (var v in units.Where(x => !x.Data.Ally).ToList()) { if (!v.Dead) Remove(v); units.Remove(v); }
                    if (w.WaveCount > 1 && w.Wave > 1) { Sound.Play("wave"); hud.Banner(T("Wave |Dalga ") + w.Wave + " / " + w.WaveCount, null, Palette.Bone, 1.1f); yield return new WaitForSeconds(0.4f); }
                    hud.Wave(w.Wave, w.WaveCount); Arrive(w.UnitIds); order.Clear(); order.AddRange(units.Where(x => !x.Dead).OrderByDescending(x => x.Data.Speed).Select(x => x.Id)); ShowOrder();
                    yield return new WaitForSeconds(Foes.Any(e => e.Data.Boss) ? 1.6f : 0.75f); break;
                case UnitSummoned s: Arrive(new[] { s.UnitId }); yield return new WaitForSeconds(0.5f); break;
                case TurnStarted t:
                    acting = t.UnitId; if (t.UnitId >= 10) hud.Turn(null, 0); var now = Find(t.UnitId); if (now == null) break;
                    now.Plate?.Gauge(100); int at = order.IndexOf(t.UnitId); if (at > 0) order.RemoveRange(0, at); else if (at < 0) order.Insert(0, t.UnitId); ShowOrder();
                    if (t.Extra) { hud.Pop(now.Hit + Vector2.up * 1.3f, T("Extra turn|Ek tur"), 30, Palette.Accent); yield return new WaitForSeconds(0.25f); }
                    break;
                case TurnEnded t: Find(t.UnitId)?.Plate?.Gauge(0); if (order.Count > 0 && order[0] == t.UnitId) order.RemoveAt(0); break;
                case TurnSkipped t:
                    var lazy = Find(t.UnitId); if (lazy == null) break;
                    hud.Pop(lazy.Hit + Vector2.up, t.Status == StatusId.Frozen ? T("Frozen|Dondu") : T("Stunned|Sersemledi"), 30, Palette.Of(Statuses.Get(t.Status).Tint)); Sound.Play(t.Status == StatusId.Frozen ? "hit_ice" : "stagger", 0.5f); lazy.Puppet.Flash(Palette.Of(Statuses.Get(t.Status).Tint), 0.4f, 0.6f);
                    yield return new WaitForSeconds(0.45f); break;
                case DamageDealt d: Damage(d); if (d.Kind != DamageKind.Hit && d.Kind != DamageKind.Counter) yield return new WaitForSeconds(0.1f); break;
                case AttackMissed m: var dodge = Find(m.TargetId); if (dodge != null) hud.Pop(dodge.Hit + Vector2.up * 0.6f, m.Dodged ? T("Dodged|Sıyrıldı") : T("Miss|Iska"), 28, Palette.Bone); break;
                case Healed h:
                    var well = Find(h.UnitId); if (well == null) break;
                    well.Hp = h.HpAfter; well.Plate?.Health(well.Hp, well.Shield); hud.Pop(well.Hit + Vector2.up * 0.8f, "+" + Names.Big(h.Amount), 32, Palette.Good);
                    if (h.Source != HealSource.Leech) { Sound.Play("heal", 0.5f); Fx.Bless(well.Hit, Palette.Good, well.Depth, 7); }
                    break;
                case ShieldChanged s:
                    var walled = Find(s.UnitId); if (walled == null) break;
                    walled.Shield = s.ShieldAfter; walled.Plate?.Health(walled.Hp, walled.Shield);
                    if (s.Delta > 0) { Sound.Play("guard_up", 0.5f); hud.Pop(walled.Hit + Vector2.up * 1.1f, T("Shield|Kalkan"), 26, Palette.Bone); Fx.Dome(walled.Hit, Palette.Of(walled.Element), Palette.Bone, 0.6f, walled.Puppet.Height * 0.95f, walled.Depth); }
                    break;
                case StatusAdded s:
                    var marked = Find(s.UnitId); if (marked == null) break;
                    marked.Statuses.RemoveAll(x => x.Id == s.Status); marked.Statuses.Add(new StatusSnapshot { Id = s.Status, Stacks = s.Stacks, Duration = s.Duration }); marked.Plate?.Statuses(marked.Statuses); hud.Sign(marked.Hit, s.Status);
                    if (Statuses.Get(s.Status).Buff) Fx.Bless(marked.Hit, Palette.Of(Statuses.Get(s.Status).Tint), marked.Depth, 4); else Fx.Sparks(marked.Hit, Palette.Of(Statuses.Get(s.Status).Tint), 4, 4);
                    if (Statuses.Stops(s.Status)) { marked.Puppet.Life = 0.1f; if (s.Status == StatusId.Frozen) marked.Puppet.Hold(Palette.Alpha(Palette.Of(Element.Ice), 0.55f)); }
                    break;
                case StatusExpired s:
                    var free = Find(s.UnitId); if (free == null) break;
                    free.Statuses.RemoveAll(x => x.Id == s.Status); free.Plate?.Statuses(free.Statuses);
                    if (Statuses.Stops(s.Status) && !free.Statuses.Any(x => Statuses.Stops(x.Id))) { free.Puppet.Life = 1; free.Puppet.Hold(Color.clear); }
                    break;
                case StatusResisted s: var proud = Find(s.UnitId); if (proud != null) hud.Pop(proud.Hit + Vector2.up * 0.9f, T("Resisted|Direndi"), 24, Palette.Bone, 0.7f, 30); break;
                case PassiveShown p: var own = Find(p.UnitId); if (own != null) hud.Pop(own.Hit + Vector2.up * 1.4f, p.Name, 25, Color.Lerp(Palette.Rarity(3), Color.white, 0.4f), 1, 36); break;
                case ReactionTriggered r:
                    var hot = Find(r.UnitId); if (hot == null) break;
                    var rc = Palette.Of(r.Reaction.Incoming); Sound.Play("reaction", 0.7f); Stop(0.05f); stage.Shake(0.14f);
                    hud.Pop(hot.Hit + Vector2.up * 1.5f, r.Reaction.Name, 34, Color.Lerp(rc, Color.white, 0.4f), 1.1f, 60); Fx.Impact(Statuses.Get(r.Reaction.On[0]).Tint, hot.Hit, 0.8f); Fx.Burst(r.Reaction.Incoming, hot.Home.x, 3.6f, 0.05f, Fx.Front, hot.Depth);
                    OnMoment?.Invoke("reaction"); yield return new WaitForSeconds(0.2f); break;
                case GaugeChanged g:
                    var push = Find(g.UnitId); if (push == null) break;
                    push.Plate?.Gauge(g.Value); hud.Pop(push.Hit + Vector2.up * 0.4f, g.Delta > 0 ? T("Turn ▲|Hamle ▲") : T("Turn ▼|Hamle ▼"), 23, g.Delta > 0 ? Palette.Mana : Palette.Bad, 0.8f, 34); break;
                case PhaseChanged p:
                    var bo = Find(p.UnitId); if (bo == null) break;
                    yield return new WaitForSeconds(0.25f);
                    Sound.Play("boss_roar"); stage.Shake(0.45f); stage.Zoom(1.15f, bo.Hit); bo.Element = p.Element; bo.Puppet.Play("cast", 0.12f); bo.Puppet.Tint(Palette.Of(p.Element), Palette.Of(p.Element)); bo.Plate?.Element(p.Element);
                    for (int i = 0; i < 3; i++) Fx.Burst(p.Element, bo.Home.x + (i - 1) * 2.4f, (i == 1 ? 7.5f : 5.5f) * (p.Element == Element.Earth ? 0.55f : 1), Mathf.Abs(i - 1) * 0.12f, i == 1 ? 990 : Fx.Front, bo.Depth);
                    hud.Banner(p.Name, "“" + p.Line + "”", Palette.Of(p.Element), 1.9f); yield return new WaitForSeconds(0.5f); OnMoment?.Invoke("phase"); yield return new WaitForSeconds(1.1f); stage.Zoom(1, Vector2.zero); bo.Puppet.Rest(0.4f); break;
                case UnitDied k:
                    var dead = Find(k.UnitId); if (dead == null || dead.Dead) break;
                    Remove(dead); yield return new WaitForSeconds(dead.Data.Boss ? 1.3f : 0.22f); break;
                case UnitRevived r:
                    var back = Find(r.UnitId); if (back == null) break;
                    back.Dead = false; back.Hp = r.HpAfter; back.Shield = 0;
                    if (back.Data.Ally) { back.Puppet.Whole(); back.Puppet.Rest(0.4f); back.Plate.gameObject.SetActive(true); back.Plate.Health(back.Hp, 0, true); }
                    else { if (back.Puppet != null) Destroy(back.Puppet.gameObject); Embody(back); back.Puppet.transform.position = back.Home; back.Puppet.Depth = back.Depth; } // an enemy burned away when it fell: it needs a new body
                    Sound.Play("level_up", 0.7f); Fx.Burst(Element.Light, back.Home.x, 4.5f, 0, 990, back.Depth); Fx.Bless(back.Hit, Palette.Of(Element.Light), back.Depth, 14); yield return new WaitForSeconds(0.4f); OnMoment?.Invoke("risen"); break;
            }
        }

        void Damage(DamageDealt d)
        {
            var v = Find(d.TargetId); if (v == null) return;
            v.Hp = d.HpAfter; v.Shield = d.ShieldAfter; v.Plate?.Health(v.Hp, v.Shield);
            bool blow = d.Kind == DamageKind.Hit || d.Kind == DamageKind.Counter; var c = Palette.Of(d.Element);
            hud.Pop(v.Hit + Vector2.up * 0.5f, Names.Big(d.Amount + d.Absorbed), d.Crit ? 50 : d.Weak ? 40 : blow ? 34 : 28, d.Crit ? Palette.Accent : d.Resisted ? Palette.Steel : v.Data.Ally ? Color.Lerp(Palette.Bad, Color.white, 0.3f) : Color.Lerp(c, Color.white, 0.55f), 0.85f);
            v.Puppet.Flash(blow ? Color.white : c, 0.12f, v.Data.Boss ? 0.35f : 0.5f);
            if (!blow) { Fx.Impact(d.Element, v.Hit, 0.45f); Sound.Play("hit_" + Elements.Id(d.Element), 0.35f); return; }
            if (d.Crit) { Sound.Play("crit", 0.6f); OnMoment?.Invoke("crit"); }
            if (d.HpAfter > 0 && !v.Away) { v.Puppet.Once("hurt", 0.02f, 1.2f); if (v.Id != acting) StartCoroutine(Knock(v, d.Crit ? 0.4f : 0.22f)); }
        }

        IEnumerator Knock(UnitView v, float far)
        {
            far *= v.Data.Boss ? 0.3f : 0.8f;
            for (float t = 0; t < 0.28f; t += Time.deltaTime)
            {
                if (v.Puppet == null || v.Dead || v.Away) yield break;
                float u = t / 0.28f; v.Puppet.transform.position = v.Home - Vector2.right * v.Face * far * (u < 0.2f ? u / 0.2f : 1 - Ease.InOut((u - 0.2f) / 0.8f)); yield return null;
            }
            if (!v.Dead && !v.Away && v.Puppet != null) v.Puppet.transform.position = v.Home;
        }

        // Enemies burn away and get a new body when somebody raises them; a fallen champion stays on the ground.
        void Remove(UnitView v)
        {
            v.Dead = true; v.Away = false; v.Statuses.Clear(); v.Puppet.Life = 1; v.Puppet.Hold(Color.clear); v.Puppet.Base = "die"; v.Puppet.Play("die", 0.03f); order.RemoveAll(i => i == v.Id); ShowOrder();
            Sound.Play("enemy_die", 0.7f);
            if (v.Data.Ally) { v.Plate.Statuses(v.Statuses); v.Plate.gameObject.SetActive(false); v.Puppet.Hold(Palette.Alpha(Palette.Ink, 0.45f)); OnMoment?.Invoke("fallen"); return; }
            StartCoroutine(Fade(v)); if (v.Data.Boss) { stage.Shake(0.45f); Stop(0.2f); }
            Destroy(v.Puppet.gameObject, v.Data.Boss ? 1.9f : 1.2f); Destroy(v.Plate.gameObject); v.Plate = null;
        }

        IEnumerator Fade(UnitView v)
        {
            var body = v.Puppet; yield return new WaitForSeconds(0.45f); if (body == null) yield break;
            Fx.Dust(Stage.Flat(body.Feet), v.Data.Boss ? 6 : 2.4f); body.Dissolve(v.Data.Boss ? 1.1f : 0.55f, Palette.Of(v.Element));
        }
    }
}
