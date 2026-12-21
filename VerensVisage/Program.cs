// AI-generated Skyrim Special Edition Synthesis patcher.
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

using Mutagen.Bethesda.Archives;
using System.Security.Cryptography;

namespace VerensVisage;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "--help" or "-h")
        {
            Console.WriteLine("Veren’s Visage | Run from Synthesis for Skyrim Special Edition. See README.md.");
            return args.Length == 0 ? 2 : 0;
        }
        return await SynthesisPipeline.Instance.AddPatch<ISkyrimMod, ISkyrimModGetter>(Run)
            .SetTypicalOpen(GameRelease.SkyrimSE, "VerensVisage.esp").Run(args);
    }

    static void Run(IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        var mods = state.LoadOrder.ListedOrder.Where(x => x.Enabled && x.Mod != null && x.Mod.ModKey != state.PatchMod.ModKey)
            .Select(x => x.Mod!).ToArray();
        Apply(state.PatchMod, mods, state.DataFolderPath.ToString());
    }

    internal static int Apply(ISkyrimMod output, ISkyrimModGetter[] mods, string data)
    {
        // Never change the format chosen by other patchers in a shared output.
        if (output.ModKey.ToString().Equals("VerensVisage.esp", StringComparison.OrdinalIgnoreCase)
            && !output.EnumerateMajorRecords().Any(x => x.FormKey.ModKey == output.ModKey))
            output.IsSmallMaster = true;
        var donorIndex = Array.FindIndex(mods, m => Name(m).Equals(DonorName, StringComparison.OrdinalIgnoreCase));
        if (donorIndex < 0)
        {
            Console.WriteLine($"Skipped: {DonorName} is not enabled.");
            return 0;
        }
        var donorMod = mods[donorIndex];
        int written = 0, skipped = 0;
        foreach (var donor in donorMod.Npcs.Records)
        {
            var key = donor.FormKey;
            if (key != FormKey.Factory("0341FE:Skyrim.esm")) continue;
            var history = mods.Where(m => m.Npcs.ContainsKey(key)).ToArray();
            var winnerMod = history[^1];
            int donorSlot = Array.IndexOf(history, donorMod);
            if (donorSlot <= 0 || !Competitors.Contains(Name(winnerMod)))
            {
                skipped++;
                continue;
            }
            var earlier = history.Take(donorSlot).ToArray();
            var later = history.Skip(donorSlot + 1).ToArray();
            if (earlier.Any(m => !Baselines.Contains(Name(m))) || later.Any(m => !Competitors.Contains(Name(m))))
            {
                skipped++;
                continue;
            }
            var baseline = earlier[^1].Npcs[key];
            var winner = winnerMod.Npcs[key];
            INpcGetter starting = output.Npcs.TryGetValue(key, out var previous) ? previous : winner;
            if (!MatchesIdentity(winner, starting) || !MatchesIdentity(donor, baseline) || later.Any(m => !MatchesIdentity(donor, m.Npcs[key])))
            {
                skipped++;
                continue;
            }
            var selected = FaceMask(true);
            var retained = FaceMask(false);
            if (NpcMixIn.Equals(starting, donor, selected) || !AllowedHeadParts(starting, baseline, donor)
                || later.Any(m => !AllowedHeadParts(m.Npcs[key], baseline, donor))
                || !FaceFields.All(mask =>
                (NpcMixIn.Equals(starting, baseline, mask) || NpcMixIn.Equals(starting, donor, mask))
                && later.All(m => NpcMixIn.Equals(m.Npcs[key], baseline, mask) || NpcMixIn.Equals(m.Npcs[key], donor, mask))))
            {
                skipped++;
                continue;
            }
            if (!ReviewedFaceInputs(mods, data, donor, starting))
            {
                Console.WriteLine("Veren skipped: race, head parts, weight, USSEP version or FaceGen sources differ.");
                skipped++;
                continue;
            }
            var before = starting.DeepCopy();
            var patched = output.Npcs.GetOrAddAsOverride(winner);
            patched.DeepCopyIn(donor, selected);
            if (!NpcMixIn.Equals(patched, donor, selected) || !NpcMixIn.Equals(patched, before, retained))
                throw new InvalidDataException($"Field verification failed for {key}.");
            written++;
        }
        Console.WriteLine($"Wrote {written} NPC override(s). Skipped {skipped} donor record(s).");
        return written;
    }

    const string DonorName = "Unofficial Skyrim Special Edition Patch.esp";
    static readonly HashSet<string> Baselines = new(StringComparer.OrdinalIgnoreCase)
    {
        "Skyrim.esm", "Update.esm", "Dawnguard.esm", "HearthFires.esm", "Dragonborn.esm", "Unofficial Skyrim Special Edition Patch.esp"
    };
    static readonly HashSet<string> Competitors = new(StringComparer.OrdinalIgnoreCase)
    {
        "Immersive Weapons.esp"
    };
    static string Name(ISkyrimModGetter mod) => mod.ModKey.ToString();

    static bool MatchesIdentity(INpcGetter x, INpcGetter y) =>
        !x.IsDeleted && !y.IsDeleted &&
        x.Template.FormKey.IsNull && y.Template.FormKey.IsNull &&
        x.Race.FormKey == y.Race.FormKey && x.WornArmor.FormKey == y.WornArmor.FormKey &&
        (((uint)x.Configuration.Flags ^ (uint)y.Configuration.Flags) & 1u) == 0;

    // Immersive Weapons 2 supplies a third head-part list on this actor.
    // Accept that exact public list, vanilla, or USSEP; reject all other looks.
    static readonly FormKey[] KnownWeaponHeadParts =
    [
        FormKey.Factory("02425E:Skyrim.esm"), FormKey.Factory("051054:Skyrim.esm"),
        FormKey.Factory("08555F:Skyrim.esm"), FormKey.Factory("0C7123:Skyrim.esm"),
        FormKey.Factory("0CDDA9:Skyrim.esm")
    ];

    static bool AllowedHeadParts(INpcGetter actor, INpcGetter original, INpcGetter donor)
    {
        var partMask = new Npc.TranslationMask(false) { HeadParts = true };
        return NpcMixIn.Equals(actor, donor, partMask) || NpcMixIn.Equals(actor, original, partMask)
            || actor.HeadParts?.Select(p => p.FormKey).SequenceEqual(KnownWeaponHeadParts) == true;
    }

    static readonly Npc.TranslationMask[] FaceFields =
    [
        new Npc.TranslationMask(false) { HairColor = true },
        new Npc.TranslationMask(false) { HeadTexture = true },
        new Npc.TranslationMask(false) { FaceMorph = true },
        new Npc.TranslationMask(false) { FaceParts = true },
        new Npc.TranslationMask(false) { TextureLighting = true },
        new Npc.TranslationMask(false) { TintLayers = true },
    ];

    static Npc.TranslationMask FaceMask(bool face) => new(!face)
    {
        HeadParts = face,
        HairColor = face,
        HeadTexture = face,
        FaceMorph = face,
        FaceParts = face,
        TextureLighting = face,
        TintLayers = face,
    };

    static bool ReviewedFaceInputs(ISkyrimModGetter[] mods, string data, INpcGetter donor, INpcGetter actor)
    {
        if (actor.Weight != 30 || donor.Race.FormKey != FormKey.Factory("013742:Skyrim.esm"))
            return false;
        var vanilla = mods.FirstOrDefault(m => Name(m).Equals("Skyrim.esm", StringComparison.OrdinalIgnoreCase));
        var race = mods.LastOrDefault(m => m.Races.ContainsKey(actor.Race.FormKey));
        if (vanilla == null || race == null || !vanilla.Races.TryGetValue(actor.Race.FormKey, out var originalRace))
            return false;
        var headData = new Race.TranslationMask(false) { HeadData = new Race.TranslationMask(true).HeadData };
        if (!RaceMixIn.Equals(originalRace, race.Races[actor.Race.FormKey], headData))
            return false;
        if (donor.HeadParts == null || donor.HeadParts.Count == 0 || donor.HeadParts.Any(h =>
            mods.LastOrDefault(m => m.HeadParts.ContainsKey(h.FormKey))?.ModKey != vanilla.ModKey))
            return false;
        // The reference plugin binds the head definition to the two checked FaceGen assets.
        var official = mods.Single(m => Name(m).Equals(DonorName, StringComparison.OrdinalIgnoreCase));
        using var plugin = File.OpenRead(Path.Combine(data, Name(official)));
        if (!Convert.ToHexString(SHA256.HashData(plugin)).Equals("5EA5503D56E2010EBA419AF624F9E715895975053F956CD7E96010C3EA8883F9", StringComparison.Ordinal))
            return false;
        var mesh = @"meshes\actors\character\facegendata\facegeom\skyrim.esm\000341fe.nif";
        var tint = @"textures\actors\character\facegendata\facetint\skyrim.esm\000341fe.dds";
        var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [mesh] = "D1209AEBB4CFFCF66AB930B66A3F392B5F52C8D81A08AAB2C8368032105D7F25",
            [tint] = "ACE1C0237D1757D6DBB25114D54C38F28033984A8BCC63C4315ACEEEE61A3ACD"
        };
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, digest) in expected)
        {
            string loose = Path.Combine(data, path);
            if (!File.Exists(loose)) continue;
            using var input = File.OpenRead(loose);
            if (!Convert.ToHexString(SHA256.HashData(input)).Equals(digest)) return false;
        }
        foreach (var file in Directory.EnumerateFiles(data, "*.bsa"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            bool officialMesh = name.Equals(Path.GetFileNameWithoutExtension(DonorName), StringComparison.OrdinalIgnoreCase);
            bool officialTint = name.Equals(Path.GetFileNameWithoutExtension(DonorName) + " - Textures", StringComparison.OrdinalIgnoreCase);
            // These vanilla files load below USSEP and can contain the uncorrected face.
            if (name.Equals("Skyrim - Meshes0", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Skyrim - Meshes1", StringComparison.OrdinalIgnoreCase) ||
                Enumerable.Range(0, 9).Any(i => name.Equals($"Skyrim - Textures{i}", StringComparison.OrdinalIgnoreCase)))
                continue;
            var archive = Archive.CreateReader(GameRelease.SkyrimSE, file);
            try
            {
                foreach (var (path, digest) in expected)
                {
                    if (!archive.TryGetFolder(Path.GetDirectoryName(path)!, out var folder)) continue;
                    var matches = folder.Files.Where(entry => entry.Path.Replace('/', '\\').Equals(path, StringComparison.OrdinalIgnoreCase)).ToArray();
                    if (matches.Length == 0) continue;
                    if (matches.Length != 1 || !Convert.ToHexString(SHA256.HashData(matches[0].GetBytes())).Equals(digest))
                        return false;
                    if ((officialMesh && path == mesh) || (officialTint && path == tint)) found.Add(path);
                }
            }
            finally { (archive as IDisposable)?.Dispose(); }
        }
        return found.Count == 2;
    }
}
