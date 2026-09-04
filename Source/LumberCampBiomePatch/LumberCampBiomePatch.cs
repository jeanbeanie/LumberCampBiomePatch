using RimWorld;
using RimWorld.Planet;
using RimWorld.BaseGen;
using HarmonyLib;
using Verse;
using System.Collections.Generic;
using System.Linq;

namespace LumberCampBiomePatch
{

    public class LumberCampBiomePatchMod : Mod
    {
        public LumberCampBiomePatchMod(ModContentPack content) : base(content)
        {
            var harmony = new Harmony("jeanbeanie.LumberCampBiomePatch");
            harmony.PatchAll();
            Log.Message("[LumberCampBiomePatch] initialized.");
        }
    }

    public static class BiomeLogMappings
    {
        public static readonly Dictionary<string, string> BiomeLogMap = new Dictionary<string, string>()
        {
            // Alpha Biomes
            { "AB_MycoticJungle", "AB_MushroomWoodLog" },
            { "AB_PropaneLakes", "AB_CrystalWood" },
            { "AB_OcularForest", "GU_RedWood" },
            // Rainbow Forest
            { "TWRL_Biome_RainbowLand", "TWRL_Resource_FairyWood" },
        };

        // how much of the biome needs to be real wood plants before we care
        private const float MinWoodDensity = 0.05f;

        // remembers biomes we already looked at
        private static readonly Dictionary<string, ThingDef> resolvedCache =
            new Dictionary<string, ThingDef>();

        public static ThingDef ResolveLog(BiomeDef biome)
        {
            if (biome == null) return null;

            // already worked this one out before
            if (resolvedCache.TryGetValue(biome.defName, out ThingDef cached))
            {
                return cached;
            }

            ThingDef result;
            if (BiomeLogMap.TryGetValue(biome.defName, out string defName))
            {
                // check our list first
                result = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            }
            else
            {
                // not on our list, try to work it out
                result = FindDominantWood(biome);
            }

            resolvedCache[biome.defName] = result; // cache the null case too
            return result;
        }

        // true if chopping this plant gives you a real custom wood
        private static bool IsRealWood(ThingDef plant)
        {
            ThingDef harvested = plant.plant?.harvestedThingDef;
            if (harvested == null) return false;
            if (harvested == ThingDefOf.WoodLog) return false; // skip plain wood

            var categories = harvested.stuffProps?.categories;
            return categories != null
                && categories.Contains(StuffCategoryDefOf.Woody);
        }

        private static ThingDef FindDominantWood(BiomeDef biome)
        {
            List<ThingDef> plants = biome.AllWildPlants;

            // total weight of every wild plant in the biome
            float totalCommonality = plants
                .Sum(p => biome.CommonalityOfPlant(p));
            if (totalCommonality <= 0f) return null;

            // just the ones that give real wood
            List<ThingDef> woodPlants = plants
                .Where(IsRealWood)
                .ToList();

            // how much of the biome is wood plants
            float woodCommonality = woodPlants
                .Sum(p => biome.CommonalityOfPlant(p));
            if (woodCommonality / totalCommonality < MinWoodDensity)
            {
                return null; // not enough wood plants here
            }

            // pick whichever wood plant is most common
            return woodPlants
                .OrderByDescending(p => biome.CommonalityOfPlant(p))
                .Select(p => p.plant.harvestedThingDef)
                .FirstOrDefault();
        }
    }


    [HarmonyPatch(typeof(SymbolResolver_EdgeWalls), "Resolve")]
    public static class Patch_EdgeWallsWallStuff
    {
        // Change the wall material of logging worksites to match the biome
        public static void Prefix(SymbolResolver_EdgeWalls __instance, ref ResolveParams rp)
        {

            // Check if this worksite is a logging camp
            bool isLoggingCamp = false;
            var map = BaseGen.globalSettings?.map;

            if (map != null && map.Parent is RimWorld.Planet.Site site)
            {
                // Check if any site part has defName "WorkSite_Logging"
                if (site.parts != null && site.parts.Any(part => part.def.defName == "WorkSite_Logging"))
                {
                    isLoggingCamp = true;
                }
            }

            if (isLoggingCamp)
            {
                var biome = map.Biome;
                var customLogDef = BiomeLogMappings.ResolveLog(biome);
                if (customLogDef != null)
                {
                    rp.wallStuff = customLogDef;
                }
            }

        }


    }

    [HarmonyPatch(typeof(SitePartWorker_WorkSite), "LootThings")]
    public static class Patch_SitePartWorker_WorkSite_LootThings
    {
        // Change the loot of logging worksites to match the biome
        public static void Postfix(SitePartWorker_WorkSite __instance, PlanetTile tile, ref IEnumerable<SitePartWorker_WorkSite.CampLootThingStruct> __result)
        {
            if (__instance is SitePartWorker_WorkSite_Logging)
            {
                // Determine the biome for this tile
                var biome = Find.WorldGrid[tile.tileId].PrimaryBiome;
                var customLogDef = BiomeLogMappings.ResolveLog(biome);
                if (customLogDef != null)
                {
                    // Yield only your custom log, with a reasonable weight (copy from vanilla, or 1f as default)
                    var loot = new List<SitePartWorker_WorkSite.CampLootThingStruct>
                    {
                        new SitePartWorker_WorkSite.CampLootThingStruct
                        {
                            thing = customLogDef,
                            weight = 1f // Adjust this as needed
                        }
                    };
                    __result = loot;
                }
                // Else, let vanilla loot go through
            }
        }
    }

    [HarmonyPatch(typeof(SitePartWorker_WorkSite_Logging), "CanSpawnOn")]
    public static class Patch_SitePartWorker_WorkSite_Logging_CanSpawnOn
    {
        // Allow logging worksites on our custom biomes
        public static bool Prefix(PlanetTile tile, ref bool __result)
        {
            var biome = Find.WorldGrid[tile.tileId].PrimaryBiome;
            if (BiomeLogMappings.ResolveLog(biome) != null)
            {
                __result = true;
                return false; // Skip original method
            }
            return true; // Run original method for other biomes

        }
    }


}
