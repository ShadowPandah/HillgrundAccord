# Hillgrund Accord

**Dialogue and lighting compatibility for Hillgrund's Tomb.** Hillgrund Survivor changes a response in the tomb. USSEP corrects the conditions for that response, and the Lux water patch supplies the cell's lighting and water settings. This AI-generated Synthesis patcher combines those decisions without replacing the Survivor dialogue.

## Requirements

Install the original mods and their required masters. These are the exact donor versions supported by this release. A new version needs a record review before its file hash can be accepted.

| Mod | Supported file |
| --- | --- |
| Hillgrund Survivor | ESPFE 1.2, file 834836. [Author download](https://www.nexusmods.com/skyrimspecialedition/mods/196285?tab=files&file_id=834836) |
| Unofficial Skyrim Special Edition Patch | 4.3.6c, file 661259. [USSEP files](https://www.nexusmods.com/skyrimspecialedition/mods/266?tab=files&file_id=661259) |
| Lux and its patch hub | [Lux 7.0](https://www.nexusmods.com/skyrimspecialedition/mods/43158?tab=files&file_id=649989) with the [main plugin update 7.1](https://www.nexusmods.com/skyrimspecialedition/mods/43158?tab=files&file_id=695761) and hub 7.1, file 695703. Choose `Lux - Water for ENB patch.esp`. [Lux](https://www.nexusmods.com/skyrimspecialedition/mods/43158) · [Patch hub](https://www.nexusmods.com/skyrimspecialedition/mods/113002?tab=files&file_id=695703) |
| Water for ENB | Use the version supported by your Lux water patch. The reference used version 2.16, file 679914. [Author download](https://www.nexusmods.com/skyrimspecialedition/mods/37061?tab=files&file_id=679914) |

## Use

1. Enable Skyrim, USSEP and Hillgrund Survivor in that relative order. Enable Lux, Water for ENB and the matching patch with all of their masters.
2. Add this repository as a Git patcher in a Skyrim SE Synthesis group. Choose `HillgrundAccord/HillgrundAccord.csproj`. A local checkout can be opened through `HillgrundAccord.sln`. An empty dedicated group works as a starting point. The group may also contain existing overrides.
3. Run the group on a staging profile. In xEdit inspect CELL `015261:Skyrim.esm`, DIAL `0A84FA:Skyrim.esm` and INFO `0A8500:Skyrim.esm`. Walk into Hillgrund's Tomb and check the scene and Agna's affected conversation in your game.

The target INFO keeps the Hillgrund Survivor response and receives the three USSEP conditions. The response's sibling `0A8501` stays inherited or retains its existing group override. The cell operation forwards lighting, lighting template, image space, sky and weather region, water height, water cubemap and the Show Sky flag. Existing children, other cell flags and unrelated fields are preserved. A fully corrected input needs no additional override.

The patcher stops if a fourth plugin edits the target dialogue, if a source hash changes, or if the winning cell combines lighting or water settings outside the supported sources. Inspect those conflicts in xEdit and decide which mod should win. No new form ID is allocated.

## Build and verification

Run `dotnet build HillgrundAccord.sln -c Release` with the .NET 9 SDK. Source dependencies are Synthesis 0.35.5 and Mutagen Skyrim 0.53.1. The Release build and help command passed. Isolated Synthesis states opened all three original donor plugins read-only. Starting from empty groups with two donor orders produced the expected response and tomb lighting, preserved inherited children and passed a second run. A fourth dialogue contributor correctly stopped the run. Gameplay and a full run against an arbitrary user's load order have not been tested. The dialogue, lighting and water data are read from your installed author plugins.

## Contributors

- [ShadowPandah](https://github.com/ShadowPandah) chose the compatibility goals and maintains this project.
- [OpenAI Codex](https://github.com/codex) contributed the AI-generated implementation, documentation and checks.

The linked mods and upstream tools belong to their respective authors.
