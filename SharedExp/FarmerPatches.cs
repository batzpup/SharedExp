using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace SharedExp
{
    public static class FarmerPatches
    {
        static IMonitor Monitor;

        public static void Initialize(IMonitor monitor)
        {
            Monitor = monitor;
        }

        //Happens when recieving XP mod message
        public static void GainExperience(Farmer farmer, int which, int howMuch)
        {
            //my own prefix
            if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
            {
                Monitor.Log($"Xp Gained {(SkillNames)which} : {howMuch} (Wrapper Reverse Method)", LogLevel.Debug);
            }
            int oldExp = farmer.experiencePoints[which];
            ReversePatches.FarmerGainExperience(farmer, which, howMuch);

            //postfix
            TryGainLuck(farmer, which, howMuch, oldExp);
        }

        static void TryGainLuck(Farmer farmer, int which, int howMuch, int oldExp)
        {
            if (which != (int)SkillNames.Luck || howMuch <= 0 || !ModEntry.UseLuck)
                return;
            if (farmer.experiencePoints[which] != oldExp)
                return;

            int newExp = oldExp + howMuch;
            farmer.experiencePoints[which] = newExp;

            int oldLevel = farmer.luckLevel.Value;
            int newLevel = Farmer.checkForLevelGain(oldExp, newExp);
            if (newLevel <= oldLevel)
                return;

            farmer.luckLevel.Value = newLevel;
            for (int i = oldLevel + 1; i <= newLevel; i++)
            {
                farmer.newLevels.Add(new Point(which, i));
                if (farmer.newLevels.Count == 1)
                {
                    Game1.showGlobalMessage(Game1.content.LoadString("Strings\\1_6_Strings:NewIdeas"));
                }
            }
        }

        public static void PreGainExperience(Farmer __instance, int which, ref int howMuch, out int __state)
        {
            __state = __instance.experiencePoints[which];
            if (!__instance.IsLocalPlayer) return;
            if (!ModEntry.SplitBetweenPlayers) return;
            if (howMuch <= 0)
                return;
            int numberOfPlayers = MultiplayerSync.GetSharingPlayerCount();
            howMuch /= numberOfPlayers;
            if (howMuch == 0)
                howMuch = 1;
            if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
            {
                Monitor.Log($"Xp split amongst {numberOfPlayers} players(XP PreGain)", LogLevel.Debug);
            }
        }

        public static void PostGainExperience(Farmer __instance, int which, int howMuch, int __state)
        {
            try
            {
                if (!__instance.IsLocalPlayer)
                {
                    return;
                }

                if (howMuch <= 0)
                {
                    return;
                }

                if (!ModEntry.UseLuck && which == (int)SkillNames.Luck)
                {
                    return;
                }

                TryGainLuck(__instance, which, howMuch, __state);

                if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
                {
                    Monitor.Log($"Farmer {Game1.player.Name} gained {howMuch.ToString()} {(SkillNames)which} (XP PostGain)",
                        LogLevel.Debug);
                    Monitor.Log(
                        $"Farmer {Game1.player.Name} {(SkillNames)which} now has {Game1.player.experiencePoints[which]} xp(XP PostGain)",
                        LogLevel.Debug);
                }

                MultiplayerSync.SendExp(which.ToString(), howMuch);
            }
            catch (Exception ex)
            {
                Monitor.Log($"Failed in {nameof(PostGainExperience)}:\n{ex}", LogLevel.Error);
            }
        }
    }

    public enum SkillNames
    {
        Farming = 0,
        Fishing = 1,
        Foraging = 2,
        Mining = 3,
        Combat = 4,
        Luck = 5
    }
}