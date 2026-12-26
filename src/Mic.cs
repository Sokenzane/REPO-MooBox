using System;
using System.Collections.Generic;
using HarmonyLib;
using Photon.Voice.Unity;
using UnityEngine;

namespace MooBox
{
    /// <summary>
    /// Listens to the microphone chosen in the game's options, only while a player holds the key. In multiplayer the
    /// game already has it open: we read along without touching it. Alone, nobody has, so we open it and close it.
    /// </summary>
    internal static class Mic
    {
        static readonly AccessTools.FieldRef<MicWrapper, AudioClip> wrapped = Field<MicWrapper>();
        static readonly AccessTools.FieldRef<MicWrapperPusher, AudioClip> pushed = Field<MicWrapperPusher>();
        static readonly List<float> heard = new List<float>();
        static AudioClip clip;
        static string device;
        static bool ours;
        static int last;

        static AccessTools.FieldRef<T, AudioClip> Field<T>()
        {
            try { return AccessTools.FieldRefAccess<T, AudioClip>("mic"); }
            catch (Exception) { return null; }
        }

        internal static bool On => clip;
        internal static float Seconds => clip ? heard.Count / (float)clip.frequency : 0;
        /// <summary>How loud the last moment was, for the display.</summary>
        internal static float Level { get; private set; }

        /// <summary>The microphone the game uses: null when it is switched off, "" for the system's own choice.</summary>
        internal static string Chosen => SessionManager.instance ? SessionManager.instance.micDeviceCurrent : "";

        /// <returns>Null when it listens, else why it can't.</returns>
        internal static string Open()
        {
            Close();
            string name = Chosen;
            var all = Microphone.devices;
            if (all.Length == 0) return Lang.T("No microphone found", "Aucun micro trouvé");
            if (name == null || name != "" && Array.IndexOf(all, name) < 0) return Lang.T("Choose a microphone in the game's options", "Choisis un micro dans les options du jeu");
            device = name == "" ? null : name;
            if (Microphone.IsRecording(device))
            {
                clip = TheGames();
                if (!clip) return Lang.T("The microphone is busy", "Le micro est occupé");
                last = Microphone.GetPosition(device);
            }
            else
            {
                Microphone.GetDeviceCaps(device, out int low, out int high);
                int hz = low == 0 && high == 0 ? 24000 : Mathf.Clamp(24000, low, high);
                clip = Microphone.Start(device, true, 2, hz);
                if (!clip) return Lang.T("The microphone doesn't answer", "Le micro ne répond pas");
                ours = true;
                last = 0;
            }
            return null;
        }

        static AudioClip TheGames()
        {
            var voice = PlayerVoiceChat.instance;
            object source = voice ? voice.microphoneSource : null;
            if (source is MicWrapper a && wrapped != null) return wrapped(a);
            if (source is MicWrapperPusher b && pushed != null) return pushed(b);
            return null;
        }

        /// <summary>Every frame while it listens. False when the microphone went away.</summary>
        internal static bool Listen()
        {
            if (!clip || !Microphone.IsRecording(device)) return false;
            int size = clip.samples, channels = clip.channels, now = Microphone.GetPosition(device), n = (now - last + size) % size;
            if (n == 0) return true;
            var piece = new float[n * channels];
            // Reading past the end of the clip goes on from its start, like the microphone does.
            if (!clip.GetData(piece, last)) return false;
            last = now;
            float top = 0;
            for (int i = 0; i < n; i++)
            {
                float v = 0;
                for (int c = 0; c < channels; c++) v += piece[i * channels + c];
                v /= channels;
                heard.Add(v);
                top = Mathf.Max(top, Mathf.Abs(v));
            }
            Level = Mathf.Max(top, Level * .8f);
            return true;
        }

        /// <summary>Stops listening and hands over what was heard, as a tape. Null when there was nothing to hear.</summary>
        internal static byte[] Finish(float longest)
        {
            if (!clip) { Close(); return null; }
            int hz = clip.frequency;
            int n = Mathf.Min(heard.Count, (int)(longest * hz));
            var x = heard.GetRange(0, n).ToArray();
            Close();
            return Dsp.Record(x, hz);
        }

        internal static void Close()
        {
            if (ours)
            {
                Microphone.End(device);
                if (clip) UnityEngine.Object.Destroy(clip);
            }
            clip = null;
            ours = false;
            Level = 0;
            heard.Clear();
        }
    }
}
