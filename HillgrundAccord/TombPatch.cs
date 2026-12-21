using Mutagen.Bethesda;
using Noggog;
using System.Security.Cryptography;
using Hillgrund;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

internal static class HillgrundAccordPatch
{
    private static readonly FormKey Topic = FormKey.Factory("0A84FA:Skyrim.esm");
    private static readonly FormKey Sibling = FormKey.Factory("0A8501:Skyrim.esm");
    private static readonly ModKey Survivor = ModKey.FromNameAndExtension("HillgrundSurvivor.esp");
    private static readonly ModKey Unofficial = ModKey.FromNameAndExtension("Unofficial Skyrim Special Edition Patch.esp");
    private static readonly ModKey WaterPatch = ModKey.FromNameAndExtension("Lux - Water for ENB patch.esp");

    private static ICellGetter? FindCell(ISkyrimModGetter mod) => mod.Cells.SelectMany(b => b.SubBlocks)
        .SelectMany(b => b.Cells).SingleOrDefault(c => c.FormKey == TwoRecordOperation.CellKey);

    internal static void Apply(IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        var mods = state.LoadOrder.ListedOrder.Where(x => x.Enabled && x.Mod is not null).Select(x => x.Mod!).ToArray();
        ISkyrimModGetter Donor(ModKey key, string requiredHash)
        {
            var mod = mods.SingleOrDefault(m => m.ModKey == key) ?? throw new InvalidOperationException($"Enable {key} and its masters.");
            using var stream = File.OpenRead(Path.Combine(state.DataFolderPath.ToString(), key.FileName.String));
            if (!Convert.ToHexString(SHA256.HashData(stream)).Equals(requiredHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Unreviewed version of {key}. Check the supported files in README.md.");
            return mod;
        }
        var survivor = Donor(Survivor, TwoRecordOperation.SurvivorSha256);
        var fixes = Donor(Unofficial, TwoRecordOperation.UssepSha256);
        var water = Donor(WaterPatch, TwoRecordOperation.EnvironmentSha256);
        static bool ContainsInfo(ISkyrimModGetter mod, FormKey key) => mod.DialogTopics.SelectMany(t => t.Responses).Any(r => r.FormKey == key);
        var chain = new[] { Topic.ModKey, Unofficial, Survivor };
        if (!mods.Where(m => m.DialogTopics.ContainsKey(Topic)).Select(m => m.ModKey).SequenceEqual(chain) ||
            !mods.Where(m => ContainsInfo(m, TwoRecordOperation.InfoKey)).Select(m => m.ModKey).SequenceEqual(chain) ||
            !mods.Where(m => ContainsInfo(m, Sibling)).Select(m => m.ModKey).SequenceEqual(chain.Take(2)))
            throw new InvalidOperationException("Unexpected topic, response or sibling contributor. Review the dialogue in xEdit.");
        var authorTopic = survivor.DialogTopics[Topic];
        var authorInfo = authorTopic.Responses.Single();
        var ussepTopic = fixes.DialogTopics[Topic];
        var fixedInfo = ussepTopic.Responses.Single(i => i.FormKey == TwoRecordOperation.InfoKey);
        if (authorTopic.IsDeleted || authorInfo.FormKey != TwoRecordOperation.InfoKey || ussepTopic.Responses.Single(i => i.FormKey == Sibling).IsDeleted)
            throw new InvalidOperationException("Unexpected target or inherited sibling in the dialogue sources.");
        var localTopic = state.PatchMod.DialogTopics.TryGetValue(Topic, out var storedTopic) ? storedTopic : null;
        var localInfo = localTopic?.Responses.SingleOrDefault(i => i.FormKey == TwoRecordOperation.InfoKey);
        if (localTopic?.IsDeleted == true || (localInfo is null && ContainsInfo(state.PatchMod, TwoRecordOperation.InfoKey)))
            throw new InvalidOperationException("The in-progress group deleted or reparented the dialogue.");

        var cellContext = state.LinkCache.ResolveContext<ICell, ICellGetter>(TwoRecordOperation.CellKey);
        var localCell = FindCell(state.PatchMod);
        var winner = localCell ?? cellContext.Record;
        var donorCell = FindCell(water) ?? throw new InvalidOperationException("The official patch is missing the tomb cell.");
        var known = new HashSet<ModKey> { Topic.ModKey, Unofficial, Survivor, WaterPatch, ModKey.FromNameAndExtension("Lux.esp") };
        var mask = TwoRecordOperation.SelectedCell();
        if (!mods.Where(m => known.Contains(m.ModKey)).Select(FindCell).OfType<ICellGetter>()
            .Any(c => CellMixIn.Equals(c, winner, mask) && (c.Flags & Cell.Flag.ShowSky) == (winner.Flags & Cell.Flag.ShowSky)))
            throw new InvalidOperationException("Another mod chose different lighting or water fields. Review the winning tomb cell.");
        var effectiveInfo = (IDialogResponsesGetter?)localInfo ?? authorInfo;
        var prepared = TwoRecordOperation.Prepare(winner, effectiveInfo, donorCell, fixedInfo, authorInfo);
        if (prepared.CellChanged)
        {
            var output = cellContext.GetOrAddAsOverride(state.PatchMod);
            if (localCell is null && (output.Temporary.Count != 0 || output.Persistent.Count != 0))
                throw new InvalidOperationException("Materializing the tomb cell would carry unrelated child records.");
            output.DeepCopyIn(prepared.Cell, mask);
            output.Flags = (output.Flags & ~Cell.Flag.ShowSky) | (prepared.Cell.Flags & Cell.Flag.ShowSky);
            if (!CellMixIn.Equals(output, prepared.Cell, mask) ||
                !CellMixIn.Equals(output, winner, new Cell.TranslationMask(true) { Lighting = false, LightingTemplate = false,
                    ImageSpace = false, SkyAndWeatherFromRegion = false, WaterHeight = false, WaterEnvironmentMap = false,
                    Flags = false, Persistent = false, Temporary = false }))
                throw new InvalidOperationException("The materialized tomb override differs outside the selected fields.");
        }
        if (!prepared.InfoChanged) return;
        if (localTopic is null)
        {
            localTopic = authorTopic.DeepCopy(new DialogTopic.TranslationMask(true) { Responses = false });
            state.PatchMod.DialogTopics.Add(localTopic);
        }
        if (localInfo is null) localTopic.Responses.Add(prepared.Info);
        else localInfo.DeepCopyIn(prepared.Info, new DialogResponses.TranslationMask(false) { Conditions = true });
    }
}
