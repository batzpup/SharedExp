using System;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using Object = System.Object;
namespace SharedExp;

public class ModPatches
{
    static IMonitor Monitor;
    static IModHelper Helper;



    public static void Initialize(IMonitor monitor, IModHelper helper)
    {
        Monitor = monitor;
        Helper = helper;
    }


    public static void SpaceCoreGainEXP(Farmer farmer, string skillName, int howMuch)
    {
        if (Helper.ReadConfig<ModConfig>().LogLevel >= ConfigLogLevel.Debug)
        {
            Monitor.Log($"Xp Gained {skillName} : {howMuch} (Wrapper Reverse Method)", LogLevel.Debug);
        }
        ReversePatches.SpaceCoreGainEXP(farmer, skillName, howMuch);
    }

    public static void PreSpaceCoreGainEXP(Farmer farmer, string skillName, int amt)
    {
        if (!Helper.ReadConfig<ModConfig>().SplitBetweenPlayers) return;
        if (amt == 0)
            return;
        int numberOfPlayers = Game1.getOnlineFarmers().Count;
        amt /= numberOfPlayers;
        if (amt == 0)
            amt = 1;
        if (Helper.ReadConfig<ModConfig>().LogLevel >= ConfigLogLevel.Debug)
        {
            Monitor.Log($"Xp split amongst {numberOfPlayers} players (SpaceCore Skills EXP PreGain)", LogLevel.Debug);
        }
    }

    public static void PostSpaceCoreGainEXP(Farmer farmer, string skillName, int amt)
    {
        try
        {
            if (amt <= 0)
            {
                return;
            }
            if (Helper.ReadConfig<ModConfig>().LogLevel >= ConfigLogLevel.Debug)
            {
                Monitor.Log($"Farmer {Game1.player.Name} gained {amt.ToString()} {skillName} (SpaceCore XP PostGain)",
                LogLevel.Debug);
                Monitor.Log($"Farmer {Game1.player.Name} {skillName} now has {SpaceCoreHelper.GetExperienceFor(farmer,skillName)} xp (SpaceCore XP PostGain)",
                LogLevel.Debug);
            }
            
            XpGainMessage message = new(skillName, amt);
            Helper.Multiplayer.SendMessage(message, "SharedExp.Batzpup.XPGainMessage",
                modIDs: new[] { "SharedExp.Batzpup" });
        }
        catch (Exception ex)
        {
            Monitor.Log($"Failed in {nameof(PostSpaceCoreGainEXP)}:\n{ex}", LogLevel.Error);
        }
    }

}