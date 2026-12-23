using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DoW4.BeamColours.Updater;

// The updater against a fake GitHub on localhost: a newer release installs, the same version does nothing, a wrong
// SHA-256 installs nothing, files outside the mod's folders are never written, the release page stands in when the API
// refuses, and a second start within CheckHours asks nothing.
// With a release zip and its notes (dotnet run -- release\DoW4-BeamColours-<v>.zip release\release-notes.md, as package.ps1
// does), that zip is also installed over an older version through its own notes' SHA-256 line.
var fake = new FakeGitHub();
UpdateCheck.Api = fake.Base;
UpdateCheck.Web = fake.Base;
var failed = 0;

void Check(bool ok, string what)
{
  Console.WriteLine((ok ? "ok    " : "FAIL  ") + what);
  if (!ok)
  {
    failed++;
  }
}

const string Plugin = "BepInEx/plugins/DoW4.BeamColours/";
const string Patcher = "BepInEx/patchers/DoW4.BeamColours/";

// A release zip as package.ps1 builds it, plus entries the updater must leave alone.
byte[] Zip(string version, bool extras = true)
{
  var files = new Dictionary<string, string>
  {
    [Plugin + "DoW4.BeamColours.dll"] = "plugin " + version,
    [Plugin + "dow4-beamcolours"] = "shader " + version,
    [Plugin + "README.md"] = "readme " + version,
    [Patcher + "DoW4.BeamColours.Updater.dll"] = "patcher " + version,
  };
  if (extras)
  {
    files["BepInEx/config/com.dow4painter.beamcolours.cfg"] = "evil";
    files["BepInEx/config/DoW4.BeamColours/colours.json"] = "evil";
    files["BepInEx/plugins/DoW4Painter/DoW4Painter.InGame.dll"] = "evil";
    files["BepInEx/plugins/DoW4.BeamColoursX/evil.dll"] = "evil";
    files[Plugin + "../DoW4Painter/evil.dll"] = "evil";
    files["../outside.txt"] = "evil";
    files["DawnOfWar4.exe"] = "evil";
  }
  using var ms = new MemoryStream();
  using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
  {
    foreach (var (name, text) in files)
    {
      using var s = z.CreateEntry(name).Open();
      s.Write(Encoding.UTF8.GetBytes(text));
    }
  }
  return ms.ToArray();
}

string Sha(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();

string Notes(string version, string sha) =>
  $"- Updates itself.\n\n**SHA-256**\n- `DoW4-BeamColours-{version}.zip`: `{sha}`\n";

// A game folder with the plugin installed at the test assembly's version (0.4.1) and the user's own files.
string Game()
{
  var g = Path.Combine(Path.GetTempPath(), "dow4-beams-updater-test-" + Guid.NewGuid().ToString("N")[..8]);
  Directory.CreateDirectory(Path.Combine(g, Plugin));
  Directory.CreateDirectory(Path.Combine(g, Patcher));
  Directory.CreateDirectory(Path.Combine(g, "BepInEx/config/DoW4.BeamColours"));
  Directory.CreateDirectory(Path.Combine(g, "BepInEx/plugins/DoW4Painter"));
  File.Copy(typeof(FakeGitHub).Assembly.Location, Path.Combine(g, Plugin, "DoW4.BeamColours.dll"));
  File.WriteAllText(Path.Combine(g, Plugin, "dow4-beamcolours"), "shader old");
  File.WriteAllText(Path.Combine(g, Patcher, "DoW4.BeamColours.Updater.dll"), "patcher old");
  File.WriteAllText(Path.Combine(g, "BepInEx/config/com.dow4painter.beamcolours.cfg"), "mine");
  File.WriteAllText(Path.Combine(g, "BepInEx/config/DoW4.BeamColours/colours.json"), "mine");
  File.WriteAllText(Path.Combine(g, "BepInEx/plugins/DoW4Painter/DoW4Painter.InGame.dll"), "painter");
  return g;
}

List<string> Run(string game, double hours = 6, Version? installed = null)
{
  var log = new List<string>();
  UpdateCheck.Run(game, Path.Combine(game, "BepInEx", "cache", "dow4-beamcolours-update-check.txt"), TimeSpan.FromHours(hours),
    s => log.Add("info: " + s), s => log.Add("warn: " + s), installed);
  foreach (var l in log)
  {
    Console.WriteLine("      " + l);
  }
  return log;
}

string Read(string game, string rel) => File.Exists(Path.Combine(game, rel)) ? File.ReadAllText(Path.Combine(game, rel)) : "(missing)";

bool Untouched(string game) =>
  Read(game, "BepInEx/config/com.dow4painter.beamcolours.cfg") == "mine"
  && Read(game, "BepInEx/config/DoW4.BeamColours/colours.json") == "mine"
  && Read(game, "BepInEx/plugins/DoW4Painter/DoW4Painter.InGame.dll") == "painter"
  && !File.Exists(Path.Combine(game, "BepInEx/plugins/DoW4Painter/evil.dll"))
  && !Directory.Exists(Path.Combine(game, "BepInEx/plugins/DoW4.BeamColoursX"))
  && !File.Exists(Path.Combine(game, "DawnOfWar4.exe"))
  && !File.Exists(Path.Combine(Path.GetDirectoryName(game)!, "outside.txt"));

var games = new List<string>();
try
{
  Console.WriteLine("1. A newer release installs (only the mod's own files)");
  {
    var g = Game();
    games.Add(g);
    var zip = Zip("0.4.2");
    fake.Set("v0.4.2", Notes("0.4.2", Sha(zip)), "DoW4-BeamColours-0.4.2.zip", zip);
    var log = Run(g);
    Check(log.Any(l => l.Contains("Updated DoW4 Beam Colours 0.4.1 -> 0.4.2 (4 files)")), "logs the update, 4 files");
    Check(Read(g, Plugin + "DoW4.BeamColours.dll") == "plugin 0.4.2", "plugin DLL replaced");
    Check(Read(g, Plugin + "dow4-beamcolours") == "shader 0.4.2", "shader replaced");
    Check(Read(g, Patcher + "DoW4.BeamColours.Updater.dll") == "patcher 0.4.2", "patcher replaced");
    Check(File.Exists(Path.Combine(g, Patcher, "DoW4.BeamColours.Updater.dll.old")), "old patcher kept as .old until the next start");
    Check(Untouched(g), "config, other mods and paths outside the mod's folders untouched");
    // The next start removes the .old files (the stamp makes it ask nothing).
    var requests = fake.Requests;
    Run(g);
    Check(!File.Exists(Path.Combine(g, Patcher, "DoW4.BeamColours.Updater.dll.old")), "next start removes .old");
    Check(fake.Requests == requests, "next start within CheckHours asks GitHub nothing");
  }

  Console.WriteLine("2. The same version does nothing");
  {
    var g = Game();
    games.Add(g);
    var zip = Zip("0.4.1");
    fake.Set("v0.4.1", Notes("0.4.1", Sha(zip)), "DoW4-BeamColours-0.4.1.zip", zip);
    var before = fake.Downloads;
    var log = Run(g);
    Check(log.Any(l => l.Contains("DoW4 Beam Colours 0.4.1 is up to date")), "logs up to date");
    Check(fake.Downloads == before, "downloads nothing");
    Check(Read(g, Plugin + "dow4-beamcolours") == "shader old" && Read(g, Patcher + "DoW4.BeamColours.Updater.dll") == "patcher old", "files unchanged");
  }

  Console.WriteLine("3. An older release does nothing");
  {
    var g = Game();
    games.Add(g);
    var zip = Zip("0.4.0");
    fake.Set("v0.4.0", Notes("0.4.0", Sha(zip)), "DoW4-BeamColours-0.4.0.zip", zip);
    var log = Run(g);
    Check(log.Any(l => l.Contains("is up to date")) && Read(g, Plugin + "dow4-beamcolours") == "shader old", "stays on 0.4.1");
  }

  Console.WriteLine("4. A wrong SHA-256 installs nothing");
  {
    var g = Game();
    games.Add(g);
    var zip = Zip("0.4.2");
    fake.Set("v0.4.2", Notes("0.4.2", Sha(Zip("0.4.3"))), "DoW4-BeamColours-0.4.2.zip", zip);
    var log = Run(g);
    Check(log.Any(l => l.Contains("doesn't match the SHA-256")), "logs the mismatch");
    Check(Read(g, Plugin + "dow4-beamcolours") == "shader old" && Read(g, Patcher + "DoW4.BeamColours.Updater.dll") == "patcher old", "files unchanged");
    Check(Untouched(g), "nothing else written");
  }

  Console.WriteLine("5. No SHA-256 anywhere installs nothing");
  {
    var g = Game();
    games.Add(g);
    var zip = Zip("0.4.2");
    fake.Set("v0.4.2", "- notes without a hash", "DoW4-BeamColours-0.4.2.zip", zip);
    var log = Run(g);
    Check(log.Any(l => l.Contains("has no SHA-256")) && Read(g, Plugin + "dow4-beamcolours") == "shader old", "not installed");
  }

  Console.WriteLine("6. GitHub's digest stands in for a missing notes line");
  {
    var g = Game();
    games.Add(g);
    var zip = Zip("0.4.2");
    fake.Set("v0.4.2", "- notes without a hash", "DoW4-BeamColours-0.4.2.zip", zip, digest: "sha256:" + Sha(zip));
    var log = Run(g);
    Check(log.Any(l => l.Contains("-> 0.4.2")) && Read(g, Plugin + "dow4-beamcolours") == "shader 0.4.2", "installed");
  }

  Console.WriteLine("7. The API refuses (rate limit): the release page stands in");
  {
    var g = Game();
    games.Add(g);
    var zip = Zip("0.4.2");
    fake.Set("v0.4.2", Notes("0.4.2", Sha(zip)), "DoW4-BeamColours-0.4.2.zip", zip, apiStatus: 403);
    var log = Run(g);
    Check(log.Any(l => l.Contains("read the release page instead")), "logs the fallback");
    Check(Read(g, Plugin + "DoW4.BeamColours.dll") == "plugin 0.4.2" && Untouched(g), "installed, nothing else written");
  }

  Console.WriteLine("8. A release without the zip, and no plugin installed");
  {
    var g = Game();
    games.Add(g);
    fake.Set("v0.4.2", Notes("0.4.2", Sha(Zip("0.4.2"))), "Other.zip", Zip("0.4.2"));
    var log = Run(g);
    Check(log.Any(l => l.Contains("the release has no DoW4-BeamColours-0.4.2.zip")), "logs the missing zip");
    var bare = Game();
    games.Add(bare);
    File.Delete(Path.Combine(bare, Plugin, "DoW4.BeamColours.dll"));
    var requests = fake.Requests;
    Run(bare);
    Check(fake.Requests == requests, "without the standalone plugin (Painter's built-in only) it asks nothing");
  }

  Console.WriteLine("9. GitHub unreachable: the game starts, next try in an hour");
  {
    var g = Game();
    games.Add(g);
    fake.Set("v0.4.2", "", "x.zip", Array.Empty<byte>(), apiStatus: 500, pageStatus: 500);
    var log = Run(g);
    Check(log.Any(l => l.StartsWith("warn: Update check skipped") && l.Contains("next try in an hour")), "logs and goes on");
    var stamp = File.GetLastWriteTimeUtc(Path.Combine(g, "BepInEx/cache/dow4-beamcolours-update-check.txt"));
    Check(DateTime.UtcNow - stamp > TimeSpan.FromHours(4.9), "stamp set back so the next check is in an hour");
  }

  if (args.Length == 2)
  {
    Console.WriteLine("10. The release zip " + Path.GetFileName(args[0]) + " with its notes");
    var g = Game();
    games.Add(g);
    var zip = File.ReadAllBytes(args[0]);
    var version = System.Text.RegularExpressions.Regex.Match(Path.GetFileName(args[0]), @"(\d+\.\d+\.\d+)\.zip$").Groups[1].Value;
    fake.Set("v" + version, File.ReadAllText(args[1]), Path.GetFileName(args[0]), zip);
    var log = Run(g, installed: new Version(0, 4, 0));
    Check(log.Any(l => l.Contains($"Updated DoW4 Beam Colours 0.4.0 -> {version}")), "installs through the notes' SHA-256 line");
    using var z = new ZipArchive(new MemoryStream(zip));
    // (Windows PowerShell 5.1's Compress-Archive writes backslashes; the updater reads both.)
    string Name(ZipArchiveEntry e) => e.FullName.Replace('\\', '/');
    var files = z.Entries.Where(e => !Name(e).EndsWith("/")).ToList();
    Check(files.All(e => Name(e).StartsWith(Plugin) || Name(e).StartsWith(Patcher)), "the zip holds only the mod's own folders");
    Check(files.All(e =>
    {
      using var s = e.Open();
      using var ms = new MemoryStream();
      s.CopyTo(ms);
      return File.Exists(Path.Combine(g, Name(e))) && File.ReadAllBytes(Path.Combine(g, Name(e))).SequenceEqual(ms.ToArray());
    }), $"all {files.Count} files written as in the zip");
    Check(Untouched(g), "nothing else written");
  }
}
finally
{
  fake.Stop();
  foreach (var g in games)
  {
    try
    {
      Directory.Delete(g, true);
    }
    catch (IOException)
    {
    }
  }
}

Console.WriteLine(failed == 0 ? "all passed" : $"{failed} FAILED");
return failed == 0 ? 0 : 1;

/// <summary>Answers like GitHub: the latest-release API, the latest-release redirect, the release page and the download.</summary>
sealed class FakeGitHub
{
  readonly HttpListener _listener = new();
  public readonly string Base;
  public int Requests;
  public int Downloads;
  string _tag = "", _notes = "", _asset = "";
  byte[] _zip = Array.Empty<byte>();
  string? _digest;
  int _apiStatus = 200, _pageStatus = 200;

  public FakeGitHub()
  {
    var l = new TcpListener(IPAddress.Loopback, 0);
    l.Start();
    var port = ((IPEndPoint)l.LocalEndpoint).Port;
    l.Stop();
    Base = $"http://localhost:{port}";
    _listener.Prefixes.Add(Base + "/");
    _listener.Start();
    Task.Run(Serve);
  }

  public void Set(string tag, string notes, string asset, byte[] zip, string? digest = null, int apiStatus = 200, int pageStatus = 200)
  {
    (_tag, _notes, _asset, _zip, _digest, _apiStatus, _pageStatus) = (tag, notes, asset, zip, digest, apiStatus, pageStatus);
  }

  public void Stop() => _listener.Stop();

  async Task Serve()
  {
    while (_listener.IsListening)
    {
      HttpListenerContext c;
      try
      {
        c = await _listener.GetContextAsync();
      }
      catch (Exception)
      {
        return;
      }
      Interlocked.Increment(ref Requests);
      var path = c.Request.Url!.AbsolutePath;
      var repo = "/" + UpdateCheck.Repo;
      byte[] body = Array.Empty<byte>();
      var status = 200;
      if (path == "/repos" + repo + "/releases/latest")
      {
        status = _apiStatus;
        if (status == 200)
        {
          body = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object?>
          {
            ["tag_name"] = _tag,
            ["body"] = _notes,
            ["assets"] = new[]
            {
              new Dictionary<string, object?>
              {
                ["name"] = _asset,
                ["browser_download_url"] = $"{Base}{repo}/releases/download/{_tag}/{_asset}",
                ["digest"] = _digest,
              },
            },
          });
        }
      }
      else if (path == repo + "/releases/latest")
      {
        status = _pageStatus == 200 ? 302 : _pageStatus;
        if (status == 302)
        {
          c.Response.RedirectLocation = $"{Base}{repo}/releases/tag/{_tag}";
        }
      }
      else if (path == repo + "/releases/tag/" + _tag)
      {
        status = _pageStatus;
        body = Encoding.UTF8.GetBytes("<html><body><div class=\"markdown-body\">"
          + string.Concat(_notes.Split('\n').Select(l => "<p>" + WebUtility.HtmlEncode(l).Replace("`", "<code>") + "</p>\n"))
          + "</div></body></html>");
      }
      else if (path == repo + "/releases/download/" + _tag + "/" + _asset)
      {
        Interlocked.Increment(ref Downloads);
        body = _zip;
      }
      else
      {
        status = 404;
      }
      c.Response.StatusCode = status;
      c.Response.ContentLength64 = body.Length;
      await c.Response.OutputStream.WriteAsync(body);
      c.Response.Close();
    }
  }
}
