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
    static MethodInfo? _getExperienceForMethod;
    static MethodInfo? _addExperienceMethod;
    static MethodInfo? _getExperienceAndLevelsMethod;
    static IMonitor Monitor = null!;

    public static MethodInfo? AddExperienceMethod
    {
        get => _addExperienceMethod;
    }

    public static void Initialize(IMonitor monitor)
    {
        Monitor = monitor;
        Type? spaceCoreSkills = AccessTools.TypeByName("SpaceCore.Skills");
        if (spaceCoreSkills == null)
        {
            Monitor.Log("SpaceCore Skills class not found.", LogLevel.Warn);
            return;
        }

        _getExperienceForMethod = AccessTools.Method(spaceCoreSkills, "GetExperienceFor", new[] { typeof(Farmer), typeof(string) });
        _getExperienceAndLevelsMethod = AccessTools.Method(spaceCoreSkills, "GetExperienceAndLevels", new[] { typeof(Farmer) });
        _addExperienceMethod = AccessTools.Method(spaceCoreSkills, "AddExperience");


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


    public static bool TryGetExperienceFor(Farmer farmer, string skillName, out int exp)
    {
        exp = 0;
        if (_getExperienceForMethod == null)
        {
            if (ModEntry.Config.ShouldLog(ConfigLogLevel.Warn))
            {
                Monitor.Log("GetExperienceFor method is not available.", LogLevel.Warn);
            }
            return false;
        }
        object? result = _getExperienceForMethod.Invoke(null, new object[] { farmer, skillName });
        if (result is not int value)
            return false;

        exp = value;
        return true;
    }

    public static List<Tuple<string, int, int>> GetExperienceAndLevels(Farmer farmer)
    {
        if (_getExperienceAndLevelsMethod == null)
        {
            if (ModEntry.Config.ShouldLog(ConfigLogLevel.Warn))
            {
                Monitor.Log("GetExperienceAndLevels method is not available.", LogLevel.Warn);
            }
            return new List<Tuple<string, int, int>>();
        }
        object? result = _getExperienceAndLevelsMethod.Invoke(null, new object[] { farmer });
        return result as List<Tuple<string, int, int>> ?? new List<Tuple<string, int, int>>();
    }
}