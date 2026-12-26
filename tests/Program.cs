using System;
using System.Diagnostics;
using System.IO;
using MooBox;

// dotnet run -c Release [voice.wav] : checks the sound, the mechanism and the parcels, and writes the sounds to listen to.
static class Program
{
    static int checks;
    static void Ok(bool good, string what) { checks++; if (!good) throw new Exception("FAILED: " + what); }

    static float[] Read(string file, out int hz)
    {
        var b = File.ReadAllBytes(file);
        hz = BitConverter.ToInt32(b, 24);
        var x = new float[(b.Length - 44) / 2];
        for (int i = 0; i < x.Length; i++) x[i] = BitConverter.ToInt16(b, 44 + 2 * i) / 32768f;
        return x;
    }

    static void Write(string name, float[] x, int hz = Dsp.Hz)
    {
        Directory.CreateDirectory("out");
        using var w = new BinaryWriter(File.Create("out/" + name + ".wav"));
        w.Write("RIFF"u8); w.Write(36 + x.Length * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(x.Length * 2);
        foreach (float v in x) { Ok(Math.Abs(v) <= 1, name + " stays in range"); w.Write((short)(v * 32767)); }
    }

    static void Main(string[] args)
    {
        var moo = Dsp.Wav(File.ReadAllBytes("../assets/moo.wav"));
        var clock = Stopwatch.StartNew();
        Write("moo", moo);
        var tape0 = File.ReadAllText("../src/Tape.cs");
        Ok(tape0.Contains("MooSeconds = " + (moo.Length / (float)Dsp.Hz).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "f"), "Clip.MooSeconds should be " + moo.Length / (float)Dsp.Hz);
        Write("wheeze", Dsp.Wheeze());
        var voice = args.Length > 0 ? Read(args[0], out int hz) : Dsp.Babble();
        if (args.Length == 0) hz = Dsp.Hz; else hz = BitConverter.ToInt32(File.ReadAllBytes(args[0]), 24);
        var tape = Dsp.Record(voice, hz);
        var raw = Dsp.Decode(tape);
        clock.Restart();
        var a = Dsp.Box(raw, false);
        long msA = clock.ElapsedMilliseconds;
        clock.Restart();
        var b = Dsp.Box(raw, true);
        Console.WriteLine($"box {msA} ms, cow {clock.ElapsedMilliseconds} ms, tape {tape.Length} bytes");
        Write("tape", raw, Dsp.TapeHz); Write("voice", a); Write("cow", b);
        Write("babble", Dsp.Box(Dsp.Decode(Dsp.Record(Dsp.Babble(), Dsp.Hz)), false));
        Ok(Math.Abs(a.Length / (float)Dsp.Hz - Dsp.Played(tape.Length)) < .01f, "announced length");

        Ok(Dsp.Record(new float[44100], 44100) == null, "silence is refused");
        Ok(Dsp.Record(new float[100], 44100) == null, "a click is refused");
        var flat = new float[44100]; Array.Fill(flat, .3f);
        Ok(Dsp.Record(flat, 44100) == null, "a constant offset is refused");
        foreach (int r in new[] { 8000, 11025, 16000, 22050, 44100, 48000 })
        {
            var x = new float[r * 2];
            for (int i = r / 2; i < r * 3 / 2; i++) x[i] = .2f * MathF.Sin(2 * MathF.PI * 440 * i / r);
            var t = Dsp.Record(x, r);
            Ok(Math.Abs(t.Length / (float)Dsp.TapeHz - 1.1f) < .03f, "silence cut at " + r);
            var d = Dsp.Decode(t);
            int turns = 0;
            for (int i = 1; i < d.Length; i++) if (d[i - 1] < 0 && d[i] >= 0) turns++;
            Ok(Math.Abs(turns - 440) < 30, "pitch kept at " + r + ": " + turns);
        }
        Ok(Dsp.Mark(tape, true) != Dsp.Mark(tape, false), "the style is part of the mark");
        foreach (float m in Dsp.Mouth(a)) Ok(m >= 0 && m <= 1, "mouth");
        foreach (int k in new[] { 1, 2, 33, 1000 }) { Dsp.Box(new float[k], true); Dsp.Box(new float[k], false); checks++; }

        // The mechanism
        var f = new Flip();
        Cue Run(float up, float seconds, bool held = false)
        {
            var last = Cue.None;
            for (float t = 0; t < seconds; t += .02f) { var c = f.Tick(up, .02f, 2, held); if (c != Cue.None) { Ok(last == Cue.None, "one cue at a time"); last = c; } }
            return last;
        }
        Ok(Run(-1, 1) == Cue.None, "bought upside down: silent");
        Ok(Run(1, 1) == Cue.None, "the first standing up is silent");
        Ok(Run(0, 1) == Cue.None, "on its side: silent");
        Ok(Run(-1, 1) == Cue.Moo && f.Sounding, "turned over");
        Ok(Run(-1, 3) == Cue.None && !f.Sounding, "one moo only");
        Ok(Run(0, 1) == Cue.None && Run(-1, 1) == Cue.None, "half a turn doesn't recharge");
        Ok(Run(1, 1) == Cue.Recharge, "recharge");
        Ok(Run(-1, .5f) == Cue.Moo && Run(1, .1f) == Cue.Cut && Run(1, 1) == Cue.Recharge, "choked, then recharged");
        Ok(Run(-1, .5f) == Cue.Moo && Run(-1, .1f, true) == Cue.Cut && Run(-1, 1) == Cue.None, "pocketed");
        Ok(Run(1, 1) == Cue.Recharge && Run(-1, 1) == Cue.Moo, "out of the pocket");

        // The parcels
        int mark = Dsp.Mark(tape, true);
        Parcel Send(byte[] what)
        {
            var p = Parcel.Open(mark, true, what.Length);
            for (int at = 0; at < what.Length; at += Parcel.Piece)
            {
                Ok(p.Content == null, "not complete yet");
                Ok(p.Add(at, what[at..Math.Min(what.Length, at + Parcel.Piece)]), "piece");
            }
            return p;
        }
        Ok(Send(tape).Content.AsSpan().SequenceEqual(tape), "arrives whole");
        var broken = (byte[])tape.Clone(); broken[tape.Length / 2] ^= 1;
        Ok(Send(broken).Content == null, "damage is noticed");
        Ok(Parcel.Open(mark, true, Parcel.Largest + 1) == null && Parcel.Open(mark, true, 0) == null && Parcel.Open(0, true, 10) == null, "absurd sizes");
        var q = Parcel.Open(mark, true, 10);
        Ok(!q.Add(5, new byte[2]) && !q.Add(0, new byte[11]) && !q.Add(0, null) && !q.Add(-1, new byte[1]) && q.Add(0, new byte[4]) && !q.Add(0, new byte[4]), "pieces that don't fit");
        Console.WriteLine(checks + " checks passed");
    }
}
