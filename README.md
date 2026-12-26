# Cabin Upgrade Patch — source package

This repository contains the source/build package, not an installable mod ZIP until the GitHub Actions build succeeds.

## Intended behavior
- Detects when the active player's actual home is the existing `Cabin` and its `Cabin.owner` resolves to that same player.
- Shows Robin's upgrade option with the Cabin label, while retaining the vanilla response key.
- Delegates the actual upgrade to Stardew Valley's original `carpenter_Upgrade` dialogue action and `Farmer.dayupdate` sequence.
- Does not alter the save, player IDs, `farmhandReference`, Cabin type, building ID, interior unique name, or `homeLocation`.
- Does not implement a second countdown or duplicate the game's costs/materials logic.

## Save-specific finding
The supplied winter 18 save has the same multiplayer ID in the root player and the farmhand record. In Stardew Valley 1.6, `Game1.getAllFarmers()` yields the master player before farmhands, and `NetFarmerRef` resolves the first matching ID. In this save, the Cabin owner therefore resolves to the root player. Since that player's `homeLocation` points to the Cabin, the native house-upgrade path should target the Cabin. The duplicate farmhand record is not rewritten by this patch.

## Build
Push the repository to GitHub, then run the `Build mod` workflow. Download the resulting artifact from the successful Actions run. Do not install this source package directly.

## Compatibility target
Stardew Valley 1.6.15.x / SMAPI 4.3.2.x (Android target). A successful compile is not a substitute for Android in-game verification.

## Safety
Back up the save before testing. Install on the device running the save as host. Test one Cabin upgrade and verify the interior before continuing the live save.
