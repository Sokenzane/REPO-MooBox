using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using HarmonyLib;
using UnityEngine;

namespace MooBox
{
    /// <summary>A sound the box can play, with the opening of the cow's mouth over time.</summary>
    internal sealed class Clip
    {
        internal AudioClip Audio { get; private set; }
        internal float[] Mouth { get; private set; }
        Task<(float[] sound, float[] mouth)> work;
        readonly string name;

        /// <summary>The sound is computed on another thread, because a second of it would freeze the game for a moment.</summary>
        internal Clip(string name, Func<float[]> make)
        {
            this.name = name;
            work = Task.Run(() => { var x = make(); return (x, Dsp.Mouth(x)); });
        }

        internal bool Ready
        {
            get
            {
                if (Audio) return true;
                if (work == null || !work.IsCompleted) return false;
                if (work.IsFaulted) { Plugin.Log.LogError("Could not make the sound " + name + ": " + work.Exception); work = null; return false; }
                var (sound, mouth) = work.Result;
                work = null;
                Mouth = mouth;
                Audio = AudioClip.Create("MooBox." + name, sound.Length, 1, Dsp.Hz, false);
                Audio.hideFlags = HideFlags.HideAndDontSave;
                Audio.SetData(sound, 0);
                return true;
            }
        }

        internal float Seconds => Audio ? Audio.length : 0;
        internal void Dispose() { if (Audio) UnityEngine.Object.Destroy(Audio); Audio = null; work = null; }

        internal static Clip Moo { get; private set; }
        internal static Clip Wheeze { get; private set; }
        static byte[] Read(string file)
        {
            using var stream = typeof(Clip).Assembly.GetManifestResourceStream("MooBox." + file);
            var all = new MemoryStream();
            stream.CopyTo(all);
            return all.ToArray();
        }
        internal static void Prepare() { Moo = new Clip("moo", () => Dsp.Wav(Read("moo.wav"))); Wheeze = new Clip("wheeze", Dsp.Wheeze); }
        internal const float MooSeconds = 2.03f;
    }

    /// <summary>
    /// A recording in a box. It is kept in memory under the item's name ("Item Moo Box/2"), which the game keeps from
    /// one level to the next, and forgotten back in the menu. Nothing is ever written to the disk.
    /// </summary>
    internal sealed class Tape
    {
        static readonly Dictionary<string, Tape> kept = new Dictionary<string, Tape>();
        internal readonly byte[] Data;
        internal readonly bool Cow;
        internal readonly int Mark;
        internal readonly Clip Clip;
        internal float Seconds => Dsp.Played(Data.Length);

        internal Tape(byte[] data, bool cow)
        {
            Data = data;
            Cow = cow;
            Mark = Dsp.Mark(data, cow);
            Clip = new Clip("tape", () => Dsp.Box(Dsp.Decode(data), cow));
        }

        internal static Tape Find(string item) => !string.IsNullOrEmpty(item) && kept.TryGetValue(item, out var t) ? t : null;

        internal static void Keep(string item, Tape tape)
        {
            if (string.IsNullOrEmpty(item)) return;
            if (tape == null) kept.Remove(item);
            else kept[item] = tape;
        }

        internal static void ForgetAll()
        {
            foreach (var t in kept.Values) t.Clip.Dispose();
            kept.Clear();
        }

        // A box that is gone for good leaves its name to the next one bought: the sound must not come with it.
        [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.ItemRemove))]
        static class Gone
        {
            [HarmonyPostfix] static void Postfix(string instanceName) { if (!SemiFunc.RunIsArena()) Keep(instanceName, null); }
        }
    }
}
