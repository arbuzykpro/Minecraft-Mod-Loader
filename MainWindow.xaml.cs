using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace MinecraftModLoader
{
    public partial class MainWindow : Window
    {
        private readonly Dictionary<string, string> _categoryFolders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Button> _categoryButtons = new Dictionary<string, Button>(StringComparer.OrdinalIgnoreCase);
        private string _customLauncherPath = string.Empty;

        private static readonly string[] Categories = { "Mods", "Resource Packs", "Shaders", "Configs" };

        private static string TargetSubfolder(string category) => category switch
        {
            "Mods" => "mods",
            "Resource Packs" => "resourcepacks",
            "Shaders" => "shaderpacks",
            "Configs" => "config",
            _ => category.ToLowerInvariant().Replace(" ", "")
        };

        public MainWindow()
        {
            InitializeComponent();
            try
            {
                var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (!File.Exists(iconPath))
                    iconPath = Path.Combine(Directory.GetCurrentDirectory(), "app.ico");
                if (File.Exists(iconPath))
                {
                    var stream = new FileStream(iconPath, FileMode.Open, FileAccess.Read);
                    var decoder = new System.Windows.Media.Imaging.IconBitmapDecoder(stream, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                    this.Icon = decoder.Frames[0];
                    stream.Close();
                }
            }
            catch { }
            Loaded += (_, _) =>
            {
                UpdateBuildEnabled();
            };
        }

        private void LauncherChanged(object sender, RoutedEventArgs e)
        {
            if (CustomLauncherPanel != null)
                CustomLauncherPanel.Visibility = RbCustom.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            UpdateBuildEnabled();
        }

        private void BrowseCustomLauncher_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Choose installer exe",
                Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                _customLauncherPath = dlg.FileName;
                CustomLauncherPath.Text = _customLauncherPath;
                UpdateBuildEnabled();
            }
        }

        private void ContentChecked(object sender, RoutedEventArgs e)
        {
            if (sender is not CheckBox cb) return;
            var cat = cb.Content?.ToString() ?? string.Empty;
            if (!_categoryButtons.ContainsKey(cat))
            {
                var btn = new Button
                {
                    Content = "Choose " + cat,
                    Width = 160,
                    Height = 28,
                    Margin = new Thickness(0, 2, 0, 2),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                btn.Click += (_, _) => ChooseFolder(cat);
                _categoryButtons[cat] = btn;
                ButtonsPanel.Children.Add(btn);
            }
            UpdateBuildEnabled();
        }

        private void ContentUnchecked(object sender, RoutedEventArgs e)
        {
            if (sender is not CheckBox cb) return;
            var cat = cb.Content?.ToString() ?? string.Empty;
            if (_categoryButtons.TryGetValue(cat, out var btn))
            {
                ButtonsPanel.Children.Remove(btn);
                _categoryButtons.Remove(cat);
            }
            _categoryFolders.Remove(cat);
            UpdateBuildEnabled();
        }

        private void ChooseFolder(string category)
        {
            var dlg = new OpenFolderDialog { Title = "Choose " + category + " folder" };
            if (dlg.ShowDialog() == true)
            {
                _categoryFolders[category] = dlg.FolderName;
                Log("Selected " + category + ": " + dlg.FolderName);
                UpdateBuildEnabled();
            }
        }

        private bool IsChecked(CheckBox cb) => cb != null && cb.IsChecked == true;

        private List<string> SelectedCategories()
        {
            var list = new List<string>();
            if (IsChecked(CbMods)) list.Add("Mods");
            if (IsChecked(CbResourcePacks)) list.Add("Resource Packs");
            if (IsChecked(CbShaders)) list.Add("Shaders");
            if (IsChecked(CbConfigs)) list.Add("Configs");
            return list;
        }

        private bool IsReady()
        {
            if (CbMods == null || CbResourcePacks == null || CbShaders == null || CbConfigs == null) return false;
            if (VersionCombo == null || BuildBtn == null) return false;
            var cats = SelectedCategories();
            // Allow building with no content selected (launcher + version only)
            foreach (var c in cats)
            {
                if (!_categoryFolders.ContainsKey(c)) return false;
                var p = _categoryFolders[c];
                if (string.IsNullOrWhiteSpace(p) || !Directory.Exists(p)) return false;
            }
            var version = (VersionCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? VersionCombo.Text;
            if (string.IsNullOrWhiteSpace(version?.Trim())) return false;
            if (RbCustom.IsChecked == true)
            {
                if (string.IsNullOrWhiteSpace(_customLauncherPath) || !File.Exists(_customLauncherPath)) return false;
            }
            return true;
        }

        private void UpdateBuildEnabled()
        {
            if (BuildBtn == null) return;
            BuildBtn.IsEnabled = IsReady();
        }

        private void Log(string msg)
        {
            Dispatcher.Invoke(() =>
            {
                LogBox.AppendText(msg + Environment.NewLine);
                LogBox.ScrollToEnd();
            });
        }

        private void Build_Click(object sender, RoutedEventArgs e)
        {
            if (!IsReady())
            {
                MessageBox.Show("Please complete all steps first.", "Not ready", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            BuildBtn.IsEnabled = false;
            try
            {
                var version = (VersionCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? VersionCombo.Text;
                if (string.IsNullOrWhiteSpace(version)) version = VersionCombo.Text;
                Log("Version: " + version);

                // Stage content
                var stage = Path.Combine(Path.GetTempPath(), "MinecraftModLoader_Stage_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(stage);
                try
                {
                    foreach (var cat in SelectedCategories())
                    {
                        var src = _categoryFolders[cat];
                        var sub = TargetSubfolder(cat);
                        var dest = Path.Combine(stage, sub);
                        Directory.CreateDirectory(dest);
                        CopyDirectory(src, dest);
                        Log("Staged " + cat + " -> " + sub);
                    }

                    // Launcher installer
                    var isCustom = RbCustom.IsChecked == true;
                    if (isCustom && File.Exists(_customLauncherPath))
                    {
                        var launcherDir = Path.Combine(stage, "launcher");
                        Directory.CreateDirectory(launcherDir);
                        File.Copy(_customLauncherPath, Path.Combine(launcherDir, Path.GetFileName(_customLauncherPath)), true);
                        Log("Staged launcher installer.");
                    }

                    // manifest.txt
                    var customInstallerName = isCustom ? Path.GetFileName(_customLauncherPath) : string.Empty;
                    var manifest = "VERSION=" + version + "\n" +
                                   "LAUNCHER_MODE=" + (isCustom ? "custom" : "legacy") + "\n" +
                                   "CUSTOM_INSTALLER=" + customInstallerName + "\n" +
                                   "HINT_PATH=\n";
                    File.WriteAllText(Path.Combine(stage, "manifest.txt"), manifest, Encoding.ASCII);

                    // payload.zip
                    var payloadZip = Path.Combine(Path.GetTempPath(), "payload_" + Guid.NewGuid().ToString("N") + ".zip");
                    if (File.Exists(payloadZip)) File.Delete(payloadZip);
                    ZipFile.CreateFromDirectory(stage, payloadZip, CompressionLevel.Optimal, false);
                    Log("Created payload zip.");

                    // Build .exe installer (requires .NET SDK)
                    // Check if dotnet is available
                    var dotnetCheck = new ProcessStartInfo("dotnet", "--version")
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    string dotnetVersion = "";
                    try
                    {
                        using (var dp = Process.Start(dotnetCheck))
                        {
                            if (dp != null)
                            {
                                dotnetVersion = dp.StandardOutput.ReadToEnd().Trim();
                                dp.WaitForExit(10000);
                            }
                        }
                    }
                    catch { }
                    if (string.IsNullOrWhiteSpace(dotnetVersion))
                    {
                        throw new Exception("dotnet SDK is not installed. Please install .NET SDK from https://dotnet.microsoft.com/download to build installers.");
                    }
                    Log("dotnet SDK version: " + dotnetVersion);

                    var stubDir = Path.Combine(Path.GetTempPath(), "MinecraftModLoader_Stub_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(stubDir);
                    try
                    {
                        var stubSrc = StubSourceCode;
                        File.WriteAllText(Path.Combine(stubDir, "Program.cs"), stubSrc, Encoding.UTF8);
                        var stubCsproj = StubCsproj;
                        File.WriteAllText(Path.Combine(stubDir, "Stub.csproj"), stubCsproj, Encoding.UTF8);
                        // Copy installer icon
                        var iconSrc = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "installer.ico");
                        if (!File.Exists(iconSrc)) iconSrc = Path.Combine(Directory.GetCurrentDirectory(), "installer.ico");
                        if (File.Exists(iconSrc)) File.Copy(iconSrc, Path.Combine(stubDir, "installer.ico"), true);

                        var psi = new ProcessStartInfo("dotnet", "publish \"" + Path.Combine(stubDir, "Stub.csproj") + "\" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o \"" + Path.Combine(stubDir, "out") + "\"")
                        {
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };
                        using var proc = Process.Start(psi);
                        if (proc == null) throw new Exception("Failed to start dotnet.");
                        var stdout = proc.StandardOutput.ReadToEnd();
                        var stderr = proc.StandardError.ReadToEnd();
                        proc.WaitForExit(180000);
                        if (!proc.HasExited) { proc.Kill(); throw new Exception("dotnet publish timed out."); }
                        if (proc.ExitCode != 0)
                        {
                            Log("dotnet publish failed: " + stderr);
                            throw new Exception("dotnet publish failed: " + stderr);
                        }
                        var stubExe = Path.Combine(stubDir, "out", "Stub.exe");
                        if (!File.Exists(stubExe)) throw new Exception("Stub exe not produced.");
                        var stubBytes = File.ReadAllBytes(stubExe);
                        var payloadBytes = File.ReadAllBytes(payloadZip);
                        var marker = Encoding.ASCII.GetBytes("MLPAYLOAD_MARKER_V1");
                        var tmpExe = Path.Combine(Path.GetTempPath(), "installer_tmp.exe");
                        using (var fs = new FileStream(tmpExe, FileMode.Create, FileAccess.Write))
                        {
                            fs.Write(stubBytes, 0, stubBytes.Length);
                            fs.Write(marker, 0, marker.Length);
                            var lenBytes = BitConverter.GetBytes((long)payloadBytes.Length);
                            fs.Write(lenBytes, 0, lenBytes.Length);
                            fs.Write(payloadBytes, 0, payloadBytes.Length);
                        }
                        var finalPath = Path.Combine(Path.GetTempPath(), "MinecraftModPackInstaller.exe");
                        if (File.Exists(finalPath)) File.Delete(finalPath);
                        File.Move(tmpExe, finalPath);

                        Log("Built self-extracting .exe installer.");

                        // Ask where to save
                        var sfd = new SaveFileDialog
                        {
                            Title = "Save installer as",
                            FileName = "MinecraftModPackInstaller.exe",
                            Filter = "Executable (*.exe)|*.exe",
                            DefaultExt = ".exe"
                        };
                        string destPath;
                        if (sfd.ShowDialog() == true)
                        {
                            destPath = sfd.FileName;
                        }
                        else
                        {
                            destPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "MinecraftModPackInstaller.exe");
                        }
                        if (File.Exists(destPath)) File.Delete(destPath);
                        File.Copy(finalPath, destPath, true);
                        Log("Installer saved: " + destPath);
                        MessageBox.Show("Installer built successfully:\n" + destPath, "Build complete", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    finally
                    {
                        try { Directory.Delete(stubDir, true); } catch { }
                    }
                }
                finally
                {
                    try { Directory.Delete(stage, true); } catch { }
                }
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                UpdateBuildEnabled();
            }
        }

        private static void CopyDirectory(string source, string destination)
        {
            foreach (var dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(source, dir);
                Directory.CreateDirectory(Path.Combine(destination, rel));
            }
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(source, file);
                var destFile = Path.Combine(destination, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
                File.Copy(file, destFile, true);
            }
        }

        private const string StubSourceCode = @"using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;

class Program
{
    [DllImport(""user32.dll"", CharSet = CharSet.Auto)]
    static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);

    const uint MB_OK = 0;
    const uint MB_ICONERROR = 0x10;
    const uint MB_ICONINFO = 0x40;

    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            var ex = e.ExceptionObject as Exception;
            var msg = ex != null ? ex.ToString() : ""Unknown error"";
            try { File.AppendAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), ""MinecraftModLoader_crash.log""), msg + Environment.NewLine); } catch { }
            MessageBox(IntPtr.Zero, msg, ""Minecraft Mod Loader - Crash"", MB_OK | MB_ICONERROR);
        };

        try
        {
            var selfPath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(selfPath)) selfPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            Console.WriteLine(""Reading self: "" + selfPath);
            var bytes = File.ReadAllBytes(selfPath);
            var marker = System.Text.Encoding.ASCII.GetBytes(""MLPAYLOAD_MARKER_V1"");
            int idx = -1;
            for (int i = bytes.Length - marker.Length; i >= 0; i--)
            {
                bool ok = true;
                for (int j = 0; j < marker.Length; j++) { if (bytes[i + j] != marker[j]) { ok = false; break; } }
                if (ok) { idx = i; break; }
            }
            if (idx < 0) { Console.WriteLine(""No payload found.""); MessageBox(IntPtr.Zero, ""No payload found in installer."", ""Minecraft Mod Loader"", MB_OK | MB_ICONERROR); Console.ReadKey(); return; }
            int pos = idx + marker.Length;
            long len = BitConverter.ToInt64(bytes, pos); pos += 8;
            var payload = new byte[len];
            Buffer.BlockCopy(bytes, pos, payload, 0, (int)len);
            var tempDir = Path.Combine(Path.GetTempPath(), ""MinecraftModLoader_"" + Guid.NewGuid().ToString(""N""));
            Directory.CreateDirectory(tempDir);
            var zipPath = Path.Combine(tempDir, ""payload.zip"");
            File.WriteAllBytes(zipPath, payload);
            ZipFile.ExtractToDirectory(zipPath, tempDir, true);
            File.Delete(zipPath);
            Console.WriteLine(""Extracted to: "" + tempDir);

            // Read manifest
            string version = ""Minecraft"", launcherMode = ""legacy"", customInstaller = """", hintPath = """";
            var manifestPath = Path.Combine(tempDir, ""manifest.txt"");
            if (File.Exists(manifestPath))
            {
                foreach (var line in File.ReadAllLines(manifestPath))
                {
                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length == 2)
                    {
                        switch (parts[0].Trim())
                        {
                            case ""VERSION"": version = parts[1].Trim(); break;
                            case ""LAUNCHER_MODE"": launcherMode = parts[1].Trim(); break;
                            case ""CUSTOM_INSTALLER"": customInstaller = parts[1].Trim(); break;
                            case ""HINT_PATH"": hintPath = parts[1].Trim(); break;
                        }
                    }
                }
            }
            var safeVersion = version;
            foreach (var c in new[] { '<', '>', ':', '""', '/', '\\', '|', '?', '*' }) safeVersion = safeVersion.Replace(c, '_');
            safeVersion = safeVersion.Trim();
            // For legacy/TLauncher, reorder version to match TLauncher folder naming (e.g. ""NeoForge 1.21.1"")
            if (launcherMode == ""legacy"")
            {
                var vparts = safeVersion.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (vparts.Length == 2)
                {
                    var loaders = new[] { ""Forge"", ""NeoForge"", ""Fabric"", ""Quilt"" };
                    if (loaders.Contains(vparts[1], StringComparer.OrdinalIgnoreCase))
                    {
                        safeVersion = vparts[1] + "" "" + vparts[0];
                    }
                }
            }
            if (string.IsNullOrWhiteSpace(safeVersion)) safeVersion = ""Minecraft"";

            var logPath = Path.Combine(Path.GetTempPath(), ""MinecraftModLoader_install.log"");
            var desktopLog = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), ""MinecraftModLoader_install.log"");
            Action<string> log = msg => { Console.WriteLine(msg); try { File.AppendAllText(logPath, msg + Environment.NewLine); } catch { } try { File.AppendAllText(desktopLog, msg + Environment.NewLine); } catch { } };
            File.WriteAllText(logPath, ""Minecraft Mod Loader Installer"" + Environment.NewLine);
            try { File.WriteAllText(desktopLog, ""Minecraft Mod Loader Installer"" + Environment.NewLine); } catch { }
            log(""Version: "" + version);

            // Step 1: Launcher
            log(""[1/4] Installing launcher..."");
            if (launcherMode == ""custom"")
            {
                var launcherDir = Path.Combine(tempDir, ""launcher"");
                if (Directory.Exists(launcherDir))
                {
                    foreach (var inst in Directory.GetFiles(launcherDir, ""*.exe""))
                    {
                        log(""Running: "" + inst);
                        var proc = Process.Start(new ProcessStartInfo(inst) { UseShellExecute = true });
                        proc?.WaitForExit();
                        log(""Launcher installer exit code: "" + (proc != null ? proc.ExitCode.ToString() : ""unknown""));
                    }
                }
                else
                {
                    log(""ERROR: No launcher installer found in payload."");
                }
            }
            else
            {
                log(""Legacy launcher selected."");
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                log(""APPDATA path: "" + appData);
                var tlPath = Path.Combine(appData, "".tlauncher"");
                var tlVersions = Path.Combine(appData, "".tlauncher"", ""legacy"", ""Minecraft"", ""game"", ""versions"");
                log(""Checking for legacy launcher..."");
                log(""  .tlauncher exists: "" + Directory.Exists(tlPath));
                log(""  versions path exists: "" + Directory.Exists(tlVersions));
                var legacyFound = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), ""Minecraft Launcher"", ""MinecraftLauncher.exe""))
                    || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ""Microsoft"", ""WindowsApps"", ""MinecraftLauncher.exe""))
                    || Directory.Exists(tlPath)
                    || Directory.Exists(Path.Combine(appData, "".tlauncher"", ""legacy""))
                    || Directory.Exists(tlVersions);
                if (legacyFound)
                {
                    log(""Legacy launcher already installed."");
                }
                else
                {
                    log(""Legacy launcher not found. Opening download page..."");
                    log(""Please download and install Legacy Launcher from https://llaun.ch/en"");
                    log(""Then re-run this installer to install your mods."");
                    log(""Open this link in your browser: https://llaun.ch/en"");
                    log(""(Auto-open disabled to avoid errors in sandbox/VM environments.)"");
                    log(""Waiting for you to install the launcher (up to 5 minutes)..."");
                    log(""The installer will continue automatically once the launcher is detected."");
                    int waited = 0;
                    while (waited < 300)
                    {
                        System.Threading.Thread.Sleep(5000);
                        waited += 5;
                        var found = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), ""Minecraft Launcher"", ""MinecraftLauncher.exe""))
                            || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ""Microsoft"", ""WindowsApps"", ""MinecraftLauncher.exe""))
                            || Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "".minecraft""));
                        log(""  Waiting... ("" + waited + ""s) Launcher detected: "" + found);
                        if (found) { log(""Launcher detected! Continuing...""); break; }
                    }
                    if (waited >= 300)
                    {
                        log(""Timed out waiting for launcher. Continuing anyway..."");
                    }
                }
            }

            // Step 2: Detect game dir
            log(""[2/4] Detecting install location..."");
            string gameDir;
            if (launcherMode == ""legacy"")
            {
                var tlPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "".tlauncher"");
                var tlVersionsPath = Path.Combine(tlPath, ""legacy"", ""Minecraft"", ""game"", ""versions"");
                if (Directory.Exists(tlVersionsPath)) gameDir = tlVersionsPath;
                else if (Directory.Exists(tlPath)) gameDir = Path.Combine(tlPath, ""legacy"", ""Minecraft"", ""game"");
                else gameDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "".minecraft"");
            }
            else
            {
                var roots = new[] {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ""PrismLauncher"", ""instances""),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ""MultiMC"", ""instances""),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ""PolyMC"", ""instances""),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ""ATLauncher"", ""instances""),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ""curseforge"", ""minecraft"", ""Instances"")
                };
                gameDir = null;
                foreach (var r in roots)
                {
                    if (Directory.Exists(r)) { gameDir = r; break; }
                }
                if (gameDir == null)
                {
                    var searchDirs = new[] {
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ""Programs""),
                        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                    };
                    foreach (var p in searchDirs)
                    {
                        if (Directory.Exists(p))
                        {
                            var match = Directory.GetDirectories(p).FirstOrDefault(d => d.IndexOf(""minecraft"", StringComparison.OrdinalIgnoreCase) >= 0);
                            if (match != null) { gameDir = match; break; }
                        }
                    }
                }
                if (gameDir == null && !string.IsNullOrEmpty(hintPath) && Directory.Exists(hintPath)) gameDir = hintPath;
                if (gameDir == null) gameDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "".minecraft"");
            }
            Directory.CreateDirectory(gameDir);
            log(""Game directory: "" + gameDir);

            // Step 3: Create version folder
            log(""[3/4] Creating version: "" + safeVersion);
            var instanceDir = Path.Combine(gameDir, safeVersion);
            Directory.CreateDirectory(instanceDir);
            log(""Instance directory: "" + instanceDir);

            // Step 4: Copy content
            log(""[4/4] Installing content..."");
            foreach (var sub in new[] { ""mods"", ""resourcepacks"", ""shaderpacks"", ""config"" })
            {
                var srcDir = Path.Combine(tempDir, sub);
                if (Directory.Exists(srcDir))
                {
                    var destDir = Path.Combine(instanceDir, sub);
                    Directory.CreateDirectory(destDir);
                    foreach (var file in Directory.GetFiles(srcDir, ""*"", SearchOption.AllDirectories))
                    {
                        var rel = Path.GetRelativePath(srcDir, file);
                        var destFile = Path.Combine(destDir, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(destFile));
                        File.Copy(file, destFile, true);
                    }
                    log(""  Installed "" + sub);
                }
                else
                {
                    log(""  (no "" + sub + "" folder in payload)"");
                }
            }

            log(""=== Installation complete ==="");
            log(""Instance: "" + instanceDir);
            log(""Log saved to: "" + logPath);
            log(""Log also saved to Desktop: MinecraftModLoader_install.log"");
            Console.WriteLine();
            Console.WriteLine(""=== Installation complete ==="");
            Console.WriteLine(""Instance: "" + instanceDir);
            Console.WriteLine(""Log saved to: "" + logPath);
            Console.WriteLine(""Log also saved to Desktop: MinecraftModLoader_install.log"");
            Console.WriteLine();
            Console.WriteLine(""Press any key to exit..."");
            MessageBox(IntPtr.Zero, ""Installation complete!\\nInstance: "" + instanceDir + ""\\n\\nLog saved to Desktop."", ""Minecraft Mod Loader"", MB_OK | MB_ICONINFO);
            Console.ReadKey();
            try { Directory.Delete(tempDir, true); } catch { }
        }
        catch (Exception ex)
        {
            Console.WriteLine(""Error: "" + ex.Message);
            Console.WriteLine(""Press any key to exit..."");
            MessageBox(IntPtr.Zero, ""Error: "" + ex.Message + ""\\n\\nLog saved to Desktop."", ""Minecraft Mod Loader - Error"", MB_OK | MB_ICONERROR);
            Console.ReadKey();
        }
    }
}
";
        private const string StubCsproj = @"<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <SelfContained>true</SelfContained>
    <PublishSingleFile>true</PublishSingleFile>
    <DebugType>none</DebugType>
    <ApplicationIcon>installer.ico</ApplicationIcon>
  </PropertyGroup>
</Project>";
    }
}
