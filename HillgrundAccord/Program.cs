using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

if (args.Length == 0 || args[0] is "-h" or "--help")
{
    Console.WriteLine("Hillgrund Accord — Restore the Hillgrund dialogue conditions and tomb lighting.");
    Console.WriteLine("Run from a Skyrim Special Edition Synthesis group. See README.md for the required sources.");
    return args.Length == 0 ? 2 : 0;
}

return await SynthesisPipeline.Instance
    .AddPatch<ISkyrimMod, ISkyrimModGetter>(HillgrundAccordPatch.Apply)
    .SetTypicalOpen(GameRelease.SkyrimSE, "HillgrundAccord.esp")
    .Run(args);
