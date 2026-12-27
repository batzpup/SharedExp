using System;
using System.Collections.Generic;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace SharedExp
{
    public static class MultiplayerSync
    {
        static IMonitor Monitor;
        static IModHelper Helper;

        public static void Initialize(IMonitor monitor, IModHelper helper)
        {
            Monitor = monitor;
            Helper = helper;
        }

        public static void SendConfig(long[] playerIDs = null)
        {
            UpdateConfigMessage message = new(ModEntry.Config.SplitBetweenPlayers, ModEntry.Config.UseLuck);
            Send(message, ModMessages.UpdateConfig, playerIDs);
        }

        public static void SendExp(string which, int howMuch, long[] playerIDs = null)
        {
            XpGainMessage message = new(which, howMuch);
            Send(message, ModMessages.XpGain, playerIDs);
        }

        static void SendMastery(uint masteryExp, long[] playerIDs)
        {
            MasteryLevelMessage message = new(masteryExp);
            Send(message, ModMessages.MasteryLevel, playerIDs);
        }

        static void Send<TMessage>(TMessage message, string messageType, long[] playerIDs)
        {
            Helper.Multiplayer.SendMessage(message, messageType, modIDs: new[] { ModMessages.ModID }, playerIDs);
        }

        public static int GetSharingPlayerCount()
        {
            int count = 0;
            foreach (Farmer farmer in Game1.getOnlineFarmers())
            {
                if (farmer.UniqueMultiplayerID == Game1.player.UniqueMultiplayerID)
                {
                    count++;
                    continue;
                }

                IMultiplayerPeer peer = Helper.Multiplayer.GetConnectedPlayer(farmer.UniqueMultiplayerID);
                if (peer != null && peer.GetMod(ModMessages.ModID) != null)
                {
                    count++;
                }
            }
            return Math.Max(1, count);
        }

        public static void OnModMessageReceived(object sender, ModMessageReceivedEventArgs e)
        {
            if (e.FromModID != ModMessages.ModID)
                return;

            switch (e.Type)
            {
                case ModMessages.XpGain:
                    ReceiveExp(e.ReadAs<XpGainMessage>());
                    break;
                case ModMessages.MasteryLevel:
                    SetMasteryExp(e.ReadAs<MasteryLevelMessage>().HowMuch);
                    break;
                case ModMessages.UpdateConfig:
                    ModEntry.HostConfig = e.ReadAs<UpdateConfigMessage>();
                    break;
            }
        }

        static void ReceiveExp(XpGainMessage message)
        {
            bool isVanillaSkill = int.TryParse(message.Which, out int skillId) && Enum.IsDefined(typeof(SkillNames), skillId);
            if (isVanillaSkill)
            {
                FarmerPatches.GainExperience(Game1.player, skillId, message.HowMuch);
            }
            else if (ModEntry.spaceCoreLoaded)
            {
                ModPatches.SpaceCoreGainEXP(Game1.player, message.Which, message.HowMuch);
            }
            UpdateHVExp();
        }

        public static void OnPeerConnected(object sender, PeerConnectedEventArgs e)
        {
            if (Game1.player != Game1.MasterPlayer)
                return;

            long[] connectedPlayerID = { e.Peer.PlayerID };
            SendConfig(connectedPlayerID);

            if (!ModEntry.Config.EnableCatchupExp)
                return;

            Farmer playerConnected = Helper.Multiplayer.GetFarmerFromPeer(e.Peer);
            if (playerConnected == null)
            {
                Monitor.Log($"Could not find the farmer for player {e.Peer.PlayerID}, skipping catchup exp.", LogLevel.Warn);
                return;
            }

            long[] otherPlayerIDs = GetOtherPlayerIDs(e.Peer.PlayerID);
            CatchUpVanillaSkills(playerConnected, connectedPlayerID, otherPlayerIDs);
            UpdateHVExp();
            if (ModEntry.spaceCoreLoaded)
            {
                CatchUpSpaceCoreSkills(playerConnected, connectedPlayerID, otherPlayerIDs);
            }
            CatchUpMastery(playerConnected, connectedPlayerID, otherPlayerIDs);
        }

        static void CatchUpVanillaSkills(Farmer playerConnected, long[] connectedPlayerID, long[] otherPlayerIDs)
        {
            int luck = (int)SkillNames.Luck;
            if (ModEntry.Config.ResetLuck)
            {
                playerConnected.experiencePoints[luck] = 0;
                playerConnected.luckLevel.Value = 0;
            }

            for (int i = 0; i < Game1.player.experiencePoints.Count; i++)
            {
                if (i == luck && (ModEntry.Config.ResetLuck || !ModEntry.Config.UseLuck))
                    continue;

                int difference = playerConnected.experiencePoints[i] - Game1.player.experiencePoints[i];
                if (difference > 0)
                {
                    FarmerPatches.GainExperience(Game1.player, i, difference);
                    SendExp(i.ToString(), difference, otherPlayerIDs);
                }
                else if (difference < 0)
                {
                    SendExp(i.ToString(), -difference, connectedPlayerID);
                }
            }
        }

        static void CatchUpSpaceCoreSkills(Farmer playerConnected, long[] connectedPlayerID, long[] otherPlayerIDs)
        {
            foreach (var skillTuple in SpaceCoreHelper.GetExperienceAndLevels(playerConnected))
            {
                string skillName = skillTuple.Item1;
                int clientXP = skillTuple.Item2;
                if (!SpaceCoreHelper.TryGetExperienceFor(Game1.player, skillName, out int hostXP))
                    continue;

                int difference = clientXP - hostXP;
                if (difference > 0)
                {
                    ModPatches.SpaceCoreGainEXP(Game1.player, skillName, difference);
                    SendExp(skillName, difference, otherPlayerIDs);
                }
                else if (difference < 0)
                {
                    SendExp(skillName, -difference, connectedPlayerID);
                }
            }
        }

        static void CatchUpMastery(Farmer playerConnected, long[] connectedPlayerID, long[] otherPlayerIDs)
        {
            uint clientMastery = playerConnected.stats.Get("MasteryExp");
            uint hostMastery = Game1.player.stats.Get("MasteryExp");

            if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
            {
                Monitor.Log($"Host player Mastery: {hostMastery} {Game1.player.Name}", LogLevel.Debug);
                Monitor.Log($"Connected player Mastery: {clientMastery} {playerConnected.Name}", LogLevel.Debug);
            }

            bool hasMastery = playerConnected.Level >= 25 || Game1.player.Level >= 25;
            if (!hasMastery)
                return;

            if (clientMastery > hostMastery)
            {
                SetMasteryExp(clientMastery);
                SendMastery(clientMastery, otherPlayerIDs);
            }
            else
            {
                SendMastery(hostMastery, connectedPlayerID);
            }
        }

        static void SetMasteryExp(uint masteryExp)
        {
            int old = MasteryTrackerMenu.getCurrentMasteryLevel();
            Game1.player.stats.Set("MasteryExp", masteryExp);
            if (ModEntry.Config.ShouldLog(ConfigLogLevel.Debug))
            {
                Monitor.Log($"Mastery Exp set to {masteryExp} {Game1.player.Name}", LogLevel.Debug);
            }
            if (MasteryTrackerMenu.getCurrentMasteryLevel() > old)
            {
                Game1.showGlobalMessage(Game1.content.LoadString("Strings\\1_6_Strings:Mastery_newlevel"));
                Game1.playSound("newArtifact", null);
            }
        }

        static void UpdateHVExp()
        {
            if (!ModEntry.IsHVLoaded)
                return;

            IMod modEntry = Helper.GetModEntryFor("jahangmar.LevelingAdjustment");
            Helper.Reflection.GetMethod(modEntry, "SetOldExpArray").Invoke();
        }

        static long[] GetOtherPlayerIDs(long connectedPlayerID)
        {
            List<long> playerIDs = new();
            foreach (IMultiplayerPeer peer in Helper.Multiplayer.GetConnectedPlayers())
            {
                if (peer.PlayerID != connectedPlayerID)
                {
                    playerIDs.Add(peer.PlayerID);
                }
            }
            return playerIDs.ToArray();
        }
    }
}
