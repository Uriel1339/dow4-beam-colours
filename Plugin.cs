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
/// never edits bundles, shared assets, weapon data, simulation or network state; multiplayer battles stay stock.
/// The code is shared with DoW4 Painter, which carries the same feature (dow4painter.com/mod/BeamColours); with this
/// plugin installed the Painter leaves it to this one. Research: research/findings.md.
/// 0.4.2 (Dec 22): no auto-update. Nexus Mods allows no files that connect to the internet unless the mod needs them,
/// and an auto-updater doesn't count. RetireUpdater switches off and deletes the updater of 0.4.1.
/// </summary>
[BepInPlugin(Guid, "DoW4 Beam Colours", Version)]
public class Plugin : BasePlugin
{
  public const string Guid = "com.dow4painter.beamcolours";
  public const string Version = "0.4.2";

  internal static Settings Cfg = null!;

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

  internal Settings(ConfigFile c)
  {
    Enabled = c.Bind("General", "Enabled", true,
      "Weapon effect colours from BepInEx/config/DoW4.BeamColours/colours.json and DoW4 Painter's per-scheme colours (all stock until you set a colour). Off: the mod patches nothing.");
    NecronGlow = c.Bind("General", "NecronGlow", true,
      "Necron armies with a beam colour glow in it: buildings (lights, glowing parts, the Monolith's and pylons' glow), the effects their units and buildings make (scarabs, portals, lightning, materialising) and phase and teleport effects. Off: stock green.");
    Bridge = c.Bind("Dev", "Bridge", false,
      new ConfigDescription("For testing: run commands from BepInEx/config/DoW4.BeamColours/dev-cmd.txt.", null, "Advanced"));
  }
}

internal sealed class Driver : MonoBehaviour
{
  public Driver(IntPtr ptr) : base(ptr)
  {
  }

  void Update() => Engine.Tick();
}
