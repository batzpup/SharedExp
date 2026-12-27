using System;
using StardewModdingAPI;
using StardewValley;

namespace SharedExp;

public static class ModPatches
{
    static IMonitor Monitor;

    public static void Initialize(IMonitor monitor)
    {
        Monitor = monitor;
    }


    public static void SpaceCoreGainEXP(Farmer farmer, string skillName, int howMuch)
    {
        if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
        {
            Monitor.Log($"Xp Gained {skillName} : {howMuch} (Wrapper Reverse Method)", LogLevel.Debug);
        }
        ReversePatches.SpaceCoreGainEXP(farmer, skillName, howMuch);
    }

    public static void PreSpaceCoreGainEXP(Farmer farmer, string skillName, ref int amt)
    {
        if (!ModEntry.SplitBetweenPlayers) return;
        if (amt <= 0)
            return;
        int numberOfPlayers = MultiplayerSync.GetSharingPlayerCount();
        amt /= numberOfPlayers;
        if (amt == 0)
            amt = 1;
        if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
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
            if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
            {
                Monitor.Log($"Farmer {farmer.Name} gained {amt.ToString()} {skillName} (SpaceCore XP PostGain)",
                LogLevel.Debug);
                if (SpaceCoreHelper.TryGetExperienceFor(farmer, skillName, out int exp))
                {
                    Monitor.Log($"Farmer {farmer.Name} {skillName} now has {exp} xp (SpaceCore XP PostGain)", LogLevel.Debug);
                }
            }

            MultiplayerSync.SendExp(skillName, amt);
            if (!farmer.IsLocalPlayer)
            {
                SpaceCoreGainEXP(Game1.player, skillName, amt);
            }
        }
        catch (Exception ex)
        {
            Monitor.Log($"Failed in {nameof(PostSpaceCoreGainEXP)}:\n{ex}", LogLevel.Error);
        }
    }

}