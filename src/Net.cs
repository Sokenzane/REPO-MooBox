using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace MooBox
{
    /// <summary>
    /// Carries the recordings between players. Whoever records sends the tape to everyone, a few small pieces a
    /// second. The host's copy is the right one: a player who arrives later, or changes level, asks the host for it.
    /// Only plain numbers and bytes travel; every message is checked, because anyone can send anything.
    /// </summary>
    internal sealed class Net : MonoBehaviour, IOnEventCallback
    {
        const byte Code = 182;
        const string Tag = "MooBox/1";
        const float Pause = .06f;
        enum Op { Lamp, Open, Piece, Erase, Ask }

        static readonly Queue<(object[] data, int to)> outbox = new Queue<(object[], int)>();
        static readonly Dictionary<(int from, int id), Parcel> inbox = new Dictionary<(int, int), Parcel>();
        static float nextSend;

        static bool Online => SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom;
        static bool Host => PhotonNetwork.IsMasterClient;
        const int Everyone = 0;

        void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
        void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

        static void Post(int to, MooItem item, Op op, int a = 0, int b = 0, byte[] bytes = null)
        {
            if (GameManager.instance && Online && item.Id != 0) outbox.Enqueue((new object[] { Tag, item.Id, (int)op, a, b, bytes }, to));
        }

        /// <summary>The lamp can't wait behind a tape that is being sent.</summary>
        internal static void Lamp(MooItem item, bool on)
        {
            if (GameManager.instance && Online && item.Id != 0) Raise(new object[] { Tag, item.Id, (int)Op.Lamp, on ? 1 : 0, 0, null }, Everyone);
        }

        internal static void Ask(MooItem item)
        {
            if (Online && PhotonNetwork.MasterClient != null) Post(PhotonNetwork.MasterClient.ActorNumber, item, Op.Ask, item.Tape?.Mark ?? 0);
        }

        internal static void Send(MooItem item, int to = Everyone)
        {
            var tape = item.Tape;
            if (tape == null) { Post(to, item, Op.Erase); return; }
            Post(to, item, Op.Open, tape.Mark, tape.Cow ? tape.Data.Length : -tape.Data.Length);
            for (int at = 0; at < tape.Data.Length; at += Parcel.Piece)
            {
                var piece = new byte[Mathf.Min(Parcel.Piece, tape.Data.Length - at)];
                Buffer.BlockCopy(tape.Data, at, piece, 0, piece.Length);
                Post(to, item, Op.Piece, tape.Mark, at, piece);
            }
        }

        static void Raise(object[] data, int to)
        {
            var options = to == Everyone ? new RaiseEventOptions { Receivers = ReceiverGroup.Others } : new RaiseEventOptions { TargetActors = new[] { to } };
            PhotonNetwork.RaiseEvent(Code, data, options, SendOptions.SendReliable);
        }

        void Update()
        {
            if (!GameManager.instance || !Online)
            {
                if (outbox.Count > 0) outbox.Clear();
                if (inbox.Count > 0) inbox.Clear();
                return;
            }
            if (outbox.Count == 0 || Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + Pause;
            var (data, to) = outbox.Dequeue();
            Raise(data, to);
        }

        public void OnEvent(EventData ev)
        {
            if (ev.Code != Code || !(ev.CustomData is object[] data) || data.Length != 6 || !(data[0] is string tag) || tag != Tag ||
                !(data[1] is int id) || !(data[2] is int op) || !(data[3] is int a) || !(data[4] is int b) || !PhotonNetwork.InRoom || ev.Sender <= 0) return;
            try
            {
                var key = (ev.Sender, id);
                MooItem item = null;
                foreach (var one in MooItem.All) if (one && one.Id == id) { item = one; break; }
                if (!item) { inbox.Remove(key); return; }
                switch ((Op)op)
                {
                    case Op.Lamp: item.SetRecording(a == 1); break;
                    case Op.Erase: inbox.Remove(key); item.SetTape(null); break;
                    case Op.Ask when Host:
                        item.Identify();
                        if ((item.Tape?.Mark ?? 0) != a) Send(item, ev.Sender);
                        break;
                    case Op.Open:
                        var fresh = b == int.MinValue ? null : Parcel.Open(a, b > 0, Math.Abs(b));
                        if (fresh == null) inbox.Remove(key); else inbox[key] = fresh;
                        break;
                    case Op.Piece:
                        if (!inbox.TryGetValue(key, out var parcel) || parcel.Mark != a) break;
                        if (!parcel.Add(b, data[5] as byte[])) { inbox.Remove(key); break; }
                        if (!parcel.Full) break;
                        inbox.Remove(key);
                        var bytes = parcel.Content;
                        if (bytes != null && item.Tape?.Mark != parcel.Mark) item.SetTape(new Tape(bytes, parcel.Cow));
                        break;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning(e); }
        }
    }
}
