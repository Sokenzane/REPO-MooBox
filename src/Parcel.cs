using System;

namespace MooBox
{
    /// <summary>A recording on its way from another player, put back together piece by piece.</summary>
    internal sealed class Parcel
    {
        internal const int Piece = 3000, Largest = 5 * Dsp.TapeHz + Dsp.TapeHz / 2;
        internal readonly int Mark;
        internal readonly bool Cow;
        readonly byte[] data;
        int got;

        Parcel(int mark, bool cow, int length) { Mark = mark; Cow = cow; data = new byte[length]; }

        /// <summary>Null when the announced size makes no sense.</summary>
        internal static Parcel Open(int mark, bool cow, int length) =>
            mark == 0 || length < 1 || length > Largest ? null : new Parcel(mark, cow, length);

        /// <summary>Pieces arrive in order. False: this one doesn't fit, forget the parcel.</summary>
        internal bool Add(int at, byte[] piece)
        {
            if (piece == null || piece.Length == 0 || at != got || piece.Length > data.Length - got) return false;
            Buffer.BlockCopy(piece, 0, data, got, piece.Length);
            got += piece.Length;
            return true;
        }

        /// <summary>The whole tape, or null while pieces are missing or if it was damaged.</summary>
        internal byte[] Content => got == data.Length && Dsp.Mark(data, Cow) == Mark ? data : null;
        internal bool Full => got == data.Length;
    }
}
