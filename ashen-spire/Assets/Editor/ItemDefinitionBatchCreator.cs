#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public class ItemDefinitionBatchCreator : EditorWindow
{
    private const string ItemDefinitionRoot = "Assets/Items/Resources/ItemDefinitions";

    private ItemType itemType = ItemType.Material;
    private MaterialType materialType = MaterialType.Ore;
    private ConsumableType consumableType = ConsumableType.Potion;
    private CurrencyType currencyType = CurrencyType.None;
    private string outputFolder = ItemDefinitionRoot + "/Materials/Ores";
    private string itemIdPrefix = string.Empty;
    private string displayNamePrefix = string.Empty;
    private int maxStack = 99;
    private int currencyValuePerItem = 1;
    private int weaponAttackBonus;
    private int defenseBonus;
    private Vector2 scrollPosition;

    [MenuItem("Ashen Spire/Inventory/Batch Create Item Definitions")]
    public static void Open()
    {
        ItemDefinitionBatchCreator window = GetWindow<ItemDefinitionBatchCreator>("Item Definition Creator");
        window.minSize = new Vector2(420f, 460f);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Batch Create Item Definitions", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Select sliced Sprite assets in the Project window, choose a category, then create ItemDefinition assets using those sprites as icons.", MessageType.Info);

        EditorGUI.BeginChangeCheck();
        itemType = (ItemType)EditorGUILayout.EnumPopup("Item Type", itemType);
        if (itemType == ItemType.Material)
        {
            materialType = (MaterialType)EditorGUILayout.EnumPopup("Material Type", materialType);
        }

        if (itemType == ItemType.Consumable)
        {
            consumableType = (ConsumableType)EditorGUILayout.EnumPopup("Consumable Type", consumableType);
        }

        if (itemType == ItemType.Currency)
        {
            currencyType = (CurrencyType)EditorGUILayout.EnumPopup("Currency Type", currencyType);
        }

        if (EditorGUI.EndChangeCheck())
        {
            outputFolder = GetSuggestedFolder(itemType, materialType, consumableType);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            outputFolder = EditorGUILayout.TextField("Output Folder", outputFolder);
            if (GUILayout.Button("Suggest", GUILayout.Width(74f)))
            {
                outputFolder = GetSuggestedFolder(itemType, materialType, consumableType);
            }
        }

        itemIdPrefix = EditorGUILayout.TextField("Item ID Prefix", itemIdPrefix);
        displayNamePrefix = EditorGUILayout.TextField("Display Prefix", displayNamePrefix);

        EditorGUILayout.Space(6f);
        DrawStackingFields();
        DrawEquipmentFields();

        EditorGUILayout.Space(8f);
        DrawSelectionPreview();

        GUI.enabled = GetSelectedSprites().Count > 0;
        if (GUILayout.Button("Create ItemDefinitions From Selected Sprites", GUILayout.Height(32f)))
        {
            CreateDefinitions();
        }
        GUI.enabled = true;
    }

    private void DrawStackingFields()
    {
        if (ItemDefinition.GetEquipmentSlot(itemType) != EquipmentSlot.None)
        {
            EditorGUILayout.LabelField("Stacking", "Equipment is always non-stackable.");
            return;
        }

        maxStack = EditorGUILayout.IntField("Max Stack", Mathf.Max(1, maxStack));
        if (itemType == ItemType.Currency)
        {
            currencyValuePerItem = EditorGUILayout.IntField("Currency Value", Mathf.Max(1, currencyValuePerItem));
        }
    }

    private void DrawEquipmentFields()
    {
        if (ItemDefinition.GetEquipmentSlot(itemType) == EquipmentSlot.None)
        {
            return;
        }

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Default Equipment Stats", EditorStyles.boldLabel);
        weaponAttackBonus = EditorGUILayout.IntField("Attack Bonus", weaponAttackBonus);
        defenseBonus = EditorGUILayout.IntField("Defense Bonus", defenseBonus);
    }

    private void DrawSelectionPreview()
    {
        List<Sprite> sprites = GetSelectedSprites();
        EditorGUILayout.LabelField($"Selected Sprites: {sprites.Count}", EditorStyles.boldLabel);
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(120f));
        foreach (Sprite sprite in sprites)
        {
            EditorGUILayout.ObjectField(sprite, typeof(Sprite), false);
        }
        EditorGUILayout.EndScrollView();
    }

    private void CreateDefinitions()
    {
        List<Sprite> sprites = GetSelectedSprites();
        if (sprites.Count == 0)
        {
            return;
        }

        EnsureFolder(outputFolder);

        foreach (Sprite sprite in sprites)
        {
            string baseId = ToSnakeCase(sprite.name);
            if (!string.IsNullOrWhiteSpace(itemIdPrefix))
            {
                baseId = $"{ToSnakeCase(itemIdPrefix)}_{baseId}";
            }

            string assetName = ToPascalCase(baseId);
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{outputFolder}/{assetName}.asset");
            ItemDefinition item = CreateInstance<ItemDefinition>();
            item.itemId = baseId;
            item.displayName = BuildDisplayName(sprite.name);
            item.description = string.Empty;
            item.itemType = itemType;
            item.icon = sprite;
            item.materialType = itemType == ItemType.Material ? materialType : MaterialType.None;
            item.consumableType = itemType == ItemType.Consumable ? consumableType : ConsumableType.None;
            item.stackable = ItemDefinition.GetEquipmentSlot(itemType) == EquipmentSlot.None;
            item.maxStack = item.stackable ? Mathf.Max(1, maxStack) : 1;
            item.currencyType = itemType == ItemType.Currency ? currencyType : CurrencyType.None;
            item.currencyValuePerItem = Mathf.Max(1, currencyValuePerItem);
            item.weaponAttackBonus = weaponAttackBonus;
            item.defenseBonus = defenseBonus;

            AssetDatabase.CreateAsset(item, assetPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Item Definitions Created", $"Created {sprites.Count} item definitions in:\n{outputFolder}", "OK");
    }

    private string BuildDisplayName(string spriteName)
    {
        string displayName = ToTitleCase(spriteName);
        if (!string.IsNullOrWhiteSpace(displayNamePrefix))
        {
            displayName = $"{displayNamePrefix} {displayName}";
        }

        return displayName;
    }

    private static List<Sprite> GetSelectedSprites()
    {
        List<Sprite> sprites = new List<Sprite>();
        foreach (Object selectedObject in Selection.objects)
        {
            if (selectedObject is Sprite sprite)
            {
                sprites.Add(sprite);
                continue;
            }

            string path = AssetDatabase.GetAssetPath(selectedObject);
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite nestedSprite && !sprites.Contains(nestedSprite))
                {
                    sprites.Add(nestedSprite);
                }
            }
        }

        sprites.Sort((left, right) => string.Compare(left.name, right.name, System.StringComparison.Ordinal));
        return sprites;
    }

    private static string GetSuggestedFolder(ItemType type, MaterialType material, ConsumableType consumable)
    {
        return type switch
        {
            ItemType.Currency => ItemDefinitionRoot + "/Currency",
            ItemType.Material => $"{ItemDefinitionRoot}/Materials/{GetMaterialFolder(material)}",
            ItemType.Consumable => $"{ItemDefinitionRoot}/Consumables/{GetConsumableFolder(consumable)}",
            ItemType.Weapon => ItemDefinitionRoot + "/Equipment/Weapons",
            ItemType.Helmet => ItemDefinitionRoot + "/Equipment/Helmets",
            ItemType.Armor => ItemDefinitionRoot + "/Equipment/Armors",
            ItemType.Gloves => ItemDefinitionRoot + "/Equipment/Gloves",
            ItemType.Boots => ItemDefinitionRoot + "/Equipment/Boots",
            ItemType.Ring => ItemDefinitionRoot + "/Equipment/Rings",
            ItemType.Necklace => ItemDefinitionRoot + "/Equipment/Necklaces",
            ItemType.Talisman => ItemDefinitionRoot + "/Equipment/Talismans",
            ItemType.Quest => ItemDefinitionRoot + "/Quest",
            _ => ItemDefinitionRoot
        };
    }

    private static string GetMaterialFolder(MaterialType type)
    {
        return type switch
        {
            MaterialType.Ore => "Ores",
            MaterialType.MonsterDrop => "MonsterDrops",
            MaterialType.Gatherable => "Gatherables",
            MaterialType.CraftingComponent => "CraftingComponents",
            MaterialType.Gem => "Gems",
            MaterialType.Essence => "Essences",
            _ => "CraftingComponents"
        };
    }

    private static string GetConsumableFolder(ConsumableType type)
    {
        return type switch
        {
            ConsumableType.Potion => "Potions",
            ConsumableType.Scroll => "Scrolls",
            ConsumableType.Food => "Food",
            ConsumableType.Bomb => "Bombs",
            ConsumableType.Utility => "Utility",
            _ => "Utility"
        };
    }

    private static void EnsureFolder(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int index = 1; index < parts.Length; index++)
        {
            string next = $"{current}/{parts[index]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[index]);
            }

            current = next;
        }
    }

    private static string ToSnakeCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "new_item";
        }

        StringBuilder builder = new StringBuilder();
        bool previousWasSeparator = true;
        foreach (char character in value)
        {
            if (char.IsLetterOrDigit(character))
            {
                if (char.IsUpper(character) && builder.Length > 0 && !previousWasSeparator)
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(character));
                previousWasSeparator = false;
            }
            else if (!previousWasSeparator)
            {
                builder.Append('_');
                previousWasSeparator = true;
            }
        }

        string result = builder.ToString().Trim('_');
        return string.IsNullOrWhiteSpace(result) ? "item" : result;
    }

    private static string ToPascalCase(string value)
    {
        string[] parts = ToSnakeCase(value).Split('_');
        StringBuilder builder = new StringBuilder();
        foreach (string part in parts)
        {
            if (string.IsNullOrWhiteSpace(part))
            {
                continue;
            }

            builder.Append(char.ToUpperInvariant(part[0]));
            if (part.Length > 1)
            {
                builder.Append(part.Substring(1));
            }
        }

        return builder.Length > 0 ? builder.ToString() : "NewItem";
    }

    private static string ToTitleCase(string value)
    {
        string snake = ToSnakeCase(value);
        string[] parts = snake.Split('_');
        for (int index = 0; index < parts.Length; index++)
        {
            if (string.IsNullOrWhiteSpace(parts[index]))
            {
                continue;
            }

            parts[index] = char.ToUpperInvariant(parts[index][0]) + (parts[index].Length > 1 ? parts[index].Substring(1) : string.Empty);
        }

        return string.Join(" ", parts);
    }
}
#endif
