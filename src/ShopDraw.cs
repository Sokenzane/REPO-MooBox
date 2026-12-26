using System;
using System.Collections.Generic;
using HarmonyLib;

namespace MooBox
{
    /// <summary>
    /// One moo box per shop visit at most. The game ties the two together: an item's odds come from how many copies may
    /// be for sale. So the box gets several tickets in the draw, and the others are torn up once one is drawn. All on the host.
    /// </summary>
    internal static class ShopDraw
    {
        [HarmonyPatch(typeof(ShopManager), "GetAllItemsFromStatsManager")]
        static class Tickets
        {
            [HarmonyPostfix]
            static void Postfix(ShopManager __instance)
            {
                try
                {
                    var box = MooPrefab.Item;
                    if (!box || SemiFunc.IsNotMasterClient()) return;
                    var draw = __instance.potentialItems;
                    draw.RemoveAll(x => x == box);
                    if (SemiFunc.StatGetItemsPurchased(box.name) >= ModConfig.MaxOwned.Value) return;
                    // Like the game: something the team can't afford is only shown one time out of four.
                    if (ModConfig.PriceK.Value > __instance.totalCurrency && UnityEngine.Random.Range(0, 100) >= 25) return;
                    // The list is already shuffled: anywhere in it is as good a draw as any other item's.
                    for (int i = 0; i < ModConfig.Tickets.Value; i++) draw.Insert(UnityEngine.Random.Range(0, draw.Count + 1), box);
                }
                catch (Exception e) { Plugin.Log.LogError(e); }
            }
        }

        [HarmonyPatch(typeof(PunManager), "SpawnShopItem")]
        static class OnlyOne
        {
            static int Count(List<Item> list) => MooPrefab.Item && list != null ? list.FindAll(x => x == MooPrefab.Item).Count : 0;
            [HarmonyPrefix] static void Prefix(List<Item> itemList, out int __state) => __state = Count(itemList);

            [HarmonyPostfix]
            static void Postfix(List<Item> itemList, int __state)
            {
                if (Count(itemList) >= __state) return;
                itemList.RemoveAll(x => x == MooPrefab.Item);
                Plugin.Log.LogInfo("A moo box is for sale in this shop.");
            }
        }
    }
}
