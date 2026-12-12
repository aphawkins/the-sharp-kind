# Bubble Bobble Port Plan

How Bubble Bobble becomes the third game in The Sharp Kind, beside Elite and
Stunt Car Racer. This is the developer's plan and progress record: tick a box
when the item is done and its verify step passes. Players want
[bb-readme.md](bb-readme.md).

This file keeps only what the next piece of work needs. Each class's header
comment is the full record of how its routine works and what it gets wrong.
Earlier, longer versions of this plan are in git history.

## 1. Scope and rules

**Goal.** A faithful C# translation of Taito's 1986 arcade Bubble Bobble, in
two renditions that play the same game. The 8-bit rendition is the C64 look
and sound. The 16-bit rendition is the arcade look and sound.

**Faithful to the arcade** (2026-10-14, see [decisions.md](decisions.md)).
Where the arcade and the C64 differ, the arcade wins. This supersedes the rule
"Faithful to the C64, not the arcade", under which sections 4 and 5 were done.

**The golden source** is the `src/` directory of
[aphawkins/bublbobl](https://github.com/aphawkins/bublbobl): a disassembly of
all four processors, byte-exact against the MAME `bublbobl` set (Japan, Ver
0.1). It is checked out at `C:\code\github\aphawkins\bublbobl`, written below
as `bublbobl/`. Its `notes/` are a summary and lose when the two disagree.

**The C64 reference** is [zaidka/rebb64](https://github.com/zaidka/rebb64),
checked out at `C:\code\github\zaidka\rebb64` and written below as `rebb64/`.
It is the reference for the 8-bit rendition's art and sound only. Until
section 6 replaces a C64 routine, that routine and its captures stay as they
are.

**In scope:** 100 rounds, two players, bubbles, enemies, items, EXTEND, the
secret rooms, the boss and the endings, scoring, sound, both renditions.
**Out of scope:** hardware emulation in the game (video, YM2203, YM3526,
cycle accuracy), the watchdog, the ROM and RAM self-tests, the tamper trap,
coin lockout, the handshake between the processors, and the other ROM
versions (Ver 0.0 and the US sets).

**Licence.** `rebb64` has no licence file and holds Taito and Firebird
material. Andy decided the port ships the derived assets in this repo. Revisit
before any wider release. Whether the repo also ships assets taken from the
arcade ROMs is open (section 7).

**Standing rules**

- Copy Elite (`EliteSharp.Renditions.EightBit` especially), not Stunt Car
  Racer.
- SharpKind changes under you. Pull and rebuild first. After changing
  anything under `src/useful/`, run Elite's and SCR's full suites too.
- One assembler routine becomes one C# method. Its comment gives the CPU and
  the address: `main:$1A2B`, `bank2:$9C40`, `sub:$0F10` or `mcu:$F8F1`.
- Bytes wrap on purpose; never widen to `int` to avoid a wrap. Test each axis
  of a distance separately (see [decisions.md](decisions.md)).
- Keep the Z80's parallel tables until the game is verified. This is a
  deliberate exception to "derive don't store". The 6502's parallel arrays
  (`EntityTable`, `ObjectTable`, `PlayerTable`) stay until their routines are
  replaced.
- Never tune a constant to make a result look right. Never invent behaviour.
  If a routine is unclear, stop and ask.
- **Name things from what the code does**, not from a label or a note. This
  holds for `bublbobl/` as it does for `rebb64/`, whose comments and labels
  are often wrong. Known cases there: `$5D`/`$5E` are item timers, not a
  bubble timer. `$A824` is the blow reload, not invincibility. `$54` holds
  EXTEND letters, not powerups. `$0D02` is a player touching a bubble.
  `$EE62`'s "player below" means above. `baron_von_blubba` (`$10D3`) is not
  the Baron; he is types `$2E`/`$30` at `$1473`.
- Things that stay out (see "Out of scope") get a short note in the
  translation, not code.
- Say what an item covers before starting it. Do not commit; Andy commits. UK
  spelling. `dotnet test` is blocked in the sandbox, so run the test
  executables in `bin/` directly.

## 2. Tools and proof

- **Build the arcade reference:** `python tools\build.py` in `bublbobl/`
  assembles every source and compares the result with the MAME checksums. It
  needs the ROM images, which are never committed, and GNU Binutils in WSL
  (`bublbobl/EXTRACTION_PLAN.md`, section 5). The built set is in
  `bublbobl/build/roms/bublbobl/`.
- **MAME:** `mame.exe` is not on `PATH`. `bublbobl/config.local.toml` holds
  its directory (`MAME_DIR`). `bublbobl/tools/trace.py` plays scripted
  scenarios with cheats (a round, a special item, the boss) and takes RAM
  snapshots.
- **The arcade oracle.** Two stages:
  - **A. MAME and Lua** (first). `bublbobl/tools/capture.py` replays a run
    recorded by `trace.py` in MAME, with no debugger. `capture.lua` taps the
    main CPU's reads and writes, and brackets a routine from its first opcode
    to its return. Each line of the capture gives the registers at entry and
    exit, and every RAM byte the routine read or wrote, before and after. It
    drops a bracket that the IRQ handler (`$044D`) ran inside.
    `--poke N:ADDR=VALUE` is an intervention at the N-th entry. It is exact
    and needs no new emulator. It is slow (about 30 s a run), it runs outside
    the test process, and it can bracket only code in the fixed ROM. The
    tests read the lines with `Oracle/ArcadeCapture`.
  - **B. An in-process machine** (before step 4 of section 6). `CpuZ80` in
    `SharpKind.Emulation`, with the MCU as a 6801 or as a high-level model,
    and a `BublboblMachine` that runs the rebuilt ROMs. It has the shape of
    `Rebb64Machine`: `Bracket(entry, exit)`, fast and steady. It needs a Z80
    core with tests (ZEXALL), and three processors kept in step.
- **Golden captures** are how behaviour is proved. Bracket a routine, record
  the bytes it can touch before and after, and replay every line through the
  port byte for byte. The captures live in
  `src/bb/test/BubbleBobbleSharpLib.Tests/*/Captures/`.
  - Any write into the machine is an intervention. Say so in the test header.
  - Tests that need the ROMs skip when the ROMs are absent, so CI still runs
    the captures.
  - A C64 capture proves nothing about the arcade game. Delete it with the
    class it proves.
- **The order in the frame.** The main CPU, the sub CPU and the MCU all start
  work at vblank, and they overlap. `bublbobl/notes/frame_order.md` records
  the order measured in MAME. The closest order for one loop is the MCU, then
  the sub CPU, then the main CPU. It cannot reproduce the overlap (section 7).
- **Golden frames** (`SharpKind.GoldenFrames`) catch the port changing
  itself, one set for each rendition. They do not prove it matches the arcade.
- **The C64 tools**, for the routines not yet replaced and for the 8-bit
  rendition's art:
  - `cc65` at `%USERPROFILE%/cc65/bin` (not on `PATH`). `make verify` in
    `rebb64/build/` proves the image byte-exact.
    `make release TSCRUNCH=C:/code/github/tonysavon/TSCrunch/bin/windows_amd64/tscrunch.exe`
    builds the runnable `rebb64.prg`.
  - VICE, through the `vice-drive` skill (`.claude/skills/vice-drive/`).
  - `Rebb64Machine` (in the BB tests' `Oracle/`, 2026-09-29) runs
    `rebb64-raw.prg` (path in `$REBB64_PRG`, else
    `C:/code/github/zaidka/rebb64/build/`) on the 6502 of
    `SharpKind.Emulation`. `Bracket(entry, exit)` takes all of RAM at a
    routine's entry and exit, with the CIA timer bytes that `$E9EA` mixes in
    (`Capture.Timer`, replayed through `ScriptedRandomSource`). The IRQ's
    once-a-second tick (`$06C6`) can land inside a bracket.

## 3. Shape

```
src/bb/libs/BubbleBobbleSharp.Abstractions/            contracts and view models (arcade terms)
src/bb/libs/BubbleBobbleSharpLib/                      the game: the translation
src/bb/libs/BubbleBobbleSharp.Renditions.EightBit/     C64 look and sound (exists)
src/bb/libs/BubbleBobbleSharp.Renditions.SixteenBit/   arcade look and sound (new)
src/bb/apps/BubbleBobbleSharp/                         entry point
src/bb/test/BubbleBobbleSharpLib.Tests/
```

- As in Elite, the game builds a **model** and the rendition **draws** it
  (`IView<TModel>`, `IViewSurface`). No rendition holds game state.
- **The models carry arcade values:** positions on the arcade playfield (256
  pixels wide), arcade round numbers and layout data, arcade entity, item and
  animation identifiers, and arcade sound command IDs. Each rendition maps
  them to its own art and sound.
- **Four processors become one loop.** The main Z80 is the core of
  `BubbleBobbleSharpLib`. The sub Z80 (round walls and hit tests) is
  translated into the same loop, at the place in the frame where its results
  are read. Each MCU job that affects the game is a small service, run in the
  MCU's job order (`bublbobl/notes/mcu_shared_ram.md`). The sound Z80 is not
  translated: the game sends sound command IDs.
- **Randomness** goes behind `IRandomSource`. The EXTEND letter is not random:
  the MCU counts `FC7C` modulo 6 at each vblank (`mcu:$F8F1`), so it is a
  frame counter.
- **The 8-bit rendition** declares 320x200. A table maps each arcade entity,
  item and animation to a C64 sheet frame, and each arcade sound command to a
  SID song or effect. A command with no mapping is a gap that the startup
  check reports, as `ViewRegistry` does for views. The arcade rows map to the
  C64 layout in the rendition; the game does not change.
- **The 16-bit rendition** declares 256x224. The arcade palette is RGBx_444,
  which is the 16-bit tier's colour budget (`AssetColourBudget.ChannelBits` =
  4). It draws frames from sheets made from the extracted graphics. It does
  not copy the arcade's video RAM and object hardware.
- **Arcade sound** for the 16-bit rendition is a generic FM synthesiser in
  `SharpKind.Audio`, which plays the patches and sequences decoded in
  `bublbobl/` (2026-10-17 in [decisions.md](decisions.md), `bublbobl/PLAN.md`
  section 3.5).
- Each `.cs` file starts with the three-line header in any existing file.
- The C64 assets come from `tools/bb/export-csharp-assets.py`, which imports
  rebb64's own converters. The arcade assets come from
  `tools/bb/export-arcade-assets.py` (new), which reads a ROM directory.
  Re-running either over unchanged input must reproduce every asset byte for
  byte. The arcade level, enemy and item data belong to the game, not to a
  rendition, and both renditions use them.

## 4. Done: the C64 translation

Done under the old rule, from `rebb64/`. Section 6 replaces these classes with
arcade translations, one subsystem at a time. Each line names the classes.
[bb-conversion-notes.md](bb-conversion-notes.md) has the detail.

**Scaffolding, assets and the static screen**

- [x] Three-assembly split, rendition loader, config, `N` debug key for the
      next level (goes when the front end arrives).
- [x] Sprite engine in `SharpKind.Graphics` (`SpriteSheet`, `SpriteAtlas`,
      `SpriteRenderer`, `SpriteAtlas.Grid`).
- [x] Assets: `levels.json`, `zones.json` and eleven `.tga` sheets, plus the
      Pepto palette (`palette.json`, with `c64-pepto-colodore.png` as its
      source). A sheet's pixels are C64 entry numbers; `MulticolourSheet`
      repaints entries 1-3 at draw time. Multicolour sheets are half width and
      are doubled when drawn.
- [x] `PlayfieldModel`/`PlayfieldView8Bit`: the level is the leftmost 32 of 40
      columns, 25 rows (ceiling and floor from `wrapOpenings`), with the two
      outer columns each side forced solid. `SidebarModel`/`SidebarView8Bit`:
      the decoration is drawn over those columns. Per-level colours from the
      `colors` byte (entry 01 = high nibble, 10 = low nibble, 11 = colour 5).
- [x] `HudModel`/`HudView8Bit`: columns 33 onwards; BCD scores with leading
      zeros blanked; lives as screen code `$1D`, carried in the font sheet.
- [x] Frame composed as `RenderLayer`s: level, decoration, players, HUD.

**Players** (state 1 only)

- [x] `Input`, `PlayerTable`, `EntityTable` (eight slots: players 0-1, enemies
      2-7), `PlayerCell` (`$E9B8`), `SolidMap` (bit 7 solid, low two bits the
      bubble current), `PlayerModel`/`PlayerView8Bit` (`$1805`; now
      `SpriteModel`/`SpriteView8Bit`, all eight slots).
- [x] `PlayerFrame` (`$1CBD`, `$1E6C`, `$2162`), `PlayerMovement` (`$220C`,
      walk and `$222B` jump trigger), `PlayerJump` (`$23EA`), `PlayerDrift`
      (`$2483`/`$248D`), `PlayerSteer` (`$25F1`), `PlayerLanding` (`$2519`),
      `PlayerDescent` (`$EB48`), `PlayerFall` (`$257C`). Proved against VICE
      walk, jump and steer captures.
- [x] A level start must put `$8818` to `$FF` in all eight slots, or every
      mover reads the player as being in a bubble.

**Bubbles and enemies**

- [x] `BubbleBlow` (`$22E8`, `$2301`): a bubble appears three frames after
      fire. `EntityMover` (`$0E23`). `ObjectTable` is the eighteen slots.
- [x] `EnemyAiLoop` (`$0CF2`), `EnemyDispatcher` (`$0F48`-`$0F98`),
      `BubbleCollision` (`$105B`, `$1090`), `EntityTimers` (`$13BE`: clock,
      wobble, timeout pop), `BbRandom` (`$E9EA`).
- [x] The bubble current comes from the map: zone rectangles give it, every
      level's zone data ends in an implicit mirror (flipping 1 and 3), rows 0
      and 24 take `bubbleCurrent`, and other rows take the wall-bitmap byte.
- [x] `EnemySpawner` (`$1E2E`, `$39D2`), `SolidMap` row copy (`$3A6C`),
      `DiagonalMover` and wrap openings (`$EFC0`), `EnemyFrame` (`$1CBD` for
      slots 2-7) with every enemy class, anger (`$1D03`), and `Baron` (`$1473`).

**Items and scoring**

- [x] `FoodDrop`: a popped enemy flies (`$0B`), falls (`$0C`), becomes food
      (`$11`, one slot per frame) and waits `$C8` passes (`$12`). `Scores`
      (`$0400`-`$0405`, `$7C26`) does the 6510's decimal add, so `$A79A`'s
      out-of-table `$0A` scores `$10`.
- [x] `BubblePop` (`$E90E`'s vectors for types `$34`-`$40`): chain pops within
      `$18` pixels, lets caught enemies out dead, gives EXTEND letter bits,
      runs the pop frames, and scores a chain once it stops (`$E97F`).
- [x] `LevelItems` (`$2B31`, `$1578`, `$2CB7`, `$06C6`): a bonus food and a
      special item per level, shown and hidden on a timer in seconds.
      `ItemEffects` (`$2D65`): the candies, rings, crystal and effect 0.
      `Rings`: ten points per walk step, drift step from a jump, or bubble.

## 5. The C64 translation's steps

The record of the C64 translation, made under the old rule. It is kept until
section 6 replaces each class. Each item ends with how it is proved.

- [x] **1. Run the game loop.** `GameLoop` calls every translated routine in
      the reference's order; `BubbleBobbleMain` holds it, and the HUD shows
      `Scores`.
      - Level start (`$09DC`-`$0A05`): map, enemy spawn, players, and
        `LevelItems.Setup` (level 100's are `BossFight`'s).
      - A pass (`$0A07`): `$1578`, `$0A28`, `$E90E` pop, `$0CF2`, `$13BE`,
        `$2CB7`; `$06C6` every 25 passes; then `$1CBD`, enemies then players.
      - **The game ticks 25 times a second.** The IRQ runs `$1CBD` on
        alternate frames, so `TickRate` is 25; at 50 the app ran the players
        at double speed. The main loop's pass is three frames, not two: see
        section 7.
      - `BubbleCollision`'s `$AB81` read runs on into `$AB89` for enemy
        states 8 and 9, which play reaches; those image bytes are now in its
        table. Nothing reaches beyond `$AB92`: the class is a state of 1 to
        9 or what `RiseCounter` kept of one (reasoned in `BubbleCollision`).
      - Gaps, named in `GameLoop`: `$0BED`, `$0AAB`, `$32C1`, the level timer
        and level completion. **Taking a special item whose effect is not
        translated throws and stops the app** (item 6), by the loud-gap rule.

      Verified: `GameLoopTests` runs every level for 3,000 passes with a
      scripted stick, and the only thing allowed to stop a run early is a
      named untranslated routine. In the app, level 1 plays through a key
      script to a clean exit.
- [x] **2. Draw what moves.** Found so far, and split into steps:
      - [x] **2a. The render pass's own state changes.** `BubblePop` now also
        has `$7BD4` (a blown bubble, `$16`, becomes `$00`) and `$3CB2` (a
        caught enemy's hardware sprite, slot 2 onwards, follows its bubble
        with the frame in `$AA42`). So `$AA42` after a capture is a sprite
        frame, and `BubbleCollision`'s `$AB81` table is caught-enemy frames,
        not scores. Proved by hand in `BubblePopTests`.
      - [x] **2b. Enemies and caught enemies**, through `$1805`: the hardware
        sprite path, for slots 2-7 as well as 0-1. The pointer is
        `(Frame & $1F) + $8598`, in the VIC bank at `$4000`.
        - [x] **Where the enemy art is.** `EnemySpawner`'s `$8598` table is
          indexed by state (class + 2), so its first two bytes (`$03`, `$0F`)
          are never an enemy's; the enemy bases are `$73`, `$7F`, `$8B`,
          `$97`, `$9F`, `$AB`, `$B3`, `$BB`. Measured over the whole port (every
          level, three seeds, 3,000 passes, the `GameLoopTests` stick), every
          enemy pointer in every state (walking `$02`-`$09`, caught `$0A`,
          popped `$0B`/`$0C`, food-bound `$11`) lies in `$73`-`$BF`, all
          inside `sprites-game.tga` (`$60`-`$C0`). No per-level sprite set is
          needed. Caught enemies (`$0A`) only showed pointer `base + 0`.
          Food (`$12`) uses `$F4`-`$F9` from base `$F2`: `$7C80`-`$7E7F`,
          which `$2921` fills at run time, so food waits for `$2921`. Not
          reached by the run: the Baron (`$1473`), since the hurry-up is
          untranslated.
        - [x] **Draw all eight slots.** `PlayerModel`/`PlayerView8Bit` are
          now `SpriteModel`/`SpriteView8Bit`: pointer `(Frame & $1F) +
          SpriteBase`, less `$60` for the sheet column, drawn 7 down to 0.
          `GameLoop` gives the players their `$60` base (`$451E`). `$1822`'s
          flash is in: a slot below state `$11` with `$8728` running takes
          `$8570` (`$47B5`: 5, 3, then 10 for every enemy), so an angry enemy
          is light red. A pointer outside the sheet is not drawn, which today
          is only food (a gap until `$2921`). Proved by hand in
          `SpriteModelTests`/`SpriteView8BitTests`; smoke-tested in the app
          (level 1's enemy drawn on the top platform). Still open: the
          Baron's pointers, and whether `$182F`'s store back to `$8520`
          matters (does any routine leave a frame above `$1F`?).
        - [x] **Proved against VICE.** `Views/Captures/sprites-level-1.txt`
          (54 cases) holds the players, class 0 walking, a caught enemy
          (pointer `$7E`), popped enemies (`$0B`/`$0C`), and every other class
          walking. `SpriteView8BitGoldenTests` matches every opaque pixel, and
          `$1805`'s registers. Level 1 has only class 0, so the other classes
          are an intervention: `$8598` was written for slots 2-7 before each
          pass. The protocol: bytes at `$1843` (`$1805`'s `rts`), then the frame
          at the next `$1805`. The sprite registers have held for a whole frame
          by then, and they read the same at both stops in every sample.
          The capture found one bug:
          - **`$D015`, not `$B2`, decides whether a sprite is seen.** A caught
            enemy's `$B2` is zero while it rides its bubble, and the C64 draws
            it. The port hid every state-0 slot, so it never drew caught
            enemies. `$D015` is now game state (`EntityTable.SpriteEnable`):
            `$09CD` sets all eight bits, `$142E` toggles a caught enemy's bit
            (the flicker, translated in `EntityTimers`), and `$3D91` sets it
            again at the pop (`BubblePop`). An empty slot stays off screen
            because it is parked at Y `$15`, inside the top border.
          The only mismatches were sprites under a lower-numbered one: three
          were slot 4 under slot 3's food, which the port cannot draw until
          `$2921`. Not captured: the flash colour (`$8728`), and the other
          `$D015` writers (`level-transition.s`, `render-screen.s`,
          `special-enemies.s`), which are not translated.
      - [x] **2c. Bubbles and pop frames**, drawn as software sprites. Each is a
        3x16 character-column graphic (12x16 multicolour pixels) and a mask,
        composed as `(background AND mask) OR graphic`, in the level's
        character colours (as `MulticolourSheet`).
        - `$E779` (types `$00`-`$14`): entry `typex2 + $A9C4` in
          `$AA54`/`$AA8E` (graphic) and `$AAC8`/`$AB02` (mask). Entries 0-11,
          the plain bubble, point into `$8000`, so their graphics are in
          `bubble-masks.tga`, one bit per pixel, read in pairs. Entries 12
          onwards are in `software-sprites.tga` (16-row strips of 4-pixel byte
          columns). Masks for entries 12-43 cycle `$83C0`-`$8450` by `$A9C4`.
        - Pop frames (`$3CE5`): `$AB41`/`$AB49` indexed by `$A9C4` or 4 (the
          later frames), with one mask, `$8260`, for all three columns. The
          graphics are at `bubble_anim_masks` in `sprites2-tables.s`, which is
          not exported yet.
        - Position: the box's left is `$DC x 8`; the graphic is pre-shifted by
          `$A9C4 x 2` inside it, so the art's left is `X - $14`, exactly, in
          every VICE sample. The first character row composed is screen row
          `$EE - 2` (`$AD22` is row 0) and the box builds upwards; the
          graphic's bottom row is at pixel `($A9D6 + 7) & 7` of that row.
        - The screen is double-buffered: record bytes at `$0A4B` and read the
          frame at the `$E90E` after next (see the proof below).
        - Type `$48` (wobble) and `$4A` draw nothing, so a wobbling bubble
          flickers.
        - [x] **Compose `object-sprites.tga`.** Done in
          `tools/bb/export-csharp-assets.py` (`export_object_sprites` and
          helpers): gets the ROM bytes with rebb64's own
          `convert_bubble_masks` (8x16) and `convert_software_sprites`
          (4x16), and parses the pop frames from `sprites2-tables.s`
          (`bubble_anim_masks`, `$8960`-`$8AFF`, 26 blocks of 16; frame k is
          three blocks at `+$20 + $30k`). Writes one 12x16 cell per entry
          (entries 0-43, then pop frames 0-7), all in a single row (index
          `i`'s cell is at x = `12i`). Per bit-pair, mask 11 keeps the
          background (index 0, transparent, regardless of the graphic - a
          masked pixel's leftover graphic data is normal and not reported);
          mask 00 takes the graphic (graphic 00 -> index 4, opaque black, a
          fifth colour-map entry that borrows canonical colour 0's RGB but
          keeps its own alpha). Any other mask value is reported, not
          guessed at - none occurred. Memory map: masks `$8000`; software
          sprites `$8F00`. Graphic pointers: entry e<12 `$8000+$30e`; 12-14
          `$9080`; 15-19 `$9110`; 20-23 `$9200`; 24-26 `$9480`; 27-31
          `$9510`; 32-37 `$9600`; 38-42 `$9720`; 43 `$9810` (each `+$30` per
          entry). Masks: e<12 `$8240+$30e`; e>=12
          `[$83C0,$83F0,$8420,$8450][e&3]`.
          - **Pop frames are composed without any mask.** `$3CE5`
            (`entity-state-tables.s`) points every pop frame's AND-mask
            operand at `$8260` for all three columns - which is entry 0's
            own third-column mask, entirely 11 (background), since entry
            0's small bubble never reaches that column. Composited through
            it, every pop frame would be blank. `bubble_anim_masks`' bytes
            only ever hold 0 or 3 per bit-pair, which decodes clean into a
            spinning-spark burst shape with no masking at all (0 ->
            transparent, 3 -> colour 3 directly) - checked by eye against
            all eight frames, not guessed. The AND/OR compositing that
            `sprite-composer.s`'s comments describe is a C64 technique for
            blending a sprite into an arbitrary sub-character screen row (it
            runs only for a few edge rows, decided by `OLDTXT`/`$A9D6`; most
            rows are a straight, unmasked copy) - not a general per-pixel
            transparency rule, so it need not (and for pop frames, cannot)
            be replicated literally for a standalone asset.
        - [x] **`BubblePop` records what it drew.** `Drawn` (a slot's index
          into `object-sprites.tga`, or `NotDrawn`) is computed from the type
          read at the start of `Step`, before that same call mutates it -
          since the screen shows the drawing made before `$0CF2` moves
          anything: `$00`-`$14` -> entry `typex2+$A9C4` (a `$16` becomes `$00`
          first, since `$7BD4` converts the type before drawing it); `$34`,
          `$3A`, `$3C` -> pop `0|$A9C4`; `$3E`, `$40` -> pop `4|$A9C4`; nothing
          for `$18`-`$22`, `$36`, `$38`, `$42`, `$48`, `$4A`, or any type not
          matched (item 2d's specials). Not renamed to `ObjectPass` - the
          rename is cosmetic and the class still steps the eighteen slots as
          it always did.
        - [x] **`ObjectsModel` and `ObjectView8Bit` draw the cells.** A new
          `RenderLayer` between the playfield and the sidebar - the sidebar
          only ever touches the level's outermost two columns, so the order
          between it and the objects does not matter; the hardware sprites
          (players, and item 2b's enemies) come after both. Position: the
          cell's left edge is `$DC x 8` (the entry is already shifted by
          `$A9C4 x 2` inside it); the bottom pixel row sits in character row
          `$EE - 2` at sub-position `($A9D6 + 7) & 7`, and the sixteen-pixel
          cell builds upward from there. Doubled horizontally through a
          `MulticolourSheet`, as every other multicolour sheet is.
        - [x] **Proved against VICE.** `Views/Captures/objects-level-1.txt`
          (level 1, no intervention: the stick blew bubbles and walked into
          one) holds 19 cases: types `$00`, `$02` and `$04` in every `$A9C4`
          and every `$A9D6` seen, and pop frame 4 (`$40`).
          `ObjectView8BitGoldenTests` matches every visible pixel. The capture
          found one bug: the port drew the cell at `$AA0C - $14`, which is
          right only for `$A9C4` 0, and was `$A9C4 x 2` pixels too far right
          otherwise. `ObjectsModel` now carries `$DC`, not `$AA0C`.
          Two traps in the capture protocol, both now in the test header:
          - **The screen is double-buffered** (`$D018` swaps `$41`/`$53`).
            The frame on show at a pass's `$E90E` was drawn in the pass
            before last, so pair the bytes at `$0A4B` with the frame at the
            `$E90E` after next.
          - **The picture starts at raster line 50, not 51** (`YSCROLL` is 2).
            With 51, every object reads one pixel too low.
          - Read the frame with the binary monitor's display command
            (`0x84`, C64 colour numbers). The text monitor's `screenshot`
            breaks the binary monitor's reply stream.

          Not captured: pop frames other than 4, and `$A9C4` 3 with `$A9D6`
          4 or 6. `$A9D6` is only ever even (`BubbleBlow` masks it with `$06`,
          `EntityMover` steps by 2), so odd values need no proof.
      - [x] **2d(i). The enemy shots and the Baron**, `$28`-`$32`, through
        their `$040C` vectors: `$3EFD`, `$E752`, `$3ED4`, `$E767` (the Baron)
        and `$3E77`. Their cells follow the pop frames in
        `object-sprites.tga`.
        - Every shot vector clears OLDTXT, so `BubblePop.DrawnSubY` is zero
          for a shot and `$A9D6` otherwise.
        - The Baron's picture takes bit 1 of `$597F`, which `$E90E` counts up
          every pass (`BubblePop.Counter`).
        - Proved against VICE: `Views/Captures/shots-level-1.txt`, an
          intervention (nothing on level 1 fires), matched pixel for pixel
          by `ObjectView8BitGoldenTests`.
      - [x] **2e. The level's items**, `$52`/`$53`, drawn in characters.
        `$2B31` copies each item's 32 bytes from `sprites_rom` (`$9AE0` +
        index x 32; `$A892` food, `$A8C1` special) into characters
        `$42`-`$45` and `$46`-`$49`. `$1844` (`L_1934`) writes them as a
        2x2 block at the level cell (`$4E`/`$50`), in column order. It
        writes the item's colour (`$5F`/`$60`, from `$A8E4`/`$A913`) to all
        four colour-RAM cells (`L_186B`). `$1578` puts the cells back when
        the item goes. `LevelItems` now holds `Art`, `Colour`, `Column` and
        `Row`, and `$2CB7`'s EOR 5 flash for a visible `$18`. `ItemsModel`
        and `ItemView8Bit` draw from `item-chars.tga` (exported by
        `export_item_chars`, blocks 0-`$39`). They draw in a layer just
        above the playfield, with entry 11 in the item's own colour and entry
        00 opaque black. **Proved against VICE:**
        `Views/Captures/items-level-1.txt` (level 1, food `$19`, no
        intervention) holds the bytes at `$0A4B` and the food's 16x16
        pixels from the screenshot at the next `$E90E`.
        `ItemView8BitGoldenTests` matches them pixel for pixel. The
        characters at `$4210` equal block `$26` of the export byte for byte.
        The special item and the `$18` flash are in
        `Views/Captures/items-special-level-1.txt` (an intervention: `$53`
        written with bit 7 clear), matched by `SpecialItemView8BitGoldenTests`.

      Verify: golden frames compared pixel for pixel with VICE screenshots
      (bytes at `$0A4B`, picture at the `$E90E` after next, raster line 50 as
      row 0), for a bubble in each shift, each pop frame, a caught enemy,
      each enemy class and the food. **Done (2026-10-17).** The pop frames
      (`$3C`, `$3E`, `$40` at every shift), every bubble type `$00`-`$14` at
      every `$A9C4`, and `$A9C4` 3 with `$A9D6` 4 and 6, are in
      `Views/Captures/pops-level-1.txt` (89 cases; an intervention writing
      a slot at `$E90E`, by `capture_objects.py`), all matching in
      `ObjectView8BitGoldenTests`; five more were covered by an enemy
      sprite and left out.
- [ ] **3. Players and enemies meet.** Split into steps once read. The plan
      had `$0AAB` as the death; it is not. `$0AAB` walks the eighteen object
      slots and pushes bubbles. A player dies at `$1D32`, the tail of `$1CBD`.
      - [x] **3a. `$0AAB`, a player pushing a bubble.** `BubblePush`, called
        at `$0A4B` between `$E90E` and `$0CF2`. A player in state 1 with frame
        0-3 nudges an object (state 0, type below `$24`) up to `$11` pixels to
        their right 4 pixels right. Frames 4-7 nudge one up to `$13` pixels to
        their left 4 pixels left. Both need Y within `$0D`. A bubble pushed
        into a wall goes back a column and snaps to the grid. Proved by hand
        in `BubblePushTests`. **Proved against VICE:**
        `Bubbles/Captures/push-level-1.txt` (622 passes, 21 pushes: each way,
        across a column, and a snap out of a wall each way, with `$A9D6` 0 to 6)
        matches byte for byte in `BubblePushGoldenTests`. It is an
        intervention: blowing into a wall pops the bubble at once, so every
        twelfth pass a plain bubble was written beside the player at `$0A4B`.
        Nothing outside the bytes compared changed but `$40`/`$41`, the
        routine's own pointer.
      - [x] **3a2. `$0AAB`'s lost player index.** The left arm, on an object
        row outside `$04`-`$1C`, branches to the loop with the row in Y instead
        of the player. `BubblePush` now keeps Y as the 6502 does and reads
        through `Peek`, which maps `$B2`-`$FF` and `$8520`-`$8527` to
        `EntityTable` and `ObjectTable`. So row 3 makes entity 3 the pusher for
        the slots left, and `dey` then gives entities 2, 1 and 0 a turn: the
        player can push one bubble several times in a pass. A read outside
        those arrays still throws. **Proved against VICE:**
        `Bubbles/Captures/push-offmap-level-1.txt` (896 passes, rows `$00`-`$03`,
        up to four pushes a call, columns wrapping to 255, and entity 3
        pushing) matches byte for byte. An intervention: see
        `BubblePushGoldenTests`. Two findings:
        - **`$08` does not catch the IRQ.** Four passes changed a player's
          frame or Y inside `$0AAB` with `$08` still, so a line is now also
          dropped if an entity byte changed, since `$0AAB` writes none.
        - **Row `$1D` crashed the C64** to `$0000` a pass after it was
          written, somewhere after `$0AAB`. The scene had the bubble at the
          player's Y but row `$1D`, which the game may never make. Not
          followed up; rows `$1D` and up are not captured.
      - [x] **3b. `$1D32`, death.** `PlayerDeath`, called by `GameLoop` after
        the players move, as the end of `$1CBD`. A player in state 1 with an
        enemy (slots 2-7, state 1 to `$0A`) within `$0B` pixels in both axes
        goes to state `$0E`. The point measured from is X + 2 and Y + 2, not
        + 1: the `cmp #$01` leaves the carry set, and a wrapped X carries one
        more into Y. `$5AFF` sends `$1CBD` to `$1D84` instead, which skips the
        test on every level but 99; only untranslated code sets it (the
        hurry-up at `$16CD`, `$370C`, `$F06D`, `$7EC1`), so the port always
        runs it. Item 4 must bring `$5AFF` with the hurry-up. Proved by hand in
        `PlayerDeathTests` and **against VICE**: `Players/Captures/death-level-1.txt`
        (1,232 calls on level 1 to game over, no intervention, four deaths,
        `$5AFF` zero throughout) matches byte for byte in
        `PlayerDeathGoldenTests`. A dying player stays in `$0E` until 3c.
      - [x] **3c. The dying and dead states.** `PlayerDying` (`$28A5`, state
        `$0E`) and `$28E8` (state `$0F`, a bare `rts`), dispatched by
        `PlayerFrame.Step`, which is `$1E6C`; any other state now throws there
        instead of being skipped. The first call sets `$86D8` to `$12` and
        `$8610` to `$20`. `$8610` counts down: `$1F`-`$00` spin (frame 0 or
        `$0C`-`$0E`), dropping 3 px a call if the player was caught in the air
        (`$87A0`/`$87F0` are not updated, so they fall through floors);
        `$FF`-`$C8` lie still (frames `$0F`-`$12`); 88 calls in all, then
        `$0F`. `$7F53`, called by `$045C`, clears `$86D8` again (3d).
        `PlayerFrame.Slot` is now `$1CDB`-`$1D21` for a player: `$1D03`'s extra
        call when `$8728` is set and bit 1 of `$08` is clear (item effect 0's
        flash, and a death's first pass), and slot 1 before slot 0. `$8638` on a
        player throws. Proved by hand in `PlayerDyingTests`, and **against
        VICE**: `Players/Captures/dying-level-1.txt` (four deaths on level 1, 352
        turns, no intervention, bracketed `$1CDB`-`$1D24` with `X < 2`) matches
        byte for byte. No captured death had `$8728` set.
      - [x] **3d. Lives and respawn, `$045C`/`$04BB`.** `PlayerRespawn`, called
        in the pass after `LevelItems.Collect` (`$0A1C`). A state `$0F` player,
        player 2 first, has `$7F53` reset the blow and rings, loses its
        `$5B7F` bit, and loses a life; with lives left it goes back to the
        start (`$A735`, Y `$DD`, frame `$A737`) with `$4A` passes of state
        `$10` in `$8688` (`TurnInterval`). `$290D` in `PlayerFrame`: colour
        EOR 5 and plays as state 1. `$16E4` with `$16EF` raised clears the
        anger of every free enemy when `$4A` is 2 or more. The HUD reads
        `PlayerTable.Lives`, three from `$0956`. Throws: the game over
        (`$04F0`: `$0409`, `$7BE8`, 3e) and a death on level `$63` (`$7F77`,
        7). Since modelled: the music restart (`$04A3`, step 8), the bonus
        round's state (`$5A7F`, `RoundState`), the level timer's restart
        (`$0504`, `LevelTimer.Restart`) and `$37C7` (`PlayerTable.BossBlow`).
        `$A783` and `$A813` feed arms the level's setup gates off.
        Proved **against VICE**: `Players/Captures/respawn-level-1.txt` (level
        1, one idle player, no intervention; three respawns bracketed
        `$04A0`-`$0A1F`, their 222 state `$10` turns `$1CDB`-`$1D24` with
        `X < 2`, and the fourth death's game over) matches byte for byte.
        `$8818` was not captured; the test holds it at `$FF`.
      - [x] **3e. Join and game over.**
        - [x] **Join, `$052A`.** `PlayerJoin`, straight after
          `PlayerRespawn`: a state 0 player with fire down gets four lives,
          state `$0F`, no score, and costs a credit (`PlayerTable.Credits`,
          `$AB`); the credits going negative shuts it (`$049D`). Player 2
          joins on Q. Proved **against VICE**: `Players/Captures/join-level-1.txt`
          (24 calls, an intervention: enemies zeroed, fire forced down at
          `$0530`, players put back to state 0 with junk in what the join
          writes) matches byte for byte in `PlayerJoinGoldenTests`, except
          the three calls where junk left the credits negative with the jump
          in place, which the game never does. `$AC`-`$AF` are held
          (`ExtraLifeStep`, `ExtraLifeByte`) for `$F1AC` (`ExtraLives`). The screen is not compared: the C64 blanks
          the joiner's lives row for one pass.
        - [x] **Game over for one player, `$04F0`/`$7BE8`.**
          `PlayerRespawn` ends a player whose lives go negative: `Round`
          (`$0409`), X and Y zero, state 0. The HUD says GAME OVER for lives
          below zero (`HudModel.IsPlaying`), and draws the credits (`$7B53`).
          Proved **against VICE**: `Players/Captures/gameover-level-1.txt`
          (eight calls, an intervention: dying players made, enemies zeroed,
          junk in SUBFLG, `$0409`) matches byte for byte in
          `PlayerGameOverGoldenTests`, which also checks where `$7BE8`
          wrote the text; the earlier respawn capture's fourth death now
          replays too. `HudView8BitTests` proves the text and the credits
          (positions from the capture, colours from the string data; colour
          RAM was not read).
        - [x] **Both states zero, `$0A64`.** `GameLoop.IsOver` (both player
          states zero) stops the passes and counts `$96` frames, 75 passes
          (`$0A99`-`$0AA5`); then `GameLoop.Finished`, and `BubbleBobbleMain`
          stops, since the front end (step 9) is what the C64 returns to.
          The check is after `$045C` in the pass, so a player who holds fire
          as the last life goes rejoins first. No VICE capture: the check and
          the constant are read from the byte-exact image
          (`a5 b2 05 b3 f0 2f` at `$0A64`, `a9 96 4c c8 7b` at `$0AA3`) and
          proved by hand in `GameLoopTests` and `BubbleBobbleMainTests`. The
          tune is `Song.GameOver` (step 8); the pause flag (`$37`, which stops
          `$1CBD`) is the loop running nothing after the game over.
        - State `$18`: `$28FA`, set only by `$34D3` (the bonus-round entry).
          It moves to step 6.
        - `$F1AC` (extra lives from the score, `$0A10`): `ExtraLives`, at the
          start of a pass. A life at 30,000, 100,000, 400,000 and on up the
          table at `$05B9`. The sound it asks for (`$F887`, preset 3) is
          not made, and the calls from the bonus rooms' loops (`$31A5`)
          are not made either. Proved by hand in `ExtraLivesTests`.

      Verify: a VICE capture of a respawn, a join and a game over (all done).
- [x] **4. Level flow.** Split into steps, each a work item in
      `work-items/`. The level clock and the hurry-up are both in `$1578`
      (its first half, `LevelItems.Update`, is done) and the IRQ at `$06AB`.
      - [x] **4a. Level timer.** `LevelTimer`: `$2A`-`$2D` and `$A9B1`, the
        start value (`$392A`: 30 s, 10 s at SUBFLG `$37`, 20 s from `$38`),
        the IRQ frame (`$06AB`: 50 frames a second, stopped by `$2B` of
        `$FF`, which stops the item timers too, and counting `$A9B1` down to
        zero) and the restart on a respawn or a game over (`$0504`, skipped
        when stopped or when `$2D` is negative). `GameLoop` runs two frames a
        pass. Proved **against VICE**: `Levels/Captures/timer-level-1.txt`
        (260 passes, replayed frame by frame, with `$A9B1`, `$2B` and `$2D`
        written by hand to reach the other runs of the clock) in
        `LevelTimerGoldenTests`, which also holds one natural respawn; and
        `restart-level-1.txt` (ten calls with `$2A`, `$2B`, `$2D` written) in
        `LevelTimerRestartGoldenTests`. `$A9B1` at zero is not compared:
        `$1694` (4e) makes it `$FF`. The round intro that sets `$A9B1` to 2
        is 4d's.
      - [x] **4b. The freeze.** `LevelFlow` (the second half of `$1578`, from
        `$15C9`): `$67` counts down a pass, the pass it reaches zero swaps the
        level's two background colours (`$1C`, `$1E`: EOR 7) and starts the
        clock at `$32`, and until then the pass stops short of the clock's
        tests. `EnemyFrame` skips an entered enemy in state 1 to `$0A`
        (`$1CF5`). The playfield, sidebar, bubbles and items are drawn in the
        live colours (`BubbleBobbleMain.ShowColours`, not tested). The setter
        (`$2F68`-`$2F7C`, which also stops the clock) is step 6. Proved
        **against VICE**: `Levels/Captures/freeze-level-1.txt` (130 passes, an
        intervention: the setter's writes at passes 10, 60 and 100) in
        `LevelFlowGoldenTests`, for the count, the colours, the clock and the
        enemies standing still.
      - [x] **4c. Level clear.** `LevelClear` (`$16DA`-`$1772`), run each pass
        while `$2A` is above zero. One enemy left makes it angry (`$16E4` with
        `$FF`, `EntityTable.SetAnger`). None left: the special item is called
        off (`$16FB`), the food seed `$58` becomes the roll (when it is
        negative) or `$2A` + 8 (`$1719`), every object but `$44`/`$46`/`$4A`
        is kept in `$AA42` and made a pop, `$2D` goes to `$FF`, `$2B` to `$32`
        and `$2A` to 9. `$68`, the bonus round due after the level (level 1,
        then 5, 10, 16 and 23: `$59BF`/`$59FF`, `$0688`), makes `$04`/`$38`-`$41`
        objects `$4C` and ends in `$3517` (step 7). The carry
        into the `$58` add is `$F1AC`'s last compare; it was clear in all 16
        VICE clears, and is taken as clear. `$58FF` (cleared) is the giant
        bubble's sweeps and `$69` the super bonus, both since modelled. Proved
        **against VICE**: `Levels/Captures/clear-level-1.txt` (17 clears, an
        intervention: `$4A` written 0 and the state junked) in
        `LevelClearGoldenTests`, with `$E9EA`'s timer byte recovered.
      - [x] **4d. Level complete and the next level.** `LevelEnd` (`$15E4`):
        on a cleared level (`$2D` negative) whose clock has run out, each
        player in the game, player 2 first, has to be playing or flashing from
        a respawn (state `$10`, which goes to 1 with the colour `$8570` and
        the flash saved at `$A813`); any other state holds it up a pass.
        Then `$21` is set, and `BubbleBobbleMain` takes the game on
        (`$0A6E`-`$0A96`, `GameLoop.EndLevel`): SUBFLG + 1, the round reached
        (`$0409`) for the players in the game, and the next `Start(next:
        true)`, which keeps the players' states, lives and scores. Level 100
        ends in `$A5B7` (step 7). Proved **against VICE**:
        `Levels/Captures/spawn-level-1.txt` (11 calls, an intervention: the
        clock and `$2D` written, the players' states, colours and flashes
        junked) in `LevelEndGoldenTests`; and `nextlevel-level-1.txt`
        (`$0A6E`, `$09DC` and the next first pass of a level 1 whose enemy
        count and bonus type were written 0) in `GameLoopTests`, for SUBFLG,
        the round and the players. Not done, and the reason step 4 does not
        carry a level 1 to 2 playthrough against VICE: the ROUND and READY!!
        screens and the hurry-up scroll (`$3AB8`) are drawing;
        the players are back at the start point when the level ends (it is
        not the nine seconds that move them: `$E554` glides them there after
        the scroll, below); and level 1's
        bonus round (`$3517`, step 7) comes first on the C64 (SUBFLG 0, 4, 9,
        15, 22).
      - [x] **4d+. The scroll to the next level.** `Levels/LevelScroll`
        (`$37C9`-`$385E`, from `$09A5` with the carry clear): the screen moves
        up a row a frame, two a pass, for 32 rows (3 more of the old level's
        bottom wall, 4 more of the new level's top wall, its 25), with the
        raster split (`$20`) giving the new level its colours from its wall
        down. The players hang where they were in dragons in bubbles (`$E4DF`,
        the IRQ turning the frame every 8 frames, `$0746`); nothing else moves.
        Then the next level is set up and its tune started (`$09DC`-`$09E5`),
        and the bubbles glide to its start points (`draw_animated_sprite`,
        `$E554`: a Bresenham line, `$E5C4`, a point a frame, both players at
        once; `Levels/BubbleGlide`) before it is played. The glide is proved
        **against the oracle** (`BubbleGlideOracleTests`: every point of four
        lines, flat and steep). The old level's items
        are characters on the screen and go up with it (the item and effect layers'
        `RenderLayer.Offset`, through `IGraphics.SetTranslation`), and so are its
        fire and water, which stand still while it scrolls; its bubbles are not,
        since `$2E79` clears every object and redraws before the scroll (all
        three seen in the oracle). An item that skips levels (`$7FB2`) scrolls
        through each one on the way (`$7FD4`-`$7FEE`: each level drawn and
        scrolled past, the last through `$09A5`), after the border and
        background flash red six times, ten frames apart, with the game paused
        (`$7FB8`-`$7FD1`; `Levels/LevelChange`). Proved **against
        the oracle**: `LevelScrollOracleTests`, every cell inside the
        decoration and the split at each even row of a level 1 to 2 scroll.
      - [x] **4e. The hurry-up.** `LevelEnd.HurryUp` (`$15E8`-`$15F4`, `$3AB8`):
        the first time the clock runs out, every enemy in state 1 to `$0A` is
        angry (`$16E4`), `$2D` becomes 1 and `$2A` 10. The scroll is a hold
        (`LevelEnd.HurryHold`): 114 IRQs with the game paused and the clock
        running, the text up a row a frame, song 9 at row 11 and its six
        flashes, the wait for its 86 frames to end, song 6, then on to row 0;
        `$2D` and `$2A` come after. Drawn from `D_ADB1` and `D_ADF9`
        (`hurry-chars.tga`). Proved **against the oracle**
        (`HurryUpOracleTests`: the length, the songs' frames, `$2B` after, and
        the text's row, colour RAM and backing at every IRQ).
        `LevelClear` also takes the READY!! text off (`$A9B1` 0 to `$FF`,
        `$1694`), which the sidebar layer stops drawing. Proved **against VICE**: three
        of the eight lines of `Levels/Captures/hurry-level-1.txt`
        (`LevelHurryGoldenTests`; an intervention: `$2A`, `$2D` and the
        enemies written).
      - [x] **4f. The Baron.** `LevelEnd.SpawnBarons` (`$1621`-`$1693`): with
        `$2D` above 0 the second time, the two object slots pop and the game
        waits for them (`$1AE8`, `$1B02`: `BubblePop.Update` until both are
        free); `$58` becomes `$FF`; each slot, player 2 first, gets `$A9D6`,
        `$A9C4`, `$AA30` and `$AA42` cleared and a column (`$A777`: 2 or 27)
        and row (`$A779`: 5 or 25) from two rolls; a player in the game has
        the slot popped again, and then a Baron there (`$2E`, `$30`);
        the clock stops (`$2B` `$FF`) with `$2A` from `$2C`, `$2D` 0. The last
        Baron to go (`$1490`, `Baron.Go`) starts the clock again at `$32`.
        Proved **against VICE**: the other five lines of the same capture,
        with the four rolls (`$1643`, `$1650`) and `$26`/`$27` replayed
        through `ScriptedRandomSource`; `$1490` by hand.

      Step 4 as a whole is proved piece by piece, not as one playthrough: a
      level 1 that ends with a bonus round on the C64 (`$68`) cannot be taken
      to level 2 until step 7, and the ROUND and READY!! screens and the
      HURRY UP! scroll are drawing. Nothing the routines keep in `$37` (the
      pause flag), `$58FF` or `$69` is modelled.

      Not in step 4: level 99's `$5AFF` and the ending (step 7); the bonus
      round's `$3517` and `$68` (step 7).
- [x] **5. Special bubbles and EXTEND.** Split into steps, each proved against the real game run on
      `SharpKind.Emulation` (see section 2, "The oracle"). The reference's names for all of this are wrong: the "enemy
      spawner" at `$0BED` makes bubbles, the "bounce path" is a strip of fire, and so on.
      - [x] **5a. The corner spawner, `$0BED`.** `BubbleSpawner`: every 22 passes, with an enemy left, a special bubble
        floats up from a corner where the bubble current flows in. `$3A6C`'s tail (`Configure`) patches `$0A38`, `$0C9C` and
        `$0CC2` from the level's `SpawnFlags`; most levels never spawn. The standard chooser makes a plain `$04` bubble or a
        `$06`/`$08`/`$0A` special one from a masked roll; the other chooser makes EXTEND letter bubbles (`$0C`-`$14`), from a
        seed kept in `$5BFF`. Nine levels, 150 calls each, and seven level set-ups match. Level 73 is proved too, now the level maps are the game's.
      - [x] **5b. The pop arms, `$3E02`, and the water.** `BubblePop.Arm`: a `$06` bubble starts `WaterFlow` (`$1B40`, run once
        a pass by the IRQ before `$1CBD`): eleven cells that fall, walk along a platform and drop off it, carrying (state
        `$0D`, `$284D`) any enemy or player they touch to the bottom, where an enemy drowns into food and a player is put on
        its feet. A `$0A` bubble becomes a bolt (`$26`) thrown the way the player faces, an `$08` bubble a fire drop (`$24`).
        The accumulator the 6502 carries between the tests is kept. Five streams and thirteen pops match.
      - [x] **5c. The special objects, `$0D4E`'s table.** `ObjectAi`: the fire drop (`$11B7`), which lands and lights a
        `FireStrips` strip (`$1319`, five at most, which burn for six timer steps and kill an enemy standing on them); the bolt
        (`$10D6`), which knocks out every enemy it touches; and the enemies' shot (`$28`), slow shot (`$2A`), boomerang
        (`$2C`) and thrown thing (`$32`), which had no AI until now, so nothing an enemy fired ever moved. A frozen level
        (`$67`) stops the table. Twelve scenes match.
      - [x] **5d. EXTEND, `$32C1`.** `ExtendBonus`: six letters give a life, clear the letters and end the level. The fanfare
        and the screen of fruit are not modelled, so the level clock does not run on through them.
- [x] **2d(ii). Draw the special bubbles.** `object-sprites.tga` gains the fire drop's four cells and the bolt (67-71);
      `effect-chars.tga` holds the water's and the fire's characters (`$1C`, `$1F`, `$40`, `$41`), drawn by `EffectsView8Bit`
      in a layer above the items. Types `$44`-`$4C` are made by steps 6 and 7 and are drawn with them. Not compared with
      VICE screenshots.
- [x] **6. The other special-item effects** (`$2D65`'s table, called with X the player). Done, and proved against the
      game with `Invoke` (the routine called directly at the first pass of level 1) where the effect only sets bytes:
      - [x] 1, 2, 21, 23, 25, 26, 27 (`$348A`-`$350C`): a bonus round is made due (`LevelClear.Schedule`: `$68`, `$69`, `$6A`);
        15 (`$2F68`): the freeze; 19, 28, 30, 31: a bare `rts`; 6 (`$A64D`): eighteen thunder shots (`PlayerTable.Shots`,
        `$A783`), which `BubbleBlow` (`$23B8`) blows as `$44` objects and `ObjectAi` moves as bolts (proved on two scenes).
      - [x] 20, 22 (`$7FA4`, `$7FA7`): three or seven levels on, no further than the last (`WorldEffects.SkipTo`,
        `GameLoop.SkipLevel`); the levels between are not set up, beyond the bonus rounds' schedule. By hand.
      - [x] 8 (`$2DD7`, `ScreenWipe`): the fire out and the water stopped (`$7BA6`), every object reset (`$2E79`), the level's two
        items hidden, and the wipe: a row every two frames from the bottom, the IRQ running on and `$045C` before each row, every
        cell inside the walls but `$10`-`$1E` made character `$FF` (a solid block, `$47F8`/`$4FF8`) and colour RAM `$0B`; then a
        player the water carries put on its feet and every enemy killed (`$2E61`). Proved against the game:
        `ScreenWipeOracleTests` (both screens and the colour RAM).
      - [x] 11 and 29 (`$2ECC`, `$35B0`, `SpriteShow`): the enemies killed (`$2E79`, `$2E61`), the six slots kept (`$2EEA`,
        `$4700`-`$4730`) and made a show of sprites built at `$7D00` after six flashes of the border and background, three
        frames apart. 11: six diamonds (`$A854`, state `$13`, `$2A18`) fly apart until slot 2 is above `$50`. 29: a giant of six
        (`$A877`, state `$14`, `$2A74`) swells and shrinks (`$D017`, `$D01D`) every fourth frame, and goes at a shrink once `$08`
        is `$3C`. `$2A3F` hands back every slot kept below `$11`. rebb64's `$A7B0` and `$A7BC` labels are the other way round.
        Proved against the game: `SpriteShowOracleTests` (the start, and every turn of the show to the hand-back).
      - [x] 24 (`$34A0`, the bonus round proper): `BonusRound.Start` sends every loose enemy into state `$16`
        (`EnemyTumble`, `$2785`: it drops through the platforms) and then `$17` (`$27CB`: it waits until a player is within
        `$10`, and then goes as food, entry `$0A`), and the players into state `$18` (`PlayerFrame.InBonusRound`, `$28FA`:
        flashing, and the state 1 turn run twice). `RoundState` carries `$5A7F` (the state a death or the level's end sees
        a player in: `$10`, `$18` in the round) and `$5ABF` (the state a released enemy takes: `$0A`, `$16`), which a level's
        start puts back. Proved against the game: `BonusRoundOracleTests` runs the effect and 900 turns of the slots.
      - [x] The giant bonus a cleared level drops when one of the bonus items set `$69` (`SuperBonus`, `$1750`, `$2ACB`): falls to
        `$C8`, scores `$69` for a player that touches it, drawn as the cake, the melon or the diamond. Proved against the game
        (`SuperBonusOracleTests`).
      - [x] 16, 17 and 18 (`$2F7D`-`$2F89`, `$2F8D`): the bonus room. `ItemRoom` clears the level of enemies and objects, places an
        item on every free 2 by 2 of its platforms (`Place`, `$2FAC`-`$3049`: two rows at a time from the top, for as many row
        pairs as `$2A` EOR the level comes to, mod 10), and gives the players thirty seconds to take them (each within `$10` of
        a player in state 1; 50 points each). With every item taken each player in the game is paid 100,000 (the one with the
        most, or a tie) or 50,000. The game waits in the routine and the IRQ goes on, so `GameLoop.RoomPass` runs the room's
        frames, the clock and the players. Proved against the game: `ItemRoomOracleTests` (every level's placement bar the
        level 43, the taking, the results and the text). Drawn by `RoomView8Bit` (the items from three new blocks of
        `item-chars.tga`, the clock and counts, the results' window).
      - [x] 7 (`$A653`, `GiantBubble`): sets `$58FF` for `$1AB6`, a diagonal flight of a giant bubble down the level that turns what it
        passes to food. Proved against the game (`GiantBubbleOracleTests`); drawn from `giant-bubble.tga`, the ten characters of `$3F28`.
        A start is a hold: the slots' wait a frame an update, and four yellow flashes of five frames (`$1AC0`).
      - [x] 32 (`$3621`, `SuperBonusRoom`): the super bonus room. The level is cleared (`$A428`), SUBFLG counted on (`$3690`),
        a room of the game's own drawn (`$E2C3` from `$8C00`; its platforms are the room's map) with 36 items in mirrored pairs
        (`$3748`, `$3421`: the columns `$A710`, the rows `$A722`, X = column x 8 + `$14`, Y = row x 8 + `$35`; block 7 of the item
        art, colour `$0B`), the players on its floor (Y `$9D`) and song 11. `$597F` starts at `$25`, one more than the items, so
        `$31A2`'s loop runs until its hook (`$3771`, in place of the clock) ends it: a player at X `$8C` on the floor goes down to
        Y `$DD` once the count is below 14, and with the count at 1 and a player down there, sixteen turns of `$1C` bit 2 five
        frames apart, ten frames on a cleared screen, and `dec $21` with the resume song. Each item is `$12` to the hundreds
        (`$3200`). The routine never returns to the pass that took the item. Proved against the game: `SuperBonusRoomOracleTests`
        (the build on two levels, map, items, art and colours; the picture's screen codes and characters; the taking; the hook;
        the end and the level after). The room is drawn in its own characters (`$A660` at `$60`-`$7F`, super-room-chars.tga).
        `$3700`-`$3711` stand the last level's giant over the room, still, at X `$74`, Y `$35` in colour 6 (`BossFight.SuperRoom`);
        `$2BBD` and `$2C32` are the level's item set-up, with item types `$29` and `$22` forced.
      - [x] 33 (`$7C37`, the last milestone's item at level 50: to level `$45`, counting up a byte at a time as `$7FD4` does) and
        34 (`$7C3C`, the last level's crystal: the taker's `$37C7` goes negative).
- [x] **7. Super mode, bonus rounds and level 100** (`SUBFLG` `$63`).
      - [x] The last level's items, food and player reset, and the giant (`BossFight`, `$1134`, `$1D84`), with the crystal's
        thunder bubbles (`RoundState.ThunderBlow`). Proved against the game in `BossFightOracleTests`.
      - [x] The ending (`$A5B7`, `GameEnding`): the winner paid a million (`$10` a frame for a hundred frames, `$7C26`), fifty
        frames more, then the blank screen with `$1773`'s text, the song (12) and the giant walking (`$0840`) until fire is
        pressed and let go. Timed from the real game run on `SharpKind.Emulation` (score climbs frames 6-105, blank at 156, the
        walk from 169); a step is two frames. No oracle for the waits.
- [x] **8. Sound.** Music plays through the own SID stack
      ([decisions.md](decisions.md), 2026-10-10). The C64 game has
      music only (`sound.s` is the SID player), so the "effects" of this step
      are `music_start` songs, and there are no `.wav` files. The 12 songs are
      manifest entries (`Theme` to `Ending`, `bubble-bobble.sid#1` to `#12`),
      `Song` names them, and `GameLoop.TakeSong` queues the ones asked for:
      the theme at the game's start (`$08E7`), the resume or final tune at
      every other level start (`$05C5`) and after a death (`$04A3`), hurry-up
      (`$15E8`), level complete (`$3517`), EXTEND (`$32C1`) and game over
      (`$0A9E`). `BubbleBobbleMain` plays them when music is on. Verified by
      `GameSongTests`, with a manifest test.
      The HVSC `bubble-bobble.sid` numbers its songs as the reference's
      `song_table` does except 7 and 8, which it has the other way round: its
      song 7 is the EXTEND fanfare (6.8 seconds) and its song 8 the title
      tune (about 87 seconds). The manifest has `Title` at `#8` and `Extend`
      at `#7` for that; the title tune had been cut short at the fanfare.
      Open: the other ten were checked by ear only, and the level-complete
      tune (`#6`) runs 37 seconds, which sounds long for a fanfare.
      `EverySongIsInTheManifest` expects the swap. Not heard in the running game.
      The round start (10) plays when the Barons come (`$1621`), and the bonus
      round (4) when the item starts one. Not yet asked for: super bonus (11)
      and the ending (12).
- [x] **9. Front end.** `ScreenManager<BbScreen, IGameScreen>` with a
      `TitleScreen` (rebb64's `$4556`: the logo of charset characters `$60`-`$8B`,
      now the banner image, and the credits; fire on either joystick starts
      a new game; the title tune plays) and a `PlayScreen`. Both players out for
      `$96` frames returns to the title. The `N` key is gone. The high score
      follows `$E3F5`. `IBbRendition.CreateTitleView` draws it. Only the 8-bit
      rendition is installed, so no other is offered. Verified by
      `TitleScreenTests`, and by running the app.
      The cheat at `$45A7` is in: S, U, P, O, R and the Commodore key (Tab)
      held together on the title screen start the super mode
      (`LevelStore.Super`: every enemy's class 0 becomes 1 and 6 becomes 5,
      `$45F4`-`$4617`). Not done: a table of scores (the reference keeps one
      high score only).
- [x] **10. Join the repo.** Done: the banner (320x256; the layout's
      `BannerHeight` moves the screen grid down, rather than `PlayfieldRow`, and
      `SpriteView8Bit` adds it), `decisions.md`, `bb-readme.md`,
      `reference-sources.md`, `index.md`, `toc.yml`, `README.md`, a screenshot
      and the CHANGELOG, and golden frames for all 100 levels
      (`GoldenFrames/FrameCheckTests`: each level at ticks 2, 60 and 200 of a
      scripted stick, on the shipped artwork and a seeded random, against
      committed 32 by 32 brightness grids; regenerate with
      `BB_REGENERATE_FRAMES=1`). The zero-warning full-solution build with every
      test green is checked at each stage.
      - (Changed 2026-10-17: now 320x200, the banner on the title screen only.)
      - 320x256 with a 56-line banner on top, the repo's 8-bit tier (Elite's
        size). `EightBitRendition.ScreenHeight` to 256, `PlayfieldRow` to 7,
        and a `BannerModel` drawing `Assets/Images/banner.png` (already
        supplied and within the palette; add it to the manifest then). VICE
        comparisons then crop to the 200 lines below the banner. Record in
        [decisions.md](decisions.md) that the banner is house chrome outside
        the fidelity rule.
      - `bb-readme.md`, a section in [reference-sources.md](reference-sources.md),
        three games in `docs/index.md`, `docs/toc.yml` and `README.md`, a
        screenshot, and a `CHANGELOG.md` line.

      Verified (2026-10-14): the solution builds with zero warnings and every
      game's tests pass.

## 6. The arcade conversion, in implementation order

The game stays playable at each step. Each item ends with how it is proved.
These steps are not in [backlog-roadmap.md](backlog-roadmap.md) yet.

- [x] **1. Documents.** The decisions in [decisions.md](decisions.md), this
      plan, [bb-readme.md](bb-readme.md) and
      [reference-sources.md](reference-sources.md).

      Verify: the documents agree with each other and with
      `bublbobl/PLAN.md`.
- [x] **2. Oracle bootstrap** (section 2, stage A). Write the MAME Lua capture
      script. Capture one routine of the main CPU, and replay the capture in a
      test.

      Verify: the replay matches byte for byte, and it fails when one byte of
      the capture is changed.

      Done 2026-11-09: `Items/ScoreAdd` (`main:$30A5`, SCORE_ADD) replays 132
      brackets from `game1p`, `game2p` and two interventions (the cap at
      999999, and a carry into the high byte) in `ScoreAddGoldenTests`. A
      changed byte fails, by hand and in `AChangedByteInTheCaptureFails`.
      `ScoreAdd` is not called by the game yet: the C64 `Scores` still keeps
      the score until step 4 replaces it.
- [ ] **3. Arcade data.** `tools/bb/export-arcade-assets.py` exports the
      arcade `levels.json` and the enemy tables. A diff report against the C64
      `levels.json` is the first list of behaviour changes. The game then uses
      the arcade data.

      Verify: the export is equal to `bublbobl/`'s decoded JSON, and a second
      run makes the same bytes.
- [ ] **4. Subsystems**, one at a time: players, bubbles, enemies, items and
      scoring, specials, then the screens and the front end. Move the oracle
      to stage B first. When an arcade routine replaces a C64 class, delete
      that class and its C64 captures.

      Verify: every translated routine has arcade captures that replay byte
      for byte.
- [ ] **5. The 16-bit rendition.** The static playfield, then sprites, the
      HUD, text and screens, then sound.

      Verify: golden frames, and the sheets compared with MAME frames.
- [ ] **6. The 8-bit rendition.** Change the views to the arcade models.
      Complete the sprite and sound mapping tables.

      Verify: the startup check reports no gap, and golden frames.
- [ ] **7. Done.** The game plays from the title to the true ending in both
      renditions.

      Verify: every translated routine has captures, and both renditions have
      golden frames.

## 7. Open questions

Open, for the arcade conversion (`bublbobl/PLAN.md`, section 4):

- **Arcade assets and the licence.** Does the repo ship assets taken from the
  arcade ROMs, as it ships the ones from `rebb64`? The alternative is to
  extract them on first run from a ROM zip that the player supplies.
- **The overlap between the processors.** With many bubbles, the sub CPU's hit
  tests see some positions from this frame and some from the last. A loop
  that runs one processor at a time reads a different byte in up to 3.2% of
  those reads (`bublbobl/notes/frame_order.md`). How often that changes the
  game is not measured. Is that close enough, or must the loop model the
  overlap?
- **Arcade things with no C64 art.** The policy for the 8-bit rendition: new
  art in the C64 style, the nearest frame, or nothing drawn.
- **The game tick.** The arcade runs at about 59.19 Hz. Is the tick 59.19 Hz,
  or 60 Hz with the difference noted?
- **The oracle's MCU** (section 2, stage B): a 6801 core, or a high-level
  model.

Settled for the C64 translation, with where it is proved:

- **The main loop runs a pass every three IRQ frames in VICE** (level 1, 260
  passes, always 3), not two: the wait at `$0A5A` counts two frames from
  `$0A1F`, and the work from the wait's end to the next `$0A1F` takes about
  one more. `$1CBD` (the players and enemies) and the level clock are the
  IRQ's and keep 25 ticks a second, so `GameLoop.Tick` runs the main-loop
  pass on two ticks in three and only `Irq` on the third. What the main
  loop counts (`$13BE`'s `$A9FA`, the bubble timers, the AI) now runs at
  16.7 a second. Heavier levels may take a fourth frame; only level 1 was
  measured. `GameLoop.Pass` is still one full pass, for the rooms, the
  waits and the tests.
- `hud-font.tga` and `digit-font.tga` are exported and drawn: the HUD font
  is the ROUND and READY!! text (`SidebarView8Bit`), the digit font the
  level number.
- Under the ceiling a bubble does go between Y `$45` and `$47`, a pass at a
  time, as the port does (`BubbleCeilingOracleTests`); the capture summary's
  "parked at `$47`" was wrong.
- A jump that ends with no floor under it (`$87F0` leaving `$FF` at the end
  of the fall) matches the game turn by turn (`PlayerJumpGapOracleTests`;
  an intervention puts the player over open cells on level 1, which has no
  gap to jump across).
- The static screen: levels 1, 30 and 100 show the same characters and
  multicolour registers as the game (`StaticScreenOracleTests`, read off the
  emulator's RAM rather than VICE screenshots; the walls and the level's
  number are the sidebar's).
- `$A783` and `$37C7` are translated (`PlayerTable.Shots`, `BossBlow`);
  see step 6, items 6 and 34.
