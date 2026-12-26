# DoW4 Beam Colours

Weapon effect colours per army for Dawn of War IV: beams, projectiles and tracers, muzzle flashes, impacts and
explosions. Set in a text file; each army can have its own colours. Necron armies also get their glow in their beam
colour: buildings, the effects their units and buildings make, phase and teleport effects.

Version 0.4.2 (2026-12-22): no auto-update any more (see Updates); the mod sends nothing.
0.4.1 (2026-12-22): updated itself from GitHub.
0.4.0 (2026-12-21): when two Necron armies glow in different colours, the realm floor follows the army whose
buildings are nearest the middle of the view; an army's colours from an earlier battle no longer carry into the next.
0.3.0 (2026-12-20): Necron glow and lightning crackles in the army colour, colour over lifetime recoloured (it
never switched on before), on by default.
0.2.0 (2026-12-19): tried in game (Necron beams per scheme); shared with DoW4 Painter.

## How it works

- Renderer side only. When the game takes a weapon effect from its effect pool, the mod recolours that one instance
  before it plays: particle start colours, colour over lifetime, colour by speed, trail and custom data colours,
  renderer-local copies of its materials (HDR `_Color` and other colour properties, small colour ramp textures),
  lights, line and trail renderers, KingArt's AraTrails and VFX Graph colour properties. When the next user of that
  instance is another army, a melee hit or an unknown source, the instance goes back to stock.
- It never edits asset bundles, shared materials, weapon data, the simulation, damage or network state, and it sends
  nothing and connects to nothing. Every player sees their own colours on their own screen.
- The army comes from the shooter: the effect manager's events carry the shooting entity, which leads to its battle
  slot and that slot's faction. Effects started with no shooter (some projectile starts and charge-ups) use the army
  the weapon was seen with.
- The colour is a hue and saturation replacement: every effect keeps its own brightness (HDR glow included) and
  transparency, and white or grey parts (beam cores, smoke) stay white or grey. One picked colour works on every asset.

## Install

Extract the zip into the folder that contains `DawnOfWar4.exe` (it puts `DoW4.BeamColours.dll` and the shader file
`dow4-beamcolours` in `BepInEx/plugins/DoW4.BeamColours/`).
Start the game once: it writes `BepInEx/config/DoW4.BeamColours/colours.json` with every army on stock colours.

## Updates

New versions are on Nexus Mods and GitHub: download and extract over the old version (colours.json stays). The mod
doesn't update itself. 0.4.1 had an auto-updater (`BepInEx/patchers/DoW4.BeamColours/`); Nexus Mods allows no files
that connect to the internet unless the mod needs them to work, and an auto-updater doesn't count, so 0.4.2 removed it.
At its first start 0.4.2 retires it (`RetireUpdater.cs`): `AutoUpdate = false` in
`BepInEx/config/com.dow4painter.beamcolours.updater.cfg`, the patcher DLL and its folder deleted (renamed to `.old`
while BepInEx has it loaded, deleted at the next start), its check stamp and the `.old`/`.new` files of its last update
removed. The old updater may fetch 0.4.2 from GitHub one last time; after that nothing asks the internet.

## colours.json

```json
{
  "version": 1,
  "enabled": true,
  "minSaturation": 0.3,
  "factions": {
    "Necrons": {
      "enabled": true,
      "beam": { "colour": "#FF2020" },
      "projectile": { "colour": null },
      "muzzle": { "colour": null, "follow": true },
      "impact": { "colour": null, "follow": true }
    },
    "SpaceMarines": {
      "beam": { "colour": "#40A0FF", "intensity": 1.5 }
    }
  }
}
```

- Armies: `SpaceMarines`, `Orks`, `Necrons`, `AdeptusMechanicus`, `AstraMilitarum` (also `ImperialGuard`, `ig`,
  `sm`, `admech` and similar).
- Categories: `beam` (weapons the game treats as beams: gauss flayers, lascannons, meltas, zzap guns...), `projectile`
  (bolts, bullets, las shots, plasma, tracers), `muzzle` (muzzle flashes, charge-up and cool-down glows), `impact`
  (impacts and explosions of that army's weapons).
- `colour`: `"#RRGGBB"`, or null for stock. Only hue and saturation are taken from it.
- `follow` (muzzle and impact, on by default): with no colour of their own they use the weapon's colour, its beam
  colour for a beam weapon and its projectile colour for a gun, so flashes and hits match the shot.
- `intensity`: brightness on top of the stock brightness (1 = stock).
- `minSaturation`: colours greyer than this are left alone (0 to 1).
- `moduleColours`, `rampTextures`, `lights`, `vfxGraph`: switch single parts of the recolouring off.
- `skipNames`, `skipShaders`: parts whose object, material or texture name contains one of the names keep their
  colours (blood, dust, debris inside impacts); lit debris meshes and decals are skipped by shader.
- The file is read again a few seconds after it is saved, also during a battle. A broken file keeps the last good
  colours and logs why.

## Necron glow

A Necron army with a beam colour (colours.json `Necrons.beam`, or its scheme's Beam colour row in DoW4 Painter) glows
in that colour instead of green:

- buildings: their lights, glowing material colours and emission maps (a grey copy of each green emission map,
  tinted; the stock maps stay untouched for other armies);
- effects a Necron unit or building makes for itself: scarabs, portals, lightning, materialising, idle and damage
  effects, and effects built into buildings;
- phase and teleport materials, as recoloured copies;
- gauss shots: with no projectile colour of their own they follow the beam colour;
- the lightning crackles around buffed Necron units: the game's own arcs are hidden and redrawn in each army's colour
  (shader file `dow4-beamcolours`, which must sit next to the DLL; without it the crackles stay green);
- the scarabified realm (the Necron floor around their buildings): the colour every Necron army shares, otherwise
  yours (the game draws one floor for all of them).

Units' own armour glow comes from the scheme (DoW4 Painter's GlowBody and GlowWeapons styles). Switches:
`[General] NecronGlow` and colours.json `"necronGlow": false`. Multiplayer stays stock.

## Standalone or in DoW4 Painter

The source lives in `dow4painter.com/mod/BeamColours` and builds twice: into this standalone plugin
(`DoW4.BeamColours.dll`, this folder's project links the shared files) and into DoW4 Painter (on by default, setting
`[Beam Colours] Enabled` in com.dow4painter.ingame.cfg). With the standalone installed, DoW4 Painter leaves Beam Colours
to it. Both read the same colours.json.

## Per scheme (with DoW4 Painter)

DoW4 Painter's Studio panel, Mods section, has "Beam colour" and "Shot colour" rows for the scheme on show: Stock or
one of nine swatches. An army whose scheme has a beam colour fires its beam weapons (gauss, lascannons, meltas, zzap
guns...) in it; a shot colour covers its guns (bolts, las and plasma bolts, bullets, tracers). Muzzle flashes and
impacts follow unless colours.json gives them their own. Scheme colours win over colours.json; other armies follow
colours.json. The colours are saved with the scheme, go up with a new scheme code and come back with a redeemed one.
Single-player battles only. Imperial Red Beams (CowboyJohn) did red Imperial beams by serving a patched asset bundle;
on the current game build it finds no matching bundle and stays inactive. Beam Colours recolours at runtime instead.

## Settings (BepInEx/config/com.dow4painter.beamcolours.cfg)

- `[General] Enabled` (true): off means no patches at all. Everything stays stock until a colour is set.
- `[General] NecronGlow` (true): Necron glow in the army's beam colour (above).
- Multiplayer battles always stay stock (no setting).
- The pool calls that carry an effect source id (`Option<int>`: VFX Graph and texture-bound effects) are never hooked:
  hooking them crashed the game at the first such effect in a skirmish (Dec 19). The effects they hand out are
  recoloured one level up instead, in postfixes on the spawn calls that return them (SpawnBeamProjectile,
  SpawnBeamMuzzleFlash, SpawnImpactEffect, SpawnVisualEffect without an Option<int> argument).
- `[Dev] Bridge` (false): test commands, below.

## Dev bridge

With `Bridge = true`, write commands into `BepInEx/config/DoW4.BeamColours/dev-cmd.txt` (one per line); answers land
in `dev-out.txt`. `help` lists them: `status`, `reload`, `list [text]`, `toggle <army> [on|off]`,
`set <army> <beam|projectile|muzzle|impact|all> <#RRGGBB|stock|follow|nofollow> [intensity]`, `save`, `on`, `off`,
`restore`, `weapons [text]`, `effects [text]`, `tracked [text]`, `patches`, `selftest`.

## Log

Each recoloured asset is logged once per colour ("recoloured Beam_Gauss_Base [guid] as Necron Beam: 4 x start
colour, materials -> Necrons.Beam=#FF2020x1"), and so is every material and ramp texture copy.

## Known limits

- The native calls for the stripped particle colours (colour over lifetime and the like) are checked against the start
  colour before first use (`selftest`); if that check fails those colours stay stock and the rest still works. Up to
  0.2.0 the check compared a colour the engine leaves unused and always failed.
- Effects that one pooled instance plays for several shots at once (burst instances) show the colour of the last
  army that fired them.
- Timeline-driven effects that set material values per frame can override the copied material's colours.
- Melee effects stay stock.

## Releases

`.\package.ps1 -Notes release\notes-<version>.md` builds the plugin (no debug info; it stops if the DLL holds a user
folder or a GitHub address, or the zip anything outside `BepInEx/plugins/DoW4.BeamColours/`) and writes
`release\DoW4-BeamColours-<version>.zip` and `release\release-notes.md` with the SHA-256 lines (installs of 0.4.1 fetch
0.4.2 once through them). Then
`gh release create v<version> release\DoW4-BeamColours-<version>.zip -F release\release-notes.md` publishes it and the
distribute workflow sends the same zip to Nexus Mods. The version is in `Beams.csproj` and `Plugin.cs` (package.ps1
checks they agree). Don't add an update check or a "new version" notice that goes online.

Research notes: `research/findings.md`.

## License and credit

Code is [MIT](LICENSE); text and images made for this project are [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
Use it, change it and ship it in your own mod, and credit **Andreas "Uriel1339" Lopez** (https://dow4painter.com).
[NOTICE.md](NOTICE.md) has the details and what the license doesn't cover.
