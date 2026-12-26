using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace MooBox
{
    [BepInPlugin(Guid, "MooBox", Version)]
    [BepInDependency("REPOLib", BepInDependency.DependencyFlags.HardDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "Sokenzane.MooBox";
        public const string Version = "1.0.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);
            Clip.Prepare();
            var go = new GameObject("MooBox.Runtime") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Net>();
            go.AddComponent<Recorder>();
            go.AddComponent<DevMenu>();
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo("Moo Box " + Version + " loaded.");
        }
    }

    internal static class ModConfig
    {
        internal const string Voice = "Voice", Moo = "Cow";
        internal static ConfigEntry<bool> Enabled, Record, PlayTapes, DevMenuEnabled;
        internal static ConfigEntry<int> PriceK, Tickets, MaxOwned;
        internal static ConfigEntry<float> Volume, Seconds, HearRadius;
        internal static ConfigEntry<string> Style, DevMenuKey;

        internal static bool Cow => Style.Value == Moo;
        internal static float LongestTape => Seconds.Value;

        public static void Bind(ConfigFile f)
        {
            ConfigEntry<int> I(string s, string n, int v, int min, int max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<int>(min, max)));
            ConfigEntry<float> F(string s, string n, float v, float min, float max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<float>(min, max)));

            Enabled = f.Bind("1. General", "Enabled", true, "Sell the moo box in the shop. Every player needs the mod. Takes effect after a game restart.");
            Volume = F("1. General", "Volume", 1f, 0f, 1f, "Volume of the moo boxes on this computer.");

            PriceK = I("2. Shop", "PriceK", 1, 1, 20, "Price in the shop, in thousands. $1K is the lowest price the game allows. Takes effect after a game restart.");
            Tickets = I("2. Shop", "Chance", 2, 1, 6, "How often the shop has a moo box: 1 is rare, 2 is about one visit out of three, 6 is most visits. Never more than one per visit.");
            MaxOwned = I("2. Shop", "MaxOwned", 4, 1, 10, "Most moo boxes the team can own at once. The shop stops offering them after that.");

            Record = f.Bind("3. Recording", "Record", true, "Hold the interact key with a box in hand to record a sound with your microphone.");
            Seconds = F("3. Recording", "Seconds", 3f, 1f, 5f, "Longest recording, in seconds.");
            Style = f.Bind("3. Recording", "Sound", Voice, new ConfigDescription("How your recordings sound. Voice: your voice, stuck in the tin. Cow: the cow says it.", new AcceptableValueList<string>(Voice, Moo)));
            PlayTapes = f.Bind("3. Recording", "PlayRecordings", true, "Hear the sounds recorded by the players. When off, every box moos on this computer.");

            HearRadius = F("4. Monsters", "Radius", 5f, 0f, 30f, "How far monsters hear the box, in metres. 5 is what the game uses for a player's voice, 0 makes the box harmless. The host's setting is used.");

            DevMenuEnabled = f.Bind("5. Dev", "DevMenuEnabled", false, "Host test menu.");
            DevMenuKey = f.Bind("5. Dev", "DevMenuKey", "NumpadMultiply", KeyChoices.Describe("Opens the test menu (also reachable from the Sokenzane Dev Hub, F9)."));
        }
    }
}
