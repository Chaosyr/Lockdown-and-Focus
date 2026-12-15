using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lockdown_and_Focus;

/// <summary>Reads locally exported vanilla textures, never portraits, executable mods or remote images.</summary>
internal sealed class SliderIconPack
{
    private static readonly Dictionary<string,string> AbilityIds = new(StringComparer.Ordinal)
    {
        ["Airborne"] = "Flying",
        ["Mighty Leap"] = "Reach",
        ["Loose Tail"] = "TailOnHit",
        ["Sharp Quills"] = "Sharp",
        ["Bifurcated Strike"] = "SplitStrike",
        ["Touch of Death"] = "Deathtouch",
        ["Waterborne"] = "Submerge",
        ["Burrower"] = "WhackAMole",
        ["Detonator"] = "ExplodeOnDeath",
        ["Repulsive"] = "PreventAttack",
        ["Attack Conduit"] = "ConduitBuffAttack",
        ["Null Conduit"] = "ConduitNull",
        ["Leader"] = "BuffNeighbours",
        ["Brittle"] = "Brittle",
        ["Gem Dependant"] = "GemDependant",
        ["Great Mox"] = "GainGemTriple",
        ["Trifurcated Strike"] = "TriStrike",
        ["Armored"] = "DeathShield",
        ["Stinky"] = "DebuffEnemy",
        ["Double Strike"] = "DoubleStrike",
        ["Bone Digger"] = "BoneDigger",
        ["Fledgling"] = "Evolve",
        ["Brood Parasite"] = "CreateEgg",
        ["Unkillable"] = "DrawCopyOnDeath",
        ["Rabbit Hole"] = "DrawRabbits",
        ["Guardian"] = "GuardDog",
        ["Sprinter"] = "Strafe",
        ["Hefty"] = "StrafePush",
        ["Dam Builder"] = "CreateDams",
        ["Bone King"] = "QuadrupleBones",
        ["Worthy Sacrifice"] = "TripleBlood",
        ["Ant Spawner"] = "DrawAnt",
        ["Green Mox"] = "GainGemGreen",
        ["Orange Mox"] = "GainGemOrange",
        ["Blue Mox"] = "GainGemBlue",
        ["Steel Trap"] = "SteelTrap",
        ["Many Lives"] = "Sacrificial",
        ["Nano Armor"] = "DeathShield",
        ["Annoying"] = "BuffEnemy",
        ["Made of Stone"] = "MadeOfStone",
        ["Blood Lust"] = "GainAttackOnKill",
        ["Swapper"] = "SwapStats",
        ["Ruby Heart"] = "DropRubyOnDeath",
        ["Gem Animator"] = "BuffGems",
        ["Buff When Powered"] = "CellBuffSelf",
        ["Trifurcated When Powered"] = "CellTriStrike",
        ["Energy Conduit"] = "ConduitEnergy",
        ["Spawn Conduit"] = "ConduitFactory",
        ["Healing Conduit"] = "ConduitHeal",
        ["Gem Spawn Conduit"] = "ConduitSpawnGems",
    };
    private readonly Dictionary<string,string> files = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,BitmapSource?> cache = new(StringComparer.OrdinalIgnoreCase);
    internal int Count => files.Count;
    internal SliderIconPack(string? directory)
    {
        if (directory is null || !Directory.Exists(directory)) return;
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (string path in Directory.EnumerateFiles(directory,"*.png",options).OrderBy(p=>p,StringComparer.OrdinalIgnoreCase))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith("ability_",StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("stat_",StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("statIcon_",StringComparison.OrdinalIgnoreCase))
                files.TryAdd(name,path);
        }
    }

    internal BitmapSource? Ability(string name) => AbilityIds.TryGetValue(name,out string? id) ? Load("ability_"+id) : null;
    internal BitmapSource? Stat(string name) => Load("stat_"+name) ?? Load("statIcon_"+name) ?? Load("stat_icon_"+name);

    private BitmapSource? Load(string name)
    {
        if (cache.TryGetValue(name,out var cached)) return cached;
        BitmapSource? result = null;
        if (files.TryGetValue(name,out string? path))
        {
            try
            {
                if (new FileInfo(path).Length <= 4*1024*1024)
                {
                    using var stream = File.OpenRead(path);
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = 128;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    result = bitmap;
                }
            }
            catch (Exception) { /* Text remains available for missing or unreadable icons. */ }
        }
        cache[name] = result;
        return result;
    }

    internal static FrameworkElement Display(BitmapSource? image,string label,double size)
    {
        if (image is null) return new TextBlock { Text=label,TextWrapping=TextWrapping.Wrap,FontSize=11,TextAlignment=TextAlignment.Center,ToolTip=label };
        var view = new Image { Source=image,Width=size,Height=size,Stretch=Stretch.Uniform,ToolTip=label };
        RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.NearestNeighbor);
        System.Windows.Automation.AutomationProperties.SetName(view,label);
        return view;
    }
}
