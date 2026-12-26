using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

namespace MooBox
{
    /// <summary>
    /// The box. The host watches how it is turned (<see cref="Flip"/>), tells everyone what to play and warns the
    /// monsters exactly like the game does for a player's voice: once a second, for as long as it sounds.
    /// </summary>
    internal sealed class MooItem : MonoBehaviour
    {
        internal static readonly List<MooItem> All = new List<MooItem>();
        readonly Flip flip = new Flip();
        PhotonView view;
        ItemAttributes attributes;
        ItemEquippable equippable;
        PhysGrabObject grab;
        CowLook look;
        float nextAlert, recordingUntil;
        string itemName;

        internal int Id => view ? view.ViewID : 0;
        internal Vector3 Position => transform.position;
        internal bool InShop { get; private set; }
        internal bool Held => grab && grab.heldByLocalPlayer;
        internal bool Pocketed => equippable && (equippable.isEquipped || equippable.wasEquippedTimer > 0f);
        internal bool Named => !string.IsNullOrEmpty(itemName);
        internal Tape Tape { get; private set; }
        internal bool Recording => Time.time < recordingUntil;
        static bool Host => SemiFunc.IsMasterClientOrSingleplayer();
        float Seconds => Tape != null ? Tape.Seconds : Clip.MooSeconds;

        void Awake()
        {
            view = GetComponent<PhotonView>();
            attributes = GetComponent<ItemAttributes>();
            equippable = GetComponent<ItemEquippable>();
            grab = GetComponent<PhysGrabObject>();
            // The interact key records: the grenade's on/off switch would answer to it too, and show its own prompt.
            var toggle = GetComponent<ItemToggle>();
            if (toggle) toggle.disabled = true;
            look = new CowLook(this, transform.Find("Look"));
        }

        void Start()
        {
            InShop = SemiFunc.RunIsShop() || (RunManager.instance && RunManager.instance.levelIsShop);
            All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
            look?.Dispose();
        }

        void Update()
        {
            Identify();
            if (Host)
            {
                var cue = flip.Tick(transform.up.y, Time.deltaTime, Seconds, Pocketed || Recording);
                if (cue != Cue.None) Send(cue);
                if (flip.Sounding) Alert();
            }
            look.Tick(Time.deltaTime);
        }

        /// <summary>The game has just said which of the team's boxes this is: it finds its sound again.</summary>
        internal void Identify()
        {
            if (Named || !attributes || string.IsNullOrEmpty(attributes.instanceName)) return;
            string name = itemName = attributes.instanceName;
            if (Tape == null) Tape = Tape.Find(name);
            else Tape.Keep(name, Tape);
            if (!Host) Net.Ask(this);
        }

        internal void SetTape(Tape tape)
        {
            Tape = tape;
            Tape.Keep(itemName, tape);
        }

        /// <summary>Someone presses its red button. The mechanism waits, and the lamp is on.</summary>
        internal void SetRecording(bool on) => recordingUntil = on ? Time.time + ModConfig.LongestTape + 2 : 0;

        void Alert()
        {
            if (Time.time < nextAlert || InShop || !SemiFunc.RunIsLevel() || !EnemyDirector.instance) return;
            nextAlert = Time.time + 1;
            if (ModConfig.HearRadius.Value > 0) EnemyDirector.instance.SetInvestigate(Position, ModConfig.HearRadius.Value);
        }

        /// <summary>Dev: plays now, however it lies (host).</summary>
        internal void ForceMoo()
        {
            if (!Host) return;
            flip.Force(Seconds);
            Send(Cue.Moo);
        }

        void Send(Cue cue)
        {
            // Never twice exactly the same.
            float pitch = cue == Cue.Moo ? Random.Range(.96f, 1.04f) : 1;
            if (SemiFunc.IsMultiplayer() && view && view.ViewID != 0) view.RPC(nameof(MooBoxCueRPC), RpcTarget.All, (int)cue, pitch);
            else look.Play(cue, pitch);
        }

        [PunRPC]
        void MooBoxCueRPC(int cue, float pitch, PhotonMessageInfo info = default)
        {
            if (!SemiFunc.MasterOnlyRPC(info) || look == null || !(pitch > .5f && pitch < 2)) return;
            look.Play((Cue)cue, pitch);
        }
    }
}
