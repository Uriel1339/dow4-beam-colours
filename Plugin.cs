using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

[assembly: System.Reflection.AssemblyMetadata("Author", "Uriel1339 (dow4painter.com)")]

namespace DoW4.BeamColours;

/// <summary>
/// DoW4 Beam Colours, standalone: weapon effect colours per army (beams, projectiles and tracers, muzzle flashes,
/// impacts and explosions), set in BepInEx/config/DoW4.BeamColours/colours.json, and per Army Painter scheme with DoW4
/// Painter. Renderer side only: pooled effect instances are recoloured as the game takes them from its effect pool. It
/// never edits bundles, shared assets, weapon data, simulation or network state; multiplayer battles stay stock unless
/// [Multiplayer] BeamColours is on (its section in the shared Mods in multiplayer menu, mod/Shared in dow4painter.com).
/// The code is shared with DoW4 Painter, which carries the same feature (dow4painter.com/mod/BeamColours); with this
/// plugin installed the Painter leaves it to this one. Research: research/findings.md.
/// 0.4.2 (Dec 22): no auto-update. Nexus Mods allows no files that connect to the internet unless the mod needs them,
/// and an auto-updater doesn't count. RetireUpdater switches off and deletes the updater of 0.4.1.
/// </summary>
[BepInPlugin(Guid, "DoW4 Beam Colours", Version)]
public class Plugin : BasePlugin
{
  public const string Guid = "com.dow4painter.beamcolours";
  public const string Version = "0.4.3";

  internal static Settings Cfg = null!;
  /// <summary>Crash safety for [Multiplayer] BeamColours: a session that ended in a multiplayer battle with it on keeps
  /// it off for the next one.</summary>
  static DoW4.Shared.MultiplayerMenu.CrashGuard _mpGuard = null!;

  public override void Load()
  {
    var retired = RetireUpdater.Run(Paths.BepInExRootPath);
    if (retired.Count > 0)
    {
      Log.LogInfo("Old auto-updater retired (updates come from Nexus Mods now): " + string.Join("; ", retired));
    }
    Cfg = new Settings(Config);
    Host.Logger = Log;
    Host.Enabled = () => Cfg.Enabled.Value;
    Host.Bridge = () => Cfg.Bridge.Value;
    Host.NecronGlow = () => Cfg.NecronGlow.Value;
    _mpGuard = DoW4.Shared.MultiplayerMenu.Guard("beamcolours");
    Host.Multiplayer = () => Cfg.Multiplayer.Value && _mpGuard.Use();
    if (_mpGuard.Safe && Cfg.Multiplayer.Value)
    {
      Log.LogWarning("Beam Colours: the last session ended in a multiplayer battle with [Multiplayer] BeamColours on: off for this session");
    }
    if (Cfg.Enabled.Value)
    {
      DoW4.Shared.MultiplayerMenu.Add(Log, "beams", 20, "Beam Effects",
        "DoW4 Beam Colours: weapon effect colours and the Necron glow. Colours per scheme also need DoW4 Painter's Painter section.",
        () => Cfg.Multiplayer.Value, v => Cfg.Multiplayer.Value = v, () => Cfg.Multiplayer.Value && !_mpGuard.Safe, Host.Multiplayer,
        () => Cfg.Multiplayer.Value && _mpGuard.Safe ? DoW4.Shared.MultiplayerMenu.SafeNote : "");
    }
    Host.Version = Version;
    Host.Name = "DoW4 Beam Colours";
    ClassInjector.RegisterTypeInIl2Cpp<Driver>();
    Engine.Start(Guid);
    AddComponent<Driver>();
  }
}

internal sealed class Settings
{
  internal readonly ConfigEntry<bool> Enabled;
  internal readonly ConfigEntry<bool> Bridge;
  internal readonly ConfigEntry<bool> NecronGlow;
  internal readonly ConfigEntry<bool> Multiplayer;

  internal Settings(ConfigFile c)
  {
    Enabled = c.Bind("General", "Enabled", true,
      "Weapon effect colours from BepInEx/config/DoW4.BeamColours/colours.json and DoW4 Painter's per-scheme colours (all stock until you set a colour). Off: the mod patches nothing.");
    NecronGlow = c.Bind("General", "NecronGlow", true,
      "Necron armies with a beam colour glow in it: buildings (lights, glowing parts, the Monolith's and pylons' glow), the effects their units and buildings make (scarabs, portals, lightning, materialising) and phase and teleport effects. Off: stock green.");
    Multiplayer = c.Bind("Multiplayer", "BeamColours", false,
      "At your own risk: the colours and Necron glow in multiplayer battles too (only you see them; other players see stock). It may crash the game. Also a tick box in the game's Settings, Game, Multiplayer & Co-op. Off: multiplayer stays stock.");
    Bridge = c.Bind("Dev", "Bridge", false,
      new ConfigDescription("For testing: run commands from BepInEx/config/DoW4.BeamColours/dev-cmd.txt.", null, "Advanced"));
  }
}

internal sealed class Driver : MonoBehaviour
{
  public Driver(IntPtr ptr) : base(ptr)
  {
  }

  void Update()
  {
    Engine.Tick();
    // The shared Mods in multiplayer menu (drawn by one of the mods that carry it).
    DoW4.Shared.MultiplayerMenu.Tick();
  }

  void OnApplicationQuit() => DoW4.Shared.MultiplayerMenu.Quit();
}
