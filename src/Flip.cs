namespace MooBox
{
    internal enum Cue { None = -1, Moo = 0, Cut = 1, Recharge = 2 }

    /// <summary>
    /// The mechanism in the tin: it sounds once turned upside down, chokes if turned back too soon, and has to stand
    /// up again before the next moo. Runs on the host, which owns the physics.
    /// </summary>
    internal sealed class Flip
    {
        internal const float Over = -.4f, Back = .15f, Upright = .5f, Settle = .12f;
        bool ready, empty;
        float left, upright;

        internal bool Sounding => left > 0;

        /// <param name="up">1 standing, 0 on its side, -1 upside down.</param>
        /// <param name="seconds">How long the sound in the box lasts.</param>
        /// <param name="held">Something keeps the mechanism still: a pocket, or a recording.</param>
        internal Cue Tick(float up, float dt, float seconds, bool held)
        {
            if (held)
            {
                bool was = Sounding;
                left = upright = 0;
                ready = false;
                return was ? Cue.Cut : Cue.None;
            }
            if (left > 0)
            {
                left -= dt;
                if (left > 0 && up > Back) { left = 0; return Cue.Cut; }
                return Cue.None;
            }
            if (ready)
            {
                if (up >= Over) return Cue.None;
                ready = false;
                empty = true;
                left = seconds;
                return Cue.Moo;
            }
            upright = up > Upright ? upright + dt : 0;
            if (upright < Settle) return Cue.None;
            ready = true;
            upright = 0;
            if (!empty) return Cue.None;
            empty = false;
            return Cue.Recharge;
        }

        /// <summary>Dev: plays now, however it lies.</summary>
        internal void Force(float seconds) { left = seconds; ready = false; empty = true; }
    }
}
