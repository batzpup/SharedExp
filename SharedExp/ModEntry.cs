using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace SharedExp
{
    public class ModEntry : Mod
    {
        public static ModConfig Config;
        public static UpdateConfigMessage HostConfig;
        public static bool IsHVLoaded;
        public static bool spaceCoreLoaded;
        public static Harmony Harmony;


        public override void Entry(IModHelper helper)
        {
            Config = helper.ReadConfig<ModConfig>();
            FarmerPatches.Initialize(Monitor);
            ModPatches.Initialize(Monitor);
            MultiplayerSync.Initialize(Monitor, helper);
            ConfigMenu.Initialize(helper);
            Harmony = new Harmony(ModManifest.UniqueID);
            Harmony.PatchAll();
            Harmony.Patch(
                original: AccessTools.Method(typeof(Farmer), nameof(Farmer.gainExperience)),
                prefix: new HarmonyMethod(typeof(FarmerPatches), nameof(FarmerPatches.PreGainExperience)),
                postfix: new HarmonyMethod(typeof(FarmerPatches), nameof(FarmerPatches.PostGainExperience))
            );

            helper.Events.Multiplayer.ModMessageReceived += MultiplayerSync.OnModMessageReceived;
            helper.Events.Multiplayer.PeerConnected += MultiplayerSync.OnPeerConnected;
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
            helper.Events.GameLoop.DayEnding += OnDayEnding;
        }

        public static bool SplitBetweenPlayers
        {
            get
            {
                if (Context.IsMainPlayer || HostConfig == null)
                    return Config.SplitBetweenPlayers;
                return HostConfig.SplitExp;
            }
        }

        public static bool UseLuck
        {
            get
            {
                if (Context.IsMainPlayer || HostConfig == null)
                    return Config.UseLuck;
                return HostConfig.UseLuck;
            }
        }

        void OnDayEnding(object sender, DayEndingEventArgs e)
        {
            if (Config.ResetLuck)
            {
                Game1.player.experiencePoints[(int)SkillNames.Luck] = 0;
                Game1.player.luckLevel.Value = 0;
                Game1.player.newLevels.RemoveWhere(level => level.X == (int)SkillNames.Luck);
            }
        }

        void OnReturnedToTitle(object sender, ReturnedToTitleEventArgs e)
        {
            HostConfig = null;
        }

        void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            ApplyReversePatch(
                AccessTools.Method(typeof(Farmer), nameof(Farmer.gainExperience)),
                nameof(ReversePatches.FarmerGainExperience));

            IsHVLoaded = Helper.ModRegistry.IsLoaded("jahangmar.LevelingAdjustment");
            if (Helper.ModRegistry.IsLoaded("spacechase0.SpaceCore"))
            {
                Monitor.Log("SpaceCore Found", LogLevel.Info);
                spaceCoreLoaded = TryApplySpacecorePatches();
            }
            ConfigMenu.Register(ModManifest);
        }

        bool TryApplySpacecorePatches()
        {
            SpaceCoreHelper.Initialize(Monitor);
            if (SpaceCoreHelper.AddExperienceMethod == null)
                return false;

            Harmony.Patch(SpaceCoreHelper.AddExperienceMethod,
                prefix: new HarmonyMethod(typeof(ModPatches), nameof(ModPatches.PreSpaceCoreGainEXP)),
                postfix: new HarmonyMethod(typeof(ModPatches), nameof(ModPatches.PostSpaceCoreGainEXP)));
            ApplyReversePatch(SpaceCoreHelper.AddExperienceMethod, nameof(ReversePatches.SpaceCoreGainEXP));
            Monitor.Log("Successfully patched AddExperienceMethod method.", LogLevel.Info);
            return true;
        }

        static void ApplyReversePatch(MethodBase original, string stubName)
        {
            HarmonyMethod stub = new(typeof(ReversePatches), stubName) {
                reversePatchType = HarmonyReversePatchType.Snapshot
            };
            Harmony.ReversePatch(original, stub);
        }
    }
}