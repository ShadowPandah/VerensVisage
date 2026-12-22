# Veren’s Visage

**Keep the corrected face on Veren and the gear from Immersive Weapons.**

AI-generated source and documentation for Skyrim Special Edition.

This patcher handles one NPC, Veren Duleri (`0341FE:Skyrim.esm`). When Immersive Weapons supplies his final record, it can bring the old head definition back while USSEP provides his FaceGen. The patcher restores USSEP head parts, hair color, head texture, face morph, face parts, texture lighting and tint layers. It preserves the winner’s equipment, race and weight of 30.

Immersive Weapons 2 supplies its own five-item head-part list. Its ordered IDs are recognized explicitly; a different replacement is skipped. The patcher checks the selected head-part records, the winning race’s head data, USSEP’s plugin fingerprint and both original FaceGen entries. A conflicting loose mesh or tint, or a differing copy in another non-vanilla BSA in Data, prevents the edit. An unused BSA left in Data can therefore trigger a conservative skip. It accepts the reviewed 4.3.6c plugin bytes. A future USSEP release needs its Veren record and FaceGen rechecked before extending support. There is no dependency on a skeleton replacer or a separate race override.

It assumes the normal vanilla archive order, a visible Data directory and an unmodified game installation. Private virtual files or a custom archive loader can change what the game sees. In xEdit verify that his appearance matches USSEP, his equipment matches Immersive Weapons and any later custom actor override is intentional. Inspect his face, hairline and neck in game.

## Supported mods

| Mod and author file | Reference version | Role | Plugin or assets |
|---|---|---|---|
| [Unofficial Skyrim Special Edition Patch](https://www.nexusmods.com/skyrimspecialedition/mods/266?tab=files&file_id=661259) | 4.3.6c | Required face and archive source | `Unofficial Skyrim Special Edition Patch.esp` |
| [Immersive Weapons](https://www.nexusmods.com/skyrimspecialedition/mods/16788?tab=files&file_id=52498) | 2 | Required gameplay winner | `Immersive Weapons.esp` |

Reference versions identify the linked author files. USSEP’s exact version is enforced for this particular face.

## Install and check

1. Install the source mods with their author-listed dependencies and follow their asset and plugin ordering instructions. Install the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and [Synthesis](https://github.com/Mutagen-Modding/Synthesis/releases).
2. In Synthesis select Skyrim Special Edition and add this repository as a Git patcher, or open its local solution. Select `VerensVisage/VerensVisage.csproj`. Use the pinned project dependencies (Mutagen Skyrim 0.53.1 and Synthesis 0.35.5). Run once after your source plugins so their overrides are visible. Keep any existing author compatibility patches in place.
3. Generate into a separate output. The standalone plugin is ESL-flagged and adds no new FormIDs. Shared output groups retain their own format. Check the patch log and compare Veren’s record and FaceGen winners as described above. A zero-change run is a valid result.

To build the source separately run `dotnet build VerensVisage.sln -c Release`. The code targets the Skyrim Special Edition record format. Compilation and record comparisons cannot establish appearance, quest or AI behavior in game. Keep a backup of your last generated output before replacing it.

## Verification

Offline Release compilation and a read-only check using Veren from USSEP and Immersive Weapons, including the original mesh and tint produced one in-memory override in the selected source pair. Empty inputs, a changed winner and an unknown intervening NPC editor were also checked. The comparison used a reduced plugin order and wrote no game files. Behavior in a full load order and in-game appearance remain to be tested.

## Contributors

- [ShadowPandah](https://github.com/ShadowPandah) chose the compatibility goals and maintains this project.
- [OpenAI Codex](https://github.com/codex) contributed the AI-generated implementation, documentation and checks.

The linked mods and upstream tools belong to their respective authors.

## If the patcher browser has no match

1. In Synthesis, choose Skyrim Special Edition and add a Git patcher.
2. Paste `https://github.com/ShadowPandah/VerensVisage` and choose `VerensVisage/VerensVisage.csproj`.
3. Check the USSEP version and FaceGen files listed above before running the patcher.

[Browse the other Skyrim Synthesis projects](https://github.com/stars/ShadowPandah/lists/skyrim-synthesis-patchers)
