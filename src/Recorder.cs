using System;
using UnityEngine;
using static MooBox.Lang;

namespace MooBox
{
    /// <summary>
    /// The player's side: hold the interact key with a box in hand to record, tap it to get the moo back, and the
    /// few words on screen that say so.
    /// </summary>
    internal sealed class Recorder : MonoBehaviour
    {
        const float Tap = .25f, HintTime = 6, NoticeTime = 2.2f;
        readonly Hud hud = new Hud();
        MooItem held, taping;
        float heldSince, pressedAt = -1, noticeAt = -10, nextName;
        bool lamp, bad;
        string notice;
        /// <summary>The player has already turned a box over: no need to explain it again.</summary>
        internal static bool Knows;

        static bool Playing => GameManager.instance && RunManager.instance && LevelGenerator.Instance && PlayerController.instance;

        static MooItem InHand()
        {
            var hand = PhysGrabber.instance;
            var thing = hand && hand.grabbed ? hand.grabbedPhysGrabObject : null;
            if (!thing) return null;
            foreach (var m in MooItem.All) if (m && m.gameObject == thing.gameObject) return m.Held && !m.Pocketed ? m : null;
            return null;
        }

        void Update()
        {
            if (Time.unscaledTime >= nextName)
            {
                nextName = Time.unscaledTime + 1;
                if (MooPrefab.Item)
                {
                    MooPrefab.Item.itemName = T(MooPrefab.NameEn, MooPrefab.NameFr);
                    MooPrefab.Item.description = T(MooPrefab.AboutEn, MooPrefab.AboutFr);
                }
                if (RunManager.instance && RunManager.instance.levelCurrent && SemiFunc.MenuLevel()) Tape.ForgetAll();
            }
            var now = Playing ? InHand() : null;
            if (now != held) { held = now; heldSince = Time.time; }
            if (held && held.transform.up.y < Flip.Over) Knows = true;

            if (taping)
            {
                bool free = PlayerController.instance && PlayerController.instance.InputDisableTimer <= 0f;
                if (!Mic.Listen() && Time.time - pressedAt > .5f) { Abandon(T("The microphone stopped", "Le micro s'est arrêté")); return; }
                if (!lamp && Time.time - pressedAt >= Tap) { lamp = true; taping.SetRecording(true); Net.Lamp(taping, true); }
                if (held != taping || !free) Abandon(null);
                else if (!SemiFunc.InputHold(InputKey.Interact) || Mic.Seconds >= ModConfig.LongestTape) Done();
                return;
            }
            if (!held || held.InShop || !ModConfig.Record.Value || Blocked || !SemiFunc.InputDown(InputKey.Interact)) return;
            pressedAt = Time.time;
            string problem = Mic.Open();
            // A tap still has to work without a microphone.
            if (problem != null && held.Tape == null) { Say(problem, true); return; }
            if (problem != null) { Erase(held); return; }
            taping = held;
            lamp = false;
        }

        static bool Blocked => DevCommand.MenuOpen || Hud.MenuOpen || PlayerController.instance.InputDisableTimer > 0f;

        void Done()
        {
            var item = taping;
            if (!lamp)
            {
                Abandon(null);
                if (item.Tape != null) Erase(item);
                return;
            }
            byte[] data = null;
            try { data = Mic.Finish(ModConfig.LongestTape); }
            catch (Exception e) { Plugin.Log.LogError(e); Mic.Close(); }
            Abandon(null);
            if (data == null) { Say(T("Nothing heard. Check your microphone", "Rien entendu. Vérifie ton micro"), true); return; }
            Put(item, data, ModConfig.Cow);
            Say(T("Recorded! Turn it over", "Enregistré ! Retourne-la"), false);
        }

        internal static void Put(MooItem item, byte[] data, bool cow)
        {
            item.SetTape(new Tape(data, cow));
            Net.Send(item);
        }

        void Erase(MooItem item)
        {
            item.SetTape(null);
            Net.Send(item);
            Say(T("Back to the moo", "Retour au meuh"), false);
        }

        void Abandon(string why)
        {
            Mic.Close();
            if (taping && lamp) { taping.SetRecording(false); Net.Lamp(taping, false); }
            taping = null;
            lamp = false;
            if (why != null) Say(why, true);
        }

        void Say(string text, bool warn) { notice = text; bad = warn; noticeAt = Time.unscaledTime; }

        void OnDisable() => Mic.Close();

        /// <summary>The key that turns things in the hand, as the player set it.</summary>
        static string TurnKey()
        {
            string path = null;
            try { path = InputManager.instance ? InputManager.instance.GetKeyString(InputKey.Rotate) : null; } catch (Exception) { }
            if (string.IsNullOrEmpty(path) || path.EndsWith("rightButton", StringComparison.Ordinal)) return T("Right click", "Clic droit");
            if (path.EndsWith("leftButton", StringComparison.Ordinal)) return T("Left click", "Clic gauche");
            if (path.EndsWith("middleButton", StringComparison.Ordinal)) return T("Middle click", "Clic molette");
            string n = path.Substring(path.LastIndexOf('/') + 1);
            return n.Length <= 2 ? n.ToUpperInvariant() : char.ToUpperInvariant(n[0]) + n.Substring(1);
        }

        void LateUpdate()
        {
            float said = Time.unscaledTime - noticeAt;
            bool talking = notice != null && said < NoticeTime, hint = held && Time.time - heldSince < HintTime;
            if (!Playing || Hud.MenuOpen || !(lamp || talking || hint)) { hud.Hide(); return; }
            hud.Begin(transform);
            if (lamp)
            {
                hud.Ring(Mic.Seconds / ModConfig.LongestTape);
                hud.Text(T("Recording… let go of ", "Enregistrement… relâche ") + Hud.Interact, 0, Hud.First, Hud.Main, Hud.Ink);
                hud.Bar(-95, Mathf.Sqrt(Mic.Level), Hud.Ink);
            }
            else if (talking)
            {
                float fade = Mathf.Clamp01((NoticeTime - said) / .4f);
                var ink = bad ? Hud.Low : Hud.Good;
                ink.a = fade;
                hud.Text(notice, 0, Hud.First, Hud.Main, ink, scale: 1 + .12f * Hud.Pop(noticeAt));
            }
            else
            {
                string turn = Knows ? null : Hud.Key(TurnKey()) + T(" to turn it over", " pour la retourner");
                if (held.InShop || !ModConfig.Record.Value) hud.Prompt(turn);
                else hud.Prompt(T("Hold ", "Maintiens ") + Hud.Interact + T(" to record a sound", " pour enregistrer un son"),
                    held.Tape != null ? T("Tap ", "Appuie sur ") + Hud.Interact + T(" for the moo", " pour revenir au meuh") : turn);
            }
            hud.End();
        }
    }
}
