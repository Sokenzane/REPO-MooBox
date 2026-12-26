<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-MooBox/main/icon.png" alt="" width="160">
</p>

# Moo Box

**Adds a cow in a tin. Turn it over and it moos. The monsters hear it too.**

It does nothing useful. It costs $1K, it fits in an inventory slot, and you can record your own voice in it.

Every player needs the mod. The host's settings are used for the shop and the monsters.

## How to use it

1. Buy it in the shop ($1K). It is there about one visit out of three, never more than one at a time.
2. Pick it up and turn it upside down with the game's rotate button (**right click** by default). It moos.
3. Stand it up again before the next moo. Turn it back too early and it chokes.

## Record your own sound

- Hold the box and **keep E pressed** to record up to 3 seconds with your microphone. Let go to stop.
- Turn it over: your sound comes out as if it were stuck in the tin. Everyone hears it.
- **Tap E** to go back to the moo.

Each box keeps its own sound until the end of the run. You can't record in the shop, but you can try the moo there.

## The monsters

They hear the box the way they hear a player talking: within 5 m, once a second for as long as it sounds. A Hunter may well shoot at it, and at whoever is holding it. Unlike your voice, the box also attracts them when you play alone.

<details>
<summary>Voice or cow: two sounds for recordings</summary>

The `Sound` setting picks how your recordings come out.

- **Voice** (default): your own voice, small and nasal, through the holes of the tin.
- **Cow**: the box's reed says it, so a cow seems to speak your words.

It applies to the recordings you make from then on.

</details>

<details>
<summary>Your microphone and your recordings</summary>

- The mod only listens while you keep E pressed with a box in hand. A red light blinks on the box, for everyone to see.
- It uses the microphone chosen in the game's options.
- In multiplayer the other players still hear you live while you record, as usual.
- A recording is sent to the players of your game and kept in memory. It is never written to a file, and it is gone when you go back to the main menu.
- If you don't want to hear what others record, turn off `PlayRecordings`: every box moos on your computer.

</details>

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx and REPOLib. By hand, copy `MooBox.dll` into `BepInEx/plugins/`.

## Configuration

All settings are in the BepInEx config (REPOConfig shows them in game).

<details>
<summary>All settings</summary>

| Section | Settings |
|---|---|
| General | Language, Enabled, Volume |
| Shop | PriceK (1), Chance (2), MaxOwned (4) |
| Recording | Record, Seconds (3), Sound (Voice), PlayRecordings |
| Monsters | Radius (5) |
| Dev | DevMenuEnabled, DevMenuKey (NumpadMultiply) |

Enabled and PriceK take effect after a game restart. $1K is the lowest price the game allows.

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, and it applies right away. The item's name in the shop follows the setting too.

</details>

<details>
<summary>Host test menu (off by default)</summary>

The host test menu (numpad *, or through the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) (**F9**)) can spawn a box in front of you, play the nearest one, put a test sound in it without a microphone, and give it its moo back.

</details>

<details>
<summary>How it is built</summary>

The mod ships no Unity asset bundle. At startup it copies one of the game's grenades (for its physics, inventory slot and networking), removes the grenade's behaviour and looks, puts the cow in, and registers the copy as a new item through REPOLib. The moo is a recording of a real moo box, and players' recordings go through a model of the tin. See `docs/DEVELOPMENT.md` in the source.

</details>

## Credits

The moo is a recording of a real moo box, ["Moo Box"](https://bigsoundbank.com/moo-box-s0924.html) by **Joseph Sardin** on BigSoundBank, in the public domain (CC0). It was made longer and rounder for this mod.

## AI disclosure

This mod was made with generative AI. The code, the texts, the 3D model and the sound effects other than the moo were made by Anthropic's Claude. Sokenzane designed, directed and tested it.

## Source and license

Source code: [github.com/Sokenzane/REPO-MooBox](https://github.com/Sokenzane/REPO-MooBox). MIT license. Made by Sokenzane.
