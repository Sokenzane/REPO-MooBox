using System;
using System.Collections.Generic;
using static MooBox.DevCommand;

namespace MooBox
{
    // The same commands, for the Dev Menu's F9 window. The "Status" line is shown all the time there.
    internal sealed partial class DevMenu
    {
        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Blocked() => !GameManager.instance || !PlayerAvatar.instance ? Lang.T("Start a run first.", "Lance d'abord une partie.")
                : !SemiFunc.IsMasterClientOrSingleplayer() ? Lang.T("Host only.", "Hôte seulement.") : null;
            Dictionary<string, object> Line(string id, string category, int row, Func<string> value = null, Action<int> change = null) =>
                Make(id, category, () => Rows[row], () => status = Run(row), value, change, null, Blocked);

            yield return Line("spawn", Items, 0);
            yield return Line("play", Actions, 1);
            yield return Line("test-sound", Actions, StyleRow, () => StyleName, _ => NextStyle());
            yield return Line("moo-back", Actions, 3);
        }

        internal IEnumerable<string> Info()
        {
            if (PlayerAvatar.instance) yield return Run(4);
        }
    }
}
