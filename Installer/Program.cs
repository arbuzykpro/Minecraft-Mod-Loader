using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace MinecraftModLoader.Installer
{
    /// <summary>
    /// Runs on the player's PC. The payload is appended to this exe by PackageBuilder:
    /// [this exe][zip][8-byte zip length][marker]
    /// </summary>
    internal static class Program
    {
        private const string Marker = "MLPAYLOAD_MARKER_V2";
        private const string LauncherUrl = "https://llaun.ch/en";
        private const string Title = "Minecraft Mod Loader";
        private const int WaitSeconds = 300;

        private const uint MbIconError = 0x10;
        private const uint MbIconInfo = 0x40;
        private const uint MbRetryCancelWarning = 0x05 | 0x30;
        private const int IdRetry = 4;

        private static readonly string[] ContentFolders = { "mods", "resourcepacks", "shaderpacks", "config" };
        private static readonly string[] Loaders = { "Forge", "NeoForge", "Fabric", "Quilt" };

        private static readonly string AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        private static readonly string[] LogPaths =
        {
            Path.Combine(Path.GetTempPath(), "MinecraftModLoader_install.log"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MinecraftModLoader_install.log")
        };

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);

        private static int Main()
        {
            foreach (var path in LogPaths)
            {
                try { File.WriteAllText(path, "Minecraft Mod Loader Installer" + Environment.NewLine); } catch { }
            }

            var tempDir = Path.Combine(Path.GetTempPath(), "MinecraftModLoader_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempDir);
                var instanceDir = Install(tempDir);
                Log("=== Installation complete ===");
                Show("Installation complete!\n\nInstalled to:\n" + instanceDir + "\n\nA log was saved to your Desktop.", MbIconInfo);
                return 0;
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex);
                Show("Something went wrong:\n" + ex.Message + "\n\nA log was saved to your Desktop.", MbIconError);
                return 1;
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static string Install(string tempDir)
        {
            var zipPath = Path.Combine(tempDir, "payload.zip");
            ExtractPayload(typeof(Program).Assembly.Location, zipPath);

            using (var zip = ZipFile.OpenRead(zipPath))
            {
                ReadManifest(zip, out var version, out var isCustom);
                Log("Version: " + version);

                Log("[1/4] Launcher...");
                if (isCustom) RunCustomLauncher(zip, tempDir);
                else WaitForLegacyLauncher();

                Log("[2/4] Finding install location...");
                var gameDir = isCustom ? FindCustomGameDir() : LegacyVersionsDir;
                Log("Game directory: " + gameDir);

                var instanceDir = Path.Combine(gameDir, InstanceName(version, isCustom));
                Log("[3/4] Creating version folder: " + instanceDir);
                Directory.CreateDirectory(LongPath(instanceDir));

                Log("[4/4] Installing content...");
                foreach (var folder in ContentFolders) InstallFolder(zip, folder, instanceDir);
                return instanceDir;
            }
        }

        private static void ExtractPayload(string selfPath, string zipPath)
        {
            using (var self = new FileStream(selfPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var footer = new byte[8 + Marker.Length];
                var footerStart = self.Length - footer.Length;
                self.Position = Math.Max(0, footerStart);
                ReadFully(self, footer);
                var length = BitConverter.ToInt64(footer, 0);
                if (Encoding.ASCII.GetString(footer, 8, Marker.Length) != Marker || length <= 0 || length > footerStart)
                    throw new InvalidDataException("This installer is damaged or incomplete. Please download it again.");

                self.Position = footerStart - length;
                using (var output = File.Create(zipPath))
                {
                    var buffer = new byte[81920];
                    while (length > 0)
                    {
                        var read = self.Read(buffer, 0, (int)Math.Min(buffer.Length, length));
                        if (read == 0) throw new EndOfStreamException("This installer is incomplete. Please download it again.");
                        output.Write(buffer, 0, read);
                        length -= read;
                    }
                }
            }
        }

        private static void ReadFully(Stream stream, byte[] buffer)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var read = stream.Read(buffer, offset, buffer.Length - offset);
                if (read == 0) throw new EndOfStreamException("This installer is incomplete. Please download it again.");
                offset += read;
            }
        }

        private static void ReadManifest(ZipArchive zip, out string version, out bool isCustom)
        {
            version = "Minecraft";
            isCustom = false;
            var entry = zip.GetEntry("manifest.txt") ?? throw new InvalidDataException("This installer is missing its settings.");
            using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2) continue;
                    if (parts[0] == "VERSION") version = parts[1].Trim();
                    if (parts[0] == "LAUNCHER_MODE") isCustom = parts[1].Trim() == "custom";
                }
            }
        }

        // ---------- Launcher ----------

        private static string LegacyRoot => Path.Combine(AppData, ".tlauncher", "legacy");
        private static string LegacyVersionsDir => Path.Combine(LegacyRoot, "Minecraft", "game", "versions");

        private static void WaitForLegacyLauncher()
        {
            Log("Looking for Legacy Launcher in: " + LegacyRoot);
            if (Directory.Exists(LegacyRoot))
            {
                Log("Legacy Launcher is already installed.");
                return;
            }

            Log("Legacy Launcher not found. Opening " + LauncherUrl);
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c start \"\" \"" + LauncherUrl + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            catch (Exception ex)
            {
                Log("Could not open the browser (" + ex.Message + "). Please open the link yourself.");
            }

            while (true)
            {
                Log("Install Legacy Launcher and open it once. This window continues by itself.");
                for (var waited = 0; waited < WaitSeconds; waited += 2)
                {
                    Thread.Sleep(2000);
                    if (!Directory.Exists(LegacyRoot)) continue;
                    Log("Legacy Launcher found!");
                    return;
                }

                Log("Legacy Launcher still not found.");
                if (Show("Legacy Launcher was not found yet.\n\nInstall it from " + LauncherUrl +
                         " and open it once, then press Retry.", MbRetryCancelWarning) != IdRetry)
                    throw new OperationCanceledException("Legacy Launcher is not installed, so nothing was installed.");
            }
        }

        private static void RunCustomLauncher(ZipArchive zip, string tempDir)
        {
            var entry = zip.Entries.FirstOrDefault(e => e.FullName.StartsWith("launcher/", StringComparison.Ordinal) && e.Name.Length > 0)
                ?? throw new InvalidDataException("The launcher is missing from this installer.");
            var path = Path.Combine(tempDir, entry.Name);
            entry.ExtractToFile(path, true);
            Log("Running: " + entry.Name);
            using (var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }))
            {
                process?.WaitForExit();
            }
        }

        private static string FindCustomGameDir()
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var instances = new[]
            {
                Path.Combine(AppData, "PrismLauncher", "instances"),
                Path.Combine(AppData, "MultiMC", "instances"),
                Path.Combine(AppData, "PolyMC", "instances"),
                Path.Combine(AppData, "ATLauncher", "instances"),
                Path.Combine(profile, "curseforge", "minecraft", "Instances")
            }.FirstOrDefault(Directory.Exists);
            if (instances != null) return instances;

            var searchDirs = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                AppData
            };
            return searchDirs.Where(Directory.Exists)
                       .SelectMany(Directory.GetDirectories)
                       .FirstOrDefault(d => Path.GetFileName(d).IndexOf("minecraft", StringComparison.OrdinalIgnoreCase) >= 0)
                   ?? Path.Combine(AppData, ".minecraft");
        }

        // ---------- Content ----------

        private static string InstanceName(string version, bool isCustom)
        {
            var name = string.Concat(version.Select(c => "<>:\"/\\|?*".IndexOf(c) >= 0 ? '_' : c)).Trim();

            // Legacy Launcher names its folders loader first: "NeoForge 1.21.1"
            var parts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (!isCustom && parts.Length == 2 && Loaders.Contains(parts[1], StringComparer.OrdinalIgnoreCase))
                name = parts[1] + " " + parts[0];

            return name.Trim('.', ' ').Length == 0 ? "Minecraft" : name;
        }

        private static void InstallFolder(ZipArchive zip, string folder, string instanceDir)
        {
            var entries = zip.Entries.Where(e => e.FullName.StartsWith(folder + "/", StringComparison.Ordinal)).ToList();
            if (entries.Count == 0) return;

            var count = 0;
            Directory.CreateDirectory(LongPath(Path.Combine(instanceDir, folder)));
            foreach (var entry in entries.Where(e => e.Name.Length > 0))
            {
                var parts = entry.FullName.Split('/');
                if (parts.Contains("..")) throw new InvalidDataException("Bad file name in installer: " + entry.FullName);
                var target = LongPath(Path.Combine(instanceDir, Path.Combine(parts)));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                entry.ExtractToFile(target, true);
                count++;
            }
            Log("  Installed " + folder + " (" + count + " files)");
        }

        // Lets Windows handle paths over 260 characters, which deep config folders can reach.
        private static string LongPath(string path) =>
            Path.DirectorySeparatorChar == '\\' && path.Length > 2 && path[1] == ':' ? @"\\?\" + path : path;

        // ---------- Output ----------

        private static void Log(string message)
        {
            Console.WriteLine(message);
            foreach (var path in LogPaths)
            {
                try { File.AppendAllText(path, message + Environment.NewLine); } catch { }
            }
        }

        private static int Show(string text, uint type) => MessageBox(IntPtr.Zero, text, Title, type);
    }
}
