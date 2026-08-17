using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

namespace SharedExp;

[HarmonyPatch]
public static class ReversePatches
{
    static IMonitor Monitor;
    static IModHelper Helper;
    // call this method from your Entry class


    public static void Initialize(IMonitor monitor, IModHelper helper)
    {
        Monitor = monitor;
        Helper = helper;
    }
    
    public static void FarmerGainExperience(object instance, int which, int howMuch)
    {}

    //REVERSE PATCH
    public static void SpaceCoreGainEXP(Farmer farmer, string skillName, int amt)
    {
        
    }
}