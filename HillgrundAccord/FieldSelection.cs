using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace Hillgrund;

// Version-bound operation. No plugin creation, allocation, serialization,
// source modification, discovery, filesystem access, or pipeline registration.
// The caller verifies the donor files and the effective records in the supplied load order.
public static class TwoRecordOperation
{
    public static readonly FormKey CellKey = FormKey.Factory("015261:Skyrim.esm");
    public static readonly FormKey InfoKey = FormKey.Factory("0A8500:Skyrim.esm");
    public const string SurvivorSha256 = "df38fb7fb45941cf2778443d2685171edffbfd30866fd016960e1bcfcd0a8c60";
    public const string UssepSha256 = "5ea5503d56e2010eba419af624f9e715895975053f956cd7e96010c3ea8883f9";
    public const string EnvironmentSha256 = "b0c89af18eac8e7b970244650c7e7fbf4380c1759c610f263ee4b6c11ad354d4";
    public const string Cubemap = "data\\textures\\cubemaps\\mx_dungeoncube_e.dds";

    static void Need(bool value, string reason)
    {
        if (!value) throw new InvalidOperationException("Agna 1.2 guard: " + reason);
    }
    internal static Cell.TranslationMask SelectedCell() => new(false)
    {
        Lighting = true, LightingTemplate = true, ImageSpace = true,
        SkyAndWeatherFromRegion = true, WaterHeight = true, WaterEnvironmentMap = true
    };
    static Cell.TranslationMask PreservedCell() => new(true)
    {
        Lighting = false, LightingTemplate = false, ImageSpace = false,
        SkyAndWeatherFromRegion = false, WaterHeight = false,
        WaterEnvironmentMap = false, Flags = false
    };
    static DialogResponses.TranslationMask SelectedInfo() => new(false) { Conditions = true };
    static DialogResponses.TranslationMask PreservedInfo() => new(true) { Conditions = false };

    public sealed record Result(Cell Cell, DialogResponses Info, Cell CellBefore, DialogResponses InfoBefore, bool CellChanged, bool InfoChanged);

    // Return copies. Even an exception leaves both supplied working records intact.
    // The INFO base must be authored Survivor 1.2 or this exact already-patched result;
    // nothing copies USSEP's older response text, VMAD, flags, or topic linkage.
    public static Result Prepare(
        ICellGetter effectiveCell, IDialogResponsesGetter effectiveInfo,
        ICellGetter officialLuxWaterCell, IDialogResponsesGetter ussepInfo,
        IDialogResponsesGetter survivorInfo)
    {
        Need(effectiveCell.FormKey == CellKey && officialLuxWaterCell.FormKey == CellKey, "CELL identity");
        Need(effectiveInfo.FormKey == InfoKey && ussepInfo.FormKey == InfoKey && survivorInfo.FormKey == InfoKey, "INFO identity");
        Need(!effectiveCell.IsDeleted && !effectiveInfo.IsDeleted && !officialLuxWaterCell.IsDeleted && !ussepInfo.IsDeleted && !survivorInfo.IsDeleted, "deleted target or donor");
        Need(survivorInfo.Conditions.Count == 2 && ussepInfo.Conditions.Count == 3, "exact 1.2/USSEP condition counts");
        Need(DialogResponsesMixIn.Equals(effectiveInfo, survivorInfo, PreservedInfo()), "working INFO lost or changed authored non-condition content");
        Need(DialogResponsesMixIn.Equals(effectiveInfo, survivorInfo, SelectedInfo())
             || DialogResponsesMixIn.Equals(effectiveInfo, ussepInfo, SelectedInfo()), "unreviewed current INFO conditions");

        // These specific field checks supplement the whole-file donor hashes.
        Need(officialLuxWaterCell.Lighting is not null, "official lighting block absent");
        Need(officialLuxWaterCell.LightingTemplate.FormKey == FormKey.Factory("9F392A:Lux.esp"), "lighting template");
        Need(officialLuxWaterCell.ImageSpace.FormKey == FormKey.Factory("0975CF:Lux.esp"), "imagespace");
        Need(officialLuxWaterCell.SkyAndWeatherFromRegion.FormKey == FormKey.Factory("0C5858:Skyrim.esm"), "sky/weather region");
        Need(officialLuxWaterCell.WaterHeight == 0f, "water height");
        Need(string.Equals(officialLuxWaterCell.WaterEnvironmentMap, Cubemap, StringComparison.OrdinalIgnoreCase), "cubemap");
        Need((officialLuxWaterCell.Flags & Cell.Flag.ShowSky) != 0, "donor ShowSky");
        Need(officialLuxWaterCell.Water.IsNull && effectiveCell.Water.IsNull, "unexpected water type; do not erase it");

        var cell = effectiveCell.DeepCopy();
        var info = effectiveInfo.DeepCopy();
        cell.DeepCopyIn(officialLuxWaterCell, SelectedCell());
        cell.Flags = (effectiveCell.Flags & ~Cell.Flag.ShowSky) | (officialLuxWaterCell.Flags & Cell.Flag.ShowSky);
        info.DeepCopyIn(ussepInfo, SelectedInfo());

        Need(CellMixIn.Equals(cell, officialLuxWaterCell, SelectedCell()), "selected CELL values differ from official donor");
        Need(CellMixIn.Equals(cell, effectiveCell, PreservedCell()), "unselected CELL field, child, group metadata or identity changed");
        Need((cell.Flags & ~Cell.Flag.ShowSky) == (effectiveCell.Flags & ~Cell.Flag.ShowSky), "unselected DATA bits changed");
        Need(DialogResponsesMixIn.Equals(info, ussepInfo, SelectedInfo()), "selected CTDA sequence differs from USSEP");
        Need(DialogResponsesMixIn.Equals(info, effectiveInfo, PreservedInfo()), "authored INFO content changed");
        Need(cell.FormKey == effectiveCell.FormKey && info.FormKey == effectiveInfo.FormKey, "identity changed");
        return new Result(cell, info, effectiveCell.DeepCopy(), effectiveInfo.DeepCopy(),
            !CellMixIn.Equals(cell, effectiveCell, new Cell.TranslationMask(true)),
            !DialogResponsesMixIn.Equals(info, effectiveInfo, new DialogResponses.TranslationMask(true)));
    }

}
