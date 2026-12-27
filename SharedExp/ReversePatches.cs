using System;
using StardewValley;

namespace SharedExp;

public static class ReversePatches
{
    public static void FarmerGainExperience(object instance, int which, int howMuch)
    {
        throw new NotImplementedException("Farmer.gainExperience was not reverse patched.");
    }

    public static void SpaceCoreGainEXP(Farmer farmer, string skillName, int amt)
    {
        throw new NotImplementedException("SpaceCore AddExperience was not reverse patched.");
    }
}
