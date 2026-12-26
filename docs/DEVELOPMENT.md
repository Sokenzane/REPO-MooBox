# Moo Box: how it works

## Build and test

- `scripts/build.ps1` builds and installs into the local "Taxman Dev" profile. Elsewhere: `dotnet build MooBox.csproj -p:REPOManagedDir=… -p:BepInExCoreDir=… -p:REPOLibDir=…`.
- `dotnet run --project tests -c Release [voice.wav]` checks the sound, the mechanism and the network parcels without the game, and writes the sounds to `out/`.

## Files

| File | Role |
|---|---|
| `MooPrefab.cs` | Copies a vanilla grenade, strips it, registers "Item Moo Box" with REPOLib |
| `ShopDraw.cs` | At most one box per shop visit, without lowering its odds |
| `Model.cs` | Loads the mesh and atlas from `assets/` |
| `MooItem.cs` | One box: host logic, monsters, which tape is inside |
| `Flip.cs` | The mechanism (turned over, choked, recharged), no Unity in it |
| `CowLook.cs` | Eyes, ears, mouth, lamp and sounds |
| `Recorder.cs`, `Mic.cs` | The interact key, the texts on screen, the microphone |
| `Dsp.cs` | The tin's sound, recording clean-up and compression, no Unity in it |
| `Tape.cs` | Recordings in memory, by item name |
| `Net.cs`, `Parcel.cs` | Photon event 182, tag `MooBox/1` |

## Facts to keep in mind

- A player's voice alerts monsters with `EnemyDirector.SetInvestigate(position, 5)` once a second. The box does the same, on the host.
- The grenade's `ItemToggle` also answers to the interact key, so it is disabled in `MooItem.Awake`.
- In multiplayer the game keeps the microphone open in a looping 1 s clip (`MicWrapper.mic`). The mod reads that clip and never starts or stops the device then. Alone, it opens the device itself while the key is held.
- An item is named ("Item Moo Box/2") a moment after `Start`, and has no name in the shop. The name stays from level to level, so tapes are kept under it. Clients ask the host for the tape once the name is known.
- A recording is 11 kHz mono, 8 bits (µ-law): about 33 KB for 3 s, sent in 3000-byte pieces every 0.06 s.

## The moo

`python tools/moo_sound.py 0924.flac assets/moo.wav` makes the moo out of a CC0 recording (see `THIRD-PARTY.md`). `Clip.MooSeconds` must match its length; the tests check it.

## Model

`python tools/blender/bake.py 1024 24` (needs `bpy`) writes `assets/`; `view.py out.png` draws the result. Icon: `tools/icon/icon.py`.
