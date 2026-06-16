# Interactable Prefabs

Use the subfolders by gameplay role:
- `ResourceNodes`: scene objects such as ore deposits that should be placed in the level and attacked/mined before dropping items.
- `Pickups`: dropped or placed item pickups that the player can collect directly.
- Shops or NPC services with `ShopInteractable`.
- Recipe menus with `CraftingMenuInteractable`.
- Simple one-click forge/crafting stations with `CraftingStationInteractable`.

For copper ore, place `ResourceNodes/CopperOreMineableNode.prefab` in the scene. Do not place `Pickups/CopperOrePickup.prefab` unless you intentionally want a collectible item already lying on the ground.

NPC service examples:
- Sister Eileen: add `ShopInteractable` for potion sales, and `CraftingMenuInteractable` for consumable recipes.
- Wulf the Smith: add `ShopInteractable` for weapon sales, and `CraftingMenuInteractable` for weapon upgrade recipes.
- Merchant: add `ShopInteractable`; use `sellToPlayer` for goods and `buyFromPlayer` for gathering/monster material trade-ins.

If a `StoryNpc` also uses `E` for dialogue, put the shop/crafting component on a small child trigger object near the NPC, or disable the NPC dialogue key while testing the shop.

Art can be empty for now. Add a `SpriteRenderer` later when the asset is ready.
