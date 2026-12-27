using System;
using GenericModConfigMenu;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace SharedExp
{
    public static class ConfigMenu
    {
        static IModHelper Helper;
#if DEBUG
        static bool alreadyClicked = false;
#endif

        public static void Initialize(IModHelper helper)
        {
            Helper = helper;
        }

        public static void Register(IManifest modManifest)
        {
            var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;

            configMenu.Register(
                mod: modManifest,
                reset: () => ModEntry.Config = new ModConfig(),
                save: SaveConfig
            );
            configMenu.AddBoolOption(
                mod: modManifest,
                name: () => "Split Exp between players",
                tooltip: () =>
                    "Divides xp gains by the number of players  (If one person is online, xp is normal, halved if 2 etc..)(Host Only)",
                getValue: () => ModEntry.Config.SplitBetweenPlayers,
                setValue: value => ModEntry.Config.SplitBetweenPlayers = value
            );
            configMenu.AddBoolOption(
                mod: modManifest,
                name: () => "Catchup Exp",
                tooltip: () => "Allows players who join later to instantly get the same xp as the host, (Host Only)",
                getValue: () => ModEntry.Config.EnableCatchupExp,
                setValue: value => ModEntry.Config.EnableCatchupExp = value
            );
            configMenu.AddBoolOption(
                mod: modManifest,
                name: () => "Use Luck",
                tooltip: () => "Enables gaining luck exp as a skill (Host Only)",
                getValue: () => ModEntry.Config.UseLuck,
                setValue: value => ModEntry.Config.UseLuck = value
            );

            configMenu.AddBoolOption(
                    mod: modManifest,
                    name: () => "Reset Luck",
                    tooltip: () => "When each day ends resets luck back to 0 ",
                    getValue: () => ModEntry.Config.ResetLuck,
                    setValue: value => ModEntry.Config.ResetLuck = value
                
                );
#if DEBUG
            configMenu.AddComplexOption(
                mod: modManifest,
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
                        alreadyClicked = true;
                    }
                    if (Helper.Input.GetState(SButton.MouseLeft) == SButtonState.Released)
                    {
                        alreadyClicked = false;
                    }
                },
                height: () => 50
            );
            configMenu.AddComplexOption(
                mod: modManifest,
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
                mod: modManifest,
                name: () => "Logging level",
                tooltip: () => "Decide what gets printed the logs into SMAPI",
                getValue: () => ModEntry.Config.LogLevel.ToString(),
                setValue: value => ModEntry.Config.LogLevel = Enum.Parse<ConfigLogLevel>(value),
                allowedValues: Enum.GetNames(typeof(ConfigLogLevel))
                );
        }

        static void SaveConfig()
        {
            Helper.WriteConfig(ModEntry.Config);
            if (Context.IsWorldReady && Context.IsMainPlayer)
            {
                MultiplayerSync.SendConfig();
            }
        }

#if DEBUG
        static void SetExperience(int level)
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

        static void ResetExperience()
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
#endif
    }
}
