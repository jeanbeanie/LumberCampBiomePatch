# Lumber Camp Biome Patch

A RimWorld mod that makes logging work sites on modded biomes use the biome's own wood.

![Preview](About/Preview.png)

[Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3584277707)

## The problem

In vanilla RimWorld, a logging work site always has vanilla wood: the walls of the camp are built from it and the stash is full of it. On a modded biome whose trees give a different wood (mushroom stalks, crystal wood, and so on), that looks wrong. The game also only spawns logging sites on biomes with a tree density at or above the tundra's, so biomes with real but unusual wood often never got a logging site at all.

## What the mod does

- Builds the camp walls of a logging site from the biome's custom wood.
- Fills the camp's loot with the biome's custom logs.
- Allows logging sites to spawn on custom biomes that have a real wood supply.

## How the wood is chosen

1. A small hard-coded list covers biomes where I know the answer:

   | Biome | Wood | Mod |
   |---|---|---|
   | Mycotic Jungle (`AB_MycoticJungle`) | mushroom stalks (`AB_MushroomWoodLog`) | Alpha Biomes |
   | Propane Lakes (`AB_PropaneLakes`) | crystalline wood (`AB_CrystalWood`) | Alpha Biomes |
   | Ocular Forest (`AB_OcularForest`) | red wood (`GU_RedWood`) | Alpha Biomes |
   | Rainbow Land (`TWRL_Biome_RainbowLand`) | fairy wood (`TWRL_Resource_FairyWood`) | Rainbow Forest |

2. Any other biome is detected automatically. The mod looks at the biome's wild plants and keeps the ones that drop a wood-category material other than plain `WoodLog`. If those plants make up at least 5% of the biome's plant weight, it picks the most common one. Otherwise the biome stays vanilla.

Because of step 2, most new biome mods work without any change to this mod. For example, Mashed's Ashlands is picked up automatically and gets Parasol wood.

## Requirements

- RimWorld 1.6 or 1.7 (verified on 1.7.5041)
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- Ideology (the logging work site is an Ideology feature)

## How it works

Three Harmony patches on game code:

| Patch | Target | Effect |
|---|---|---|
| prefix | `SymbolResolver_EdgeWalls.Resolve` | swaps the wall material on logging camps |
| postfix | `SitePartWorker_WorkSite.LootThings` | replaces the logging loot with the biome's log |
| prefix | `SitePartWorker_WorkSite_Logging.CanSpawnOn` | allows logging sites on qualifying custom biomes |

The code is in [`Source/LumberCampBiomePatch/LumberCampBiomePatch.cs`](Source/LumberCampBiomePatch/LumberCampBiomePatch.cs).

## Building

The project targets `net472` and references the game and Harmony through NuGet (`Krafs.Rimworld.Ref` and `Lib.Harmony`), so no game files are needed to compile. The build writes `LumberCampBiomePatch.dll` straight to `Assemblies/`.

```
cd Source/LumberCampBiomePatch
dotnet build -c Release
```

To use the mod, clone this repo into your RimWorld `Mods` folder.

## Issues

Please report problems with the log from `Player.log` and your mod list when you can.

## License

[MIT](LICENSE)
