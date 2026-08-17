using System;
using System.Collections.Generic;
using System.Reflection;
using GenericModConfigMenu;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace SharedExp
{ 
    public class ModEntry : Mod
    {
        public static ModConfig Config;
        public static bool IsHVLoaded;
        public static bool spaceCoreLoaded;
        public static Harmony Harmony;
        bool alreadyClicked = false;

        public override void Entry(IModHelper helper)
        {
            Config = helper.ReadConfig<ModConfig>();
            FarmerPatches.Initialize(Monitor, helper);
            ReversePatches.Initialize(Monitor, helper);
            ModPatches.Initialize(Monitor, helper);
            Harmony = new Harmony(ModManifest.UniqueID);


            Harmony.PatchAll();

            Harmony.Patch(
                original: AccessTools.Method(typeof(Farmer), nameof(Farmer.gainExperience)),
                prefix: new HarmonyMethod(typeof(FarmerPatches), nameof(FarmerPatches.PreGainExperience)),
                postfix: new HarmonyMethod(typeof(FarmerPatches), nameof(FarmerPatches.PostGainExperience))
            );


            helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;
            helper.Events.Multiplayer.PeerConnected += OnPeerConnected;
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.GameLoop.UpdateTicked += OnGameTicked;
            helper.Events.GameLoop.DayEnding += OnDayEnding;
        }

        void OnDayEnding(object sender, DayEndingEventArgs e)
        {
            if (Helper.ReadConfig<ModConfig>().ResetLuck)
            {
                Game1.player.experiencePoints[5] = 0;
                Game1.player.luckLevel.Value = 0;
            }
        }

        void OnGameTicked(object sender, UpdateTickedEventArgs updateTickedEventArgs)
        {
            if (Game1.player == Game1.MasterPlayer)
            {
                UpdateConfigMessage message = new(Config.SplitBetweenPlayers, Config.EnableCatchupExp, Config.UseLuck);
                Helper.Multiplayer.SendMessage(message, "SharedExp.Batzpup.UpdateConfigMessage",
                    modIDs: new[] { "SharedExp.Batzpup" });
            }
        }

        void OnPeerConnected(object sender, PeerConnectedEventArgs e)
        {
            if (!Config.EnableCatchupExp)
                return;
            if (Game1.player != Game1.MasterPlayer)
                return;

            Farmer playerConnected = Helper.Multiplayer.GetFarmerFromPeer(e.Peer);
            if (Helper.ReadConfig<ModConfig>().ResetLuck)
            {
                playerConnected.experiencePoints[5] = 0;
                playerConnected.luckLevel.Value = 0;
            }

            for (int i = 0; i < Game1.MasterPlayer.experiencePoints.Count; i++)
            {
                int difference = playerConnected.experiencePoints[i] - Game1.MasterPlayer.experiencePoints[i];
                if (difference > 0)
                {
                    //Update Host
                    FarmerPatches.GainExperience(Game1.player, i, difference);
                }
                else
                {
                    //update client
                    XpGainMessage message = new(i.ToString(), -difference);
                    Helper.Multiplayer.SendMessage(message, "SharedExp.Batzpup.XPGainMessage",
                        modIDs: new[] { "SharedExp.Batzpup" }, new[] { playerConnected.UniqueMultiplayerID });
                }


            }
            if (IsHVLoaded)
            {
                IMod modEntryFor = Helper.GetModEntryFor("jahangmar.LevelingAdjustment");
                Helper.Reflection.GetMethod(modEntryFor, "SetOldExpArray", true).Invoke(Array.Empty<object>());
            }
            if (spaceCoreLoaded)
            {
                List<Tuple<string, int, int>> spaceCoreSkills = SpaceCoreHelper.GetExperienceAndLevels(playerConnected);

                foreach (var skillTuple in spaceCoreSkills)
                {
                    string skillName = skillTuple.Item1;
                    int clientXP = skillTuple.Item2;
                    int hostXP = SpaceCoreHelper.GetExperienceFor(Game1.MasterPlayer, skillName);

                    int difference = clientXP - hostXP;
                    if (difference > 0)
                    {
                        // Update Host
                        ReversePatches.SpaceCoreGainEXP(Game1.player, skillName, difference);
                    }
                    else
                    {
                        // Update Client
                        XpGainMessage message = new(skillName, -difference);
                        Helper.Multiplayer.SendMessage(message, "SharedExp.Batzpup.XPGainMessage",
                            modIDs: new[] { "SharedExp.Batzpup" }, new[] { playerConnected.UniqueMultiplayerID });
                    }
                }
            }
            int masteryDifference = (int)(playerConnected.stats.Get("MasteryExp") - Game1.MasterPlayer.stats.Get("MasteryExp"));

            if (Config.LogLevel >= ConfigLogLevel.Debug)
            {
                Monitor.Log($"Host player Mastery: {Game1.player.stats.Get("MasteryExp")} {Game1.player.Name} ", LogLevel.Debug);
                Monitor.Log($"Connected player Mastery:  to {playerConnected.stats.Get("MasteryExp")} {Game1.player.Name} ", LogLevel.Debug);
                Monitor.Log($"Mastery Difference = {masteryDifference}", LogLevel.Debug);
            }

            bool hasMastery = playerConnected.Level >= 25 || Game1.MasterPlayer.Level >= 25;
            if (hasMastery)
            {
                if (masteryDifference > 0)
                {
                    //Update Host
                    Game1.player.stats.Set("MasteryExp", playerConnected.stats.Get("MasteryExp"));
                    int old = MasteryTrackerMenu.getCurrentMasteryLevel();
                    if (MasteryTrackerMenu.getCurrentMasteryLevel() > old)
                    {
                        Game1.showGlobalMessage(Game1.content.LoadString("Strings\\1_6_Strings:Mastery_newlevel"));
                        Game1.playSound("newArtifact", null);
                        if (Config.LogLevel >= ConfigLogLevel.Debug)
                        {
                            Monitor.Log($"Mastery level  Gained {playerConnected.stats.Get("MasteryExp")} {Game1.player.Name} ", LogLevel.Debug);
                        }
                    }
                }
                else
                {
                    //update client
                    MasteryLevelMessage masteryMessage = new MasteryLevelMessage(Game1.MasterPlayer.stats.Get("MasteryExp"));
                    Helper.Multiplayer.SendMessage(masteryMessage, "SharedExp.Batzpup.MasteryLevelMessage",
                        modIDs: new[] { "SharedExp.Batzpup" }, new[] { playerConnected.UniqueMultiplayerID });
                }
            }

        }

        public void OnModMessageReceived(object sender, ModMessageReceivedEventArgs e)
        {
            if (e.FromModID == ModManifest.UniqueID)
            {
                switch (e.Type)
                {
                    case "SharedExp.Batzpup.XPGainMessage":
                        XpGainMessage xpGainMessage = e.ReadAs<XpGainMessage>();
                        if (spaceCoreLoaded)
                        {
                            bool isVanillaSkill = int.TryParse(xpGainMessage.Which, out int skillId) && skillId >= 0 && skillId <= 5;
                            if (isVanillaSkill)
                            {
                                FarmerPatches.GainExperience(Game1.player, int.Parse(xpGainMessage.Which), xpGainMessage.HowMuch);

                            }
                            else
                            {
                                ModPatches.SpaceCoreGainEXP(Game1.player, xpGainMessage.Which, xpGainMessage.HowMuch);
                            }

                        }
                        else
                        {
                            FarmerPatches.GainExperience(Game1.player, int.Parse(xpGainMessage.Which), xpGainMessage.HowMuch);
                        }

                        if (IsHVLoaded)
                        {
                            IMod modEntry = Helper.GetModEntryFor("jahangmar.LevelingAdjustment");
                            Helper.Reflection.GetMethod(modEntry, "SetOldExpArray").Invoke();
                        }

                        break;
                    case "SharedExp.Batzpup.MasteryLevelMessage":
                        MasteryLevelMessage masteryLevelMessage = e.ReadAs<MasteryLevelMessage>();
                        Game1.player.stats.Set("MasteryExp", masteryLevelMessage.HowMuch);
                        if (Config.LogLevel >= ConfigLogLevel.Debug)
                        {
                            Monitor.Log($"Mastery Exp set to  to {Game1.player.stats.Get("MasteryExp")} {Game1.player.Name} ", LogLevel.Debug);
                        }
                        int old = MasteryTrackerMenu.getCurrentMasteryLevel();
                        if (MasteryTrackerMenu.getCurrentMasteryLevel() > old)
                        {
                            Game1.showGlobalMessage(Game1.content.LoadString("Strings\\1_6_Strings:Mastery_newlevel"));
                            Game1.playSound("newArtifact", null);
                            if (Config.LogLevel >= ConfigLogLevel.Debug)
                            {
                                Monitor.Log($"Mastery level  Gained {Game1.player.stats.Get("MasteryExp")} {Game1.player.Name} ", LogLevel.Debug);
                            }
                        }
                        break;
                    case "SharedExp.Batzpup.UpdateConfigMessage":
                        // long playerId = e.FromPlayerID;
                        // Farmer farmer = Game1.GetPlayer(playerId);
                        // if (farmer!.IsMainPlayer)
                        // {}
                        UpdateConfigMessage configMessage = e.ReadAs<UpdateConfigMessage>();
                        Config.SplitBetweenPlayers = configMessage.SplitExp;
                        Config.EnableCatchupExp = configMessage.CatchUpExp;
                        Config.UseLuck = configMessage.UseLuck;
                        break;
                }
            }
        }

        void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            // get Generic Mod Config Menu's API (if it's installed)
            var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;
            // register mod
            configMenu.Register(
                mod: ModManifest,
                reset: () => Config = new ModConfig(),
                save: () => Helper.WriteConfig(Config)
            );
            // add some config options
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Split Exp between players",
                tooltip: () =>
                    "Divides xp gains by the number of players  (If one person is online, xp is normal, halved if 2 etc..)(Host Only)",
                getValue: () => Config.SplitBetweenPlayers,
                setValue: value => Config.SplitBetweenPlayers = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Catchup Exp",
                tooltip: () => "Allows players who join later to instantly get the same xp as the host, (Host Only)",
                getValue: () => Config.EnableCatchupExp,
                setValue: value => Config.EnableCatchupExp = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Use Luck",
                tooltip: () => "Enables gaining luck exp as a skill ",
                getValue: () => Config.UseLuck,
                setValue: value => Config.UseLuck = value
            );

            configMenu.AddBoolOption(
                    mod: ModManifest,
                    name: () => "Reset Luck",
                    tooltip: () => "When each day ends resets luck back to 0 ",
                    getValue: () => Config.ResetLuck,
                    setValue: value => Config.ResetLuck = value
                
                );
#if DEBUG
            configMenu.AddComplexOption(
                mod: ModManifest,
                name: () => "Reset Experience to 0",
                draw: (spriteBatch, position) =>
                {
                    Vector2 textSize = Game1.dialogueFont.MeasureString("Reset");
                    Rectangle buttonBounds = new((int)position.X, (int)position.Y, (int)textSize.X + 40, (int)textSize.Y + 10);
                    IClickableMenu.drawTextureBox(
                        spriteBatch, Game1.mouseCursors, new Rectangle(403, 373, 10, 10),
                        buttonBounds.X, buttonBounds.Y, buttonBounds.Width, buttonBounds.Height,
                        Color.White, 4f, false);

                    Utility.drawTextWithShadow(
                        spriteBatch, "Reset", Game1.dialogueFont,
                        new Vector2(buttonBounds.X + 20, buttonBounds.Y + 5), Game1.textColor);

                    if (buttonBounds.Contains(Game1.getMouseX(), Game1.getMouseY()) &&
                        Helper.Input.GetState(SButton.MouseLeft) == SButtonState.Pressed &&
                        !alreadyClicked)
                    {
                        ResetExperience();
                        Game1.playSound("bigDeSelect");
                        Game1.addHUDMessage(new HUDMessage("Reset all experience to 0", HUDMessage.error_type));
                        alreadyClicked = true; // debounce
                    }
                    if (Helper.Input.GetState(SButton.MouseLeft) == SButtonState.Released)
                    {
                        alreadyClicked = false;
                    }
                },
                height: () => 50
            );
            configMenu.AddComplexOption(
                mod: ModManifest,
                name: () => "Set level to 10",
                draw: (spriteBatch, position) =>
                {
                    Vector2 textSize = Game1.dialogueFont.MeasureString("Reset");
                    Rectangle buttonBounds = new((int)position.X, (int)position.Y, (int)textSize.X + 40, (int)textSize.Y + 10);
                    IClickableMenu.drawTextureBox(
                        spriteBatch, Game1.mouseCursors, new Rectangle(403, 373, 10, 10),
                        buttonBounds.X, buttonBounds.Y, buttonBounds.Width, buttonBounds.Height,
                        Color.White, 4f, false);

                    Utility.drawTextWithShadow(
                        spriteBatch, "Set", Game1.dialogueFont,
                        new Vector2(buttonBounds.X + 40, buttonBounds.Y + 5), Game1.textColor);

                    if (buttonBounds.Contains(Game1.getMouseX(), Game1.getMouseY()) &&
                        Helper.Input.GetState(SButton.MouseLeft) == SButtonState.Pressed &&
                        !alreadyClicked)
                    {
                        SetExperience(10);
                        Game1.playSound("bigDeSelect");
                        Game1.addHUDMessage(new HUDMessage("Set levels to 10", HUDMessage.error_type));
                        alreadyClicked = true;
                    }
                    if (Helper.Input.GetState(SButton.MouseLeft) == SButtonState.Released)
                    {
                        alreadyClicked = false;
                    }
                },
                height: () => 50
            );
#endif
            configMenu.AddTextOption(
                mod: ModManifest,
                name: () => "Logging level",
                tooltip: () => "Decide what gets printed the logs into SMAPI",
                getValue: () => Config.LogLevel.ToString(),
                setValue: value => Config.LogLevel = Enum.Parse<ConfigLogLevel>(value),
                allowedValues: Enum.GetNames(typeof(ConfigLogLevel))
                );
            
            if (Helper.ModRegistry.IsLoaded("jahangmar.LevelingAdjustment"))
            {
                IsHVLoaded = true;
            }
            if (Helper.ModRegistry.IsLoaded("spacechase0.SpaceCore"))
            {
                Monitor.Log("SpaceCore Found", LogLevel.Info);
                spaceCoreLoaded = true;
                TryApplySpacecorePatches();
            }
            var original = AccessTools.Method(typeof(Farmer), "gainExperience");
            var stub = AccessTools.Method(typeof(ReversePatches), nameof(ReversePatches.FarmerGainExperience));
            var method = new HarmonyMethod(stub) {
                reversePatchType = HarmonyReversePatchType.Snapshot
            };
            Harmony.ReversePatch(original, method);

        }

        void SetExperience(int level)
        {
            string[] skillNames = new[] {
                "Farming",
                "Fishing",
                "Foraging",
                "Mining",
                "Combat",
                "Luck"
            };

            foreach (string skill in skillNames)
            {
                Game1.player.setSkillLevel(skill, level);
            }
            Game1.addHUDMessage(new HUDMessage($"All base skills set to level {level}", HUDMessage.newQuest_type));
        }

        void ResetExperience()
        {
            Game1.player.farmingLevel.Value = 0;
            Game1.player.fishingLevel.Value = 0;
            Game1.player.foragingLevel.Value = 0;
            Game1.player.combatLevel.Value = 0;
            Game1.player.miningLevel.Value = 0;
            Game1.player.luckLevel.Value = 0;
            for (int i = 0; i <= 5; i++)
            {
                Game1.player.experiencePoints[i] = 0;
            }
        }


        public void TryApplySpacecorePatches()
        {
            Type spaceCoreSkills = AccessTools.TypeByName("SpaceCore.Skills");
            if (spaceCoreSkills == null)
            {
                Monitor.Log("SpaceCore Skills not found, skipping patch.", LogLevel.Warn);
                return;
            }
            SpaceCoreHelper.Initialize();


            Harmony.Patch(SpaceCoreHelper.AddExperienceMethod,
                prefix: new HarmonyMethod(typeof(ModPatches), nameof(ModPatches.PreSpaceCoreGainEXP)),
                postfix: new HarmonyMethod(typeof(ModPatches), nameof(ModPatches.PostSpaceCoreGainEXP)));


            MethodInfo reverseMethod = AccessTools.Method(typeof(ReversePatches), nameof(ReversePatches.SpaceCoreGainEXP));
            if (reverseMethod == null)
            {
                Monitor.Log("Reverse patch method not found.", LogLevel.Warn);
                return;
            }
            Harmony.ReversePatch(SpaceCoreHelper.AddExperienceMethod, new HarmonyMethod(reverseMethod));
            Monitor.Log("Successfully patched AddExperienceMethod method.", LogLevel.Info);
        }
    }
}