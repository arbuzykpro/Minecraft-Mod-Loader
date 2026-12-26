using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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

        private async void Build_Click(object sender, RoutedEventArgs e)
        {
            if (!IsReady())
            {
                MessageBox.Show("Please complete all steps first.", "Not ready", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var version = (VersionCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? VersionCombo.Text;
            var launcher = RbCustom.IsChecked == true ? _customLauncherPath : null;
            var folders = SelectedCategories().ToDictionary(TargetSubfolder, c => _categoryFolders[c]);

            // Ask where to save
            const string fileName = "MinecraftModPack.zip";
            var sfd = new SaveFileDialog
            {
                Title = "Save modpack as",
                FileName = fileName,
                Filter = "Zip file (*.zip)|*.zip",
                DefaultExt = ".zip"
            };
            var destPath = sfd.ShowDialog() == true
                ? sfd.FileName
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), fileName);

            // Lock the window while building, but keep it responsive
            var root = (UIElement)Content;
            root.IsEnabled = false;
            try
            {
                Log("Building installer for " + version + "...");
                await Task.Run(() =>
                {
                    using var stub = typeof(MainWindow).Assembly.GetManifestResourceStream("InstallerStub.exe")
                        ?? throw new InvalidOperationException("The installer template is missing from this app.");
                    PackageBuilder.Build(stub, version, folders, launcher, destPath, Log);
                });
                Log("Modpack saved: " + destPath);
                MessageBox.Show("Modpack built:\n" + destPath + "\n\nShare this zip. Tell people to use Extract All before opening the installer.", "Build complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                root.IsEnabled = true;
                UpdateBuildEnabled();
            }
        }
    }
}
