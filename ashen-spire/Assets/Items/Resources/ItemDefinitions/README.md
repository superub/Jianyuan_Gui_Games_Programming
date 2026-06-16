# Item Definitions

Create item data here with `Create > Ashen Spire > Inventory > Item Definition`.

This folder is inside `Resources` so saved inventory item IDs can be resolved at runtime with `Resources.LoadAll<ItemDefinition>("ItemDefinitions")`.

For sliced item sprites, select one or more `Sprite` assets in the Project window and use `Ashen Spire > Inventory > Batch Create Item Definitions`. Choose the category first, then the tool will generate `ItemDefinition` assets with those sprites assigned as icons.

## Folder Structure

- `Currency`: upgrade currencies such as ash essence.
- `Materials/Ores`: mined ores and stones.
- `Materials/MonsterDrops`: claws, fangs, bones, eyes, feathers, and similar drops.
- `Materials/Gatherables`: herbs, plants, and field-gathered resources.
- `Materials/CraftingComponents`: refined bars, parts, and crafted components.
- `Materials/Gems`: gems and magical crystals.
- `Materials/Essences`: soul, ash, elemental, or magical essences.
- `Consumables/Potions`: healing, mana, stamina, and buff potions.
- `Consumables/Scrolls`: single-use magic or utility scrolls.
- `Consumables/Food`, `Bombs`, `Utility`: other usable items.
- `Equipment/Weapons`: weapons.
- `Equipment/Helmets`, `Armors`, `Gloves`, `Boots`: armor pieces.
- `Equipment/Rings`, `Necklaces`, `Talismans`: accessories.
- `Quest`: quest and story items.

Keep `itemId` stable after shipping saves. Display names, descriptions, icons, and folder locations can change safely.
