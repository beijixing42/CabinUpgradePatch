using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Locations;
using xTile.Dimensions;

namespace CabinUpgradePatch
{
    public sealed class ModEntry : Mod
    {
        private Harmony harmony;

        public override void Entry(IModHelper helper)
        {
            harmony = new Harmony(ModManifest.UniqueID);
            var target = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.carpenters), new[] { typeof(Location) });
            if (target == null)
            {
                Monitor.Log("Could not find GameLocation.carpenters(Location); patch not applied.", LogLevel.Error);
                return;
            }

            harmony.Patch(target, prefix: new HarmonyMethod(typeof(ModEntry), nameof(CarpentersPrefix)));
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        }

        private void OnSaveLoaded(object sender, StardewModdingAPI.Events.SaveLoadedEventArgs e)
        {
            if (!Context.IsMainPlayer || Game1.player == null)
                return;

            try
            {
                FarmHouse home = Utility.getHomeOfFarmer(Game1.player);
                if (home is Cabin cabin && ReferenceEquals(cabin.owner, Game1.player))
                {
                    Monitor.Log(
                        $"Detected player's actual home as Cabin '{cabin.NameOrUniqueName}', upgrade level {Game1.player.HouseUpgradeLevel}. The patch will call Robin's original house-upgrade flow; no save IDs or Cabin links will be rewritten.",
                        LogLevel.Info
                    );
                }
                else
                {
                    Monitor.Log("Player home is not a Cabin owned by the active player; vanilla Robin behavior will be left unchanged.", LogLevel.Trace);
                }
            }
            catch (System.Exception ex)
            {
                Monitor.Log("Couldn't validate the player's Cabin home: " + ex.Message, LogLevel.Warn);
            }
        }

        private static bool CarpentersPrefix(GameLocation __instance, Location tileLocation, ref bool __result)
        {
            if (!Context.IsMainPlayer || !Game1.IsMasterGame || Game1.player == null)
                return true;
            if (Game1.player.daysUntilHouseUpgrade.Value >= 0 || Game1.IsThereABuildingUnderConstruction("Robin"))
                return true;

            NPC robin = __instance.characters.FirstOrDefault(character => character.Name == "Robin");
            if (robin == null || Vector2.Distance(robin.Tile, new Vector2(tileLocation.X, tileLocation.Y)) > 3f)
                return true;

            Cabin cabin;
            try
            {
                cabin = Utility.getHomeOfFarmer(Game1.player) as Cabin;
            }
            catch
            {
                return true;
            }

            // In the supplied save, the root player and farmhand record share a UID.
            // NetFarmerRef resolves the master player first, so the native upgrade flow
            // targets this Cabin through Game1.player without rewriting save identities.
            if (cabin == null || !ReferenceEquals(cabin.owner, Game1.player)
                || !string.Equals(Game1.player.homeLocation.Value, cabin.NameOrUniqueName, System.StringComparison.Ordinal))
                return true;

            robin.faceDirection(2);
            OpenRobinMenuForCabin(__instance);
            __result = true;
            return false;
        }

        private static void OpenRobinMenuForCabin(GameLocation location)
        {
            var options = new System.Collections.Generic.List<Response>
            {
                new Response("Shop", Game1.content.LoadString("Strings\\Locations:ScienceHouse_CarpenterMenu_Shop"))
            };

            if (Game1.player.HouseUpgradeLevel < 3)
            {
                // Keep the vanilla response key so the original cost, materials,
                // countdown, furniture handling, and map upgrade logic remain in charge.
                options.Add(new Response("Upgrade", Game1.content.LoadString("Strings\\Locations:ScienceHouse_CarpenterMenu_UpgradeCabin")));
            }
            else if ((Game1.MasterPlayer.mailReceived.Contains("ccIsComplete")
                || Game1.MasterPlayer.mailReceived.Contains("JojaMember")
                || Game1.MasterPlayer.hasCompletedCommunityCenter())
                && Game1.RequireLocation<Town>("Town", false).daysUntilCommunityUpgrade.Value <= 0)
            {
                if (!Game1.MasterPlayer.mailReceived.Contains("pamHouseUpgrade")
                    || !Game1.MasterPlayer.mailReceived.Contains("communityUpgradeShortcuts"))
                    options.Add(new Response("CommunityUpgrade", Game1.content.LoadString("Strings\\Locations:ScienceHouse_CarpenterMenu_CommunityUpgrade")));
            }

            if (Game1.player.HouseUpgradeLevel >= 2)
                options.Add(new Response("Renovate", Game1.content.LoadString("Strings\\Locations:ScienceHouse_CarpenterMenu_RenovateCabin")));

            options.Add(new Response("Construct", Game1.content.LoadString("Strings\\Locations:ScienceHouse_CarpenterMenu_Construct")));
            options.Add(new Response("Leave", Game1.content.LoadString("Strings\\Locations:ScienceHouse_CarpenterMenu_Leave")));

            location.createQuestionDialogue(Game1.content.LoadString("Strings\\Locations:ScienceHouse_CarpenterMenu"), options.ToArray(), (_, answer) =>
            {
                location.answerDialogueAction("carpenter_" + answer, null);
            });
        }
    }
}
