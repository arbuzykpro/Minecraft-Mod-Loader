using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace MinecraftModLoader
{
    /// <summary>
    /// Makes the zip people share: the installer exe, unchanged so its signature stays valid,
    /// and the modpack file that Installer/Program.cs reads.
    /// </summary>
    public static class PackageBuilder
    {
        private const string InstallerName = "MinecraftModPackInstaller.exe";
        private const string PackName = "modpack.mlpack";

        /// <param name="contentFolders">Target subfolder (e.g. "mods") to source folder.</param>
        /// <param name="launcherPath">Custom launcher installer, or null for Legacy Launcher.</param>
        public static void Build(Stream stub, string version, IReadOnlyDictionary<string, string> contentFolders,
            string? launcherPath, string outputPath, Action<string> log)
        {
            var id = Guid.NewGuid().ToString("N");
            var packPath = Path.Combine(Path.GetTempPath(), "MinecraftModLoader_" + id + ".mlpack");
            // Built next to the target, so a failed build never leaves a broken zip behind.
            var partPath = outputPath + "." + id + ".part";
            try
            {
                using (var zip = ZipFile.Open(packPath, ZipArchiveMode.Create, Encoding.UTF8))
                {
                    using (var writer = new StreamWriter(zip.CreateEntry("manifest.txt").Open(), new UTF8Encoding(false)))
                    {
                        writer.Write("VERSION=" + version.Trim() + "\n");
                        writer.Write("LAUNCHER_MODE=" + (launcherPath != null ? "custom" : "legacy") + "\n");
                    }

                    if (launcherPath != null)
                    {
                        zip.CreateEntryFromFile(launcherPath, "launcher/" + Path.GetFileName(launcherPath));
                        log("Added launcher installer.");
                    }

                    foreach (var (target, source) in contentFolders)
                    {
                        zip.CreateEntry(target + "/");
                        var count = 0;
                        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
                        {
                            var relative = Path.GetRelativePath(source, file).Replace(Path.DirectorySeparatorChar, '/');
                            zip.CreateEntryFromFile(file, target + "/" + relative);
                            count++;
                        }
                        log("Added " + target + " (" + count + " files)");
                    }
                }

                using (var output = ZipFile.Open(partPath, ZipArchiveMode.Create))
                {
                    using (var installer = output.CreateEntry(InstallerName).Open()) stub.CopyTo(installer);
                    output.CreateEntryFromFile(packPath, PackName, CompressionLevel.NoCompression);
                }
                File.Move(partPath, outputPath, true);
            }
            finally
            {
                try { File.Delete(packPath); } catch { }
                try { File.Delete(partPath); } catch { }
            }
        }
    }
}
