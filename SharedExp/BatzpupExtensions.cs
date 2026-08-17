using Microsoft.Xna.Framework;
using Netcode;
using StardewModdingAPI;
using StardewValley;

namespace SharedExp
{
    
    public static class BatzpupExtensions
    {
        public static Farmer GetHostFarmer()
        {
            return Game1.MasterPlayer;
        }
        public static Farmer GetFarmerFromPeer(this IMultiplayerHelper helper, IMultiplayerPeer peer)
        {
            foreach (Farmer farmer in Game1.getOnlineFarmers())
            {
                if (farmer.UniqueMultiplayerID == peer.PlayerID)
                {
                    return farmer;
                }
            }
            return null;
        }
    }
}
