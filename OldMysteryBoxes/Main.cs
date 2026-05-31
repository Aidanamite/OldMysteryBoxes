using BepInEx;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OldMysteryBoxes
{
    [BepInPlugin("com.aidanamite.OldMysteryBoxes", "Old Mystery Boxes", "1.0.0")]
    public class Main : BaseUnityPlugin
    {
        public static Main instance;
        public void Awake()
        {
            instance = this;
            new Harmony("com.aidanamite.OldMysteryBoxes").PatchAll();
            Logger.LogInfo("Loaded");
        }
        public UiMysteryChestClaim hiddenUI;
        public void OnMysteryBoxClosed()
        {
            hiddenUI.SetVisibility(true);
            hiddenUI.RefreshInventory();
            hiddenUI.SetInteractive(true);

        }
    }

    [HarmonyPatch(typeof(UiMysteryChestClaim), "OnMysteryBoxItemPurchaseDone")]
    static class Patch_ClaimChest
    {
        static bool Prefix(UiMysteryChestClaim __instance, CommonInventoryResponse response)
        {
            if (response != null && response.Success)
            {
                KAUICursorManager.SetDefaultCursor("Loading", true);
                RsResourceManager.LoadAssetFromBundle("RS_DATA/pfuimysteryboxdo", "pfuimysteryboxdo", (a, b, c, d, e) =>
                {
                    if (b == RsResourceLoadEvent.ERROR)
                        GameUtilities.DisplayOKMessage("PfKAUIGenericDB", "Unable to load mystery box UI", Main.instance.gameObject, nameof(Main.OnMysteryBoxClosed), true);
                    else if (b != RsResourceLoadEvent.COMPLETE)
                        return;
                    KAUICursorManager.SetDefaultCursor("Arrow", true);
                    if (b == RsResourceLoadEvent.ERROR)
                        return;
                    (Main.instance.hiddenUI = __instance).SetVisibility(false);
                    var gameObject = Object.Instantiate((GameObject)d);
                    gameObject.name = "PfUiMysteryBox";
                    gameObject.GetComponent<UiMysteryBox>().OpenMysteryBox(__instance.pSelectedUserItemData.Item.ItemID, response.CommonInventoryIDs, Main.instance.gameObject);
                }, typeof(GameObject));
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UiMysteryBoxMenu), "LoadWidget")]
    static class Patch_AddItemWidget
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var i in instructions) {
                yield return i;
                if (i.operand is MethodInfo m && m.Name == "DuplicateWidget")
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldarg_2);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patch_AddItemWidget), nameof(TweakWidget)));
                }
            }
        }
        static KAWidget TweakWidget(KAWidget item, UiMysteryBoxMenu instance, int pos)
        {
            int min = int.MaxValue;
            int max = int.MinValue;
            foreach (var widget in instance._Template.GetComponentsInChildren<UIWidget>(true))
            {
                if (widget.depth < min)
                    min = widget.depth;
                if (widget.depth > max)
                    max = widget.depth;
            }
            var offset = (min - max - 1) * pos;
            foreach (var widget in item.GetComponentsInChildren<UIWidget>(true))
                widget.depth += offset;
            return item;
        }
    }
}