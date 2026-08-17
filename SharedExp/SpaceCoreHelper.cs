#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
namespace SharedExp;

public static class SpaceCoreHelper
{
    public static Type? SpaceCoreSkills;
    static MethodInfo? _getExperienceForMethod;
    static MethodInfo? _addExperienceMethod;
    static MethodInfo? _getExperienceAndLevelsMethod;
    static IMonitor Monitor;
    static IModHelper Helper;

    public static MethodInfo GetExperienceForMethod
    {
        get => _getExperienceForMethod;
    }

    public static MethodInfo AddExperienceMethod
    {
        get => _addExperienceMethod;
    }

    public static MethodInfo GetExperienceAndLevelsMethod
    {
        get => _getExperienceAndLevelsMethod;
    }

    public static void Initialize()
    {
        SpaceCoreSkills = AccessTools.TypeByName("SpaceCore.Skills");
        if (SpaceCoreSkills == null)
        {
            Monitor.Log("SpaceCore Skills class not found.", LogLevel.Warn);
            return;
        }

        _getExperienceForMethod = AccessTools.Method(SpaceCoreSkills, "GetExperienceFor", new[] { typeof(Farmer), typeof(string) });
        _getExperienceAndLevelsMethod = AccessTools.Method(SpaceCoreSkills, "GetExperienceAndLevels", new[] { typeof(Farmer) });
        _addExperienceMethod = AccessTools.Method(SpaceCoreSkills, "AddExperience");


        if (_addExperienceMethod == null)
        {

            Monitor.Log("AddExperience not found, skipping patch.", LogLevel.Warn);

            return;
        }

        if (_getExperienceForMethod == null)
        {
            Monitor.Log("GetExperienceFor method not found in SpaceCore!", LogLevel.Warn);
        }
        if (_getExperienceAndLevelsMethod == null)
        {

            Monitor.Log("GetExperienceAndLevels method not found in SpaceCore!", LogLevel.Warn);

        }
    }


    public static int GetExperienceFor(Farmer farmer, string skillName)
    {
        if (_getExperienceForMethod == null)
        {
            if (Helper.ReadConfig<ModConfig>().LogLevel >= ConfigLogLevel.Warn)
            {
                Monitor.Log("GetExperienceFor method is not available.", LogLevel.Warn);
            }
            return -1;
        }
        object? result = _getExperienceForMethod.Invoke(null, new object[] { farmer, skillName });
        return result is int xp ? xp : -1;
    }

    public static List<Tuple<string, int, int>> GetExperienceAndLevels(Farmer farmer)
    {
        if (_getExperienceAndLevelsMethod == null)
        {
            if (Helper.ReadConfig<ModConfig>().LogLevel >= ConfigLogLevel.Warn)
            {
                Monitor.Log("GetExperienceAndLevels method is not available.", LogLevel.Warn);
            }
            return new List<Tuple<string, int, int>>();
        }
        object? result = _getExperienceAndLevelsMethod.Invoke(null, new object[] { farmer });
        return result as List<Tuple<string, int, int>> ?? new List<Tuple<string, int, int>>();
    }
}