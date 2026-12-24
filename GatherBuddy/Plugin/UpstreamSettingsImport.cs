using Dalamud.Plugin;
using System;
using System.IO;

namespace GatherBuddy.Plugin;

/// <summary>
/// Fork addition: on the first launch, copies the settings and lists of GatherBuddy Reborn. The originals are only read.
/// </summary>
internal static class UpstreamSettingsImport
{
    public static void Run(IDalamudPluginInterface pluginInterface)
    {
        var target = pluginInterface.ConfigFile.FullName;
        if (pluginInterface.ConfigFile.Directory is not { } root)
        {
            return;
        }

        try
        {
            if (Copy(root.FullName, target, pluginInterface.ConfigDirectory.FullName))
            {
                Dalamud.Chat.Print("[Crafters Paradise] Copied your GatherBuddy Reborn settings and lists.");
            }
        }
        catch (Exception e)
        {
            GatherBuddy.Log.Error($"Could not copy the GatherBuddy Reborn settings:\n{e}");
            Dalamud.Chat.PrintError("[Crafters Paradise] Your GatherBuddy Reborn settings could not be copied. They were not changed. See /xllog.");
        }
    }

    internal static bool Copy(string root, string targetFile, string targetDirectory)
    {
        var sourceFile = Path.Combine(root, $"{GatherBuddy.InternalName}.json");
        var sourceDirectory = Path.Combine(root, GatherBuddy.InternalName);
        if (File.Exists(targetFile) || !File.Exists(sourceFile))
        {
            return false;
        }

        if (Directory.Exists(sourceDirectory))
        {
            foreach (var file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                var destination = Path.Combine(targetDirectory, Path.GetRelativePath(sourceDirectory, file));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                if (!File.Exists(destination))
                {
                    CopyFile(file, destination);
                }
            }
        }

        // Last, because its presence marks the import as done.
        CopyFile(sourceFile, targetFile);
        return true;
    }

    private static void CopyFile(string source, string destination)
    {
        if (!source.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(source, destination);
            return;
        }

        // Older files store type names together with the assembly name, which is different in this fork.
        var text = File.ReadAllText(source);
        File.WriteAllText(destination, text.Replace($", {GatherBuddy.InternalName}\"", $", {GatherBuddy.PluginInternalName}\""));
    }
}
