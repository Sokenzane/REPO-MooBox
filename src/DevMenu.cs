using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MooBox
{
    /// <summary>Host test menu (default key NumpadMultiply, also listed in the Sokenzane Dev Hub on F9).</summary>
    internal sealed partial class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance { get; private set; }
        internal static readonly Color Accent = new Color(1f, .55f, .62f);
        public bool IsOpen { get; set; }
        int index;
        string status = "";
        void Awake() => Instance = this;

        static string StyleName => ModConfig.Cow ? Lang.T("Cow", "Vache") : Lang.T("Voice", "Voix");
        static void NextStyle() => ModConfig.Style.Value = ModConfig.Cow ? ModConfig.Voice : ModConfig.Moo;

        const int StyleRow = 2;
        string[] Rows => Lang.French ? new[]
        {
            "Faire apparaître une boîte devant moi",
            "Faire sonner la boîte la plus proche",
            "Y mettre un son de test",
            "Lui rendre son meuh",
            "État",
        } : new[]
        {
            "Spawn a box in front of me",
            "Play the nearest box",
            "Put a test sound in it",
            "Give it its moo back",
            "Status",
        };

        void Update()
        {
            var kb = Keyboard.current;
            bool host = GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();
            if (kb == null || !ModConfig.DevMenuEnabled.Value || !host) { IsOpen = false; return; }
            if (kb[KeyChoices.Parse(ModConfig.DevMenuKey.Value, Key.NumpadMultiply)].wasPressedThisFrame) IsOpen = !IsOpen;
            if (!IsOpen) return;
            int n = Rows.Length;
            if (kb.upArrowKey.wasPressedThisFrame) index = (index + n - 1) % n;
            if (kb.downArrowKey.wasPressedThisFrame) index = (index + 1) % n;
            if (index == StyleRow && (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) NextStyle();
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                DevPanel.Remember("Moo Box", Rows[index] + (index == StyleRow ? "  " + StyleName : ""));
                try { status = Run(index); }
                catch (System.Exception e) { status = Lang.T("Failed, see the log.", "Échec, voir le log."); Plugin.Log.LogError(e); }
            }
        }

        /// <summary>Where the player is. Once dead, the floor under the ghost or spectator camera, because the avatar stays where it died.</summary>
        static Vector3 Viewer(PlayerAvatar me)
        {
            if (!me.isDisabled && !me.deadSet || !Camera.main) return me.transform.position;
            var eye = Camera.main.transform.position;
            return Physics.Raycast(eye, Vector3.down, out var floor, 5f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore) ? floor.point : eye;
        }

        string Run(int i)
        {
            var me = PlayerAvatar.instance;
            if (!me) return Lang.T("No player.", "Pas de joueur.");
            if (i == 0)
            {
                if (!MooPrefab.Item) return Lang.T("The item isn't registered (see the log).", "L'objet n'est pas enregistré (voir le log).");
                var cam = Camera.main ? Camera.main.transform : me.transform;
                var go = REPOLib.Modules.Items.SpawnItem(MooPrefab.Item, cam.position + cam.forward * 1.2f, Quaternion.Euler(0, cam.eulerAngles.y + 180f, 0));
                return go ? Lang.T("Box spawned. Grab it and turn it over.", "Boîte posée. Prends-la et retourne-la.") : Lang.T("Spawn failed, see the log.", "Échec, voir le log.");
            }
            if (i == 4)
                return Lang.T($"Boxes {MooItem.All.Count(x => x)}, with a recording {MooItem.All.Count(x => x && x.Tape != null)}, microphone: {MicName}",
                    $"Boîtes {MooItem.All.Count(x => x)}, avec un son enregistré {MooItem.All.Count(x => x && x.Tape != null)}, micro : {MicName}");
            var from = Viewer(me);
            var box = MooItem.All.Where(x => x && !x.Pocketed).OrderBy(x => Vector3.Distance(x.Position, from)).FirstOrDefault();
            if (!box) return Lang.T("No box here.", "Aucune boîte ici.");
            switch (i)
            {
                case 1:
                    box.ForceMoo();
                    return Lang.T($"Monsters within {ModConfig.HearRadius.Value:0} m hear it.", $"Les monstres à moins de {ModConfig.HearRadius.Value:0} m l'entendent.");
                case 2:
                    Recorder.Put(box, Dsp.Record(Dsp.Babble(), Dsp.Hz), ModConfig.Cow);
                    return Lang.T("Test sound in. Turn the box over.", "Son de test en place. Retourne la boîte.");
                case 3:
                    box.SetTape(null);
                    Net.Send(box);
                    return Lang.T("It moos again.", "Elle refait meuh.");
            }
            return "";
        }

        static string MicName => Mic.Chosen == null ? Lang.T("off", "désactivé") : Mic.Chosen == "" ? Lang.T("system default", "celui du système") : Mic.Chosen;

        void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            var labels = Rows;
            var rows = new DevPanel.Row[labels.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = i == StyleRow ? DevPanel.Row.Choice(labels[i], StyleName) : labels[i];
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Moo Box", Accent, null, rows, index, null, status, null,
                Lang.T($"Up/Down: choose   Left/Right: sound   Enter: run   {key}: close", $"Haut/Bas : choisir   Gauche/Droite : son   Entrée : lancer   {key} : fermer"));
        }
    }
}
