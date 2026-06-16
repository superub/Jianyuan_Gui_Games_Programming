using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GameSaveSystem : MonoBehaviour
{
    private const string SaveFileName = "ashen_spire_save.json";
    private const string SaveSlotFileNameFormat = "ashen_spire_save_slot_{0}.json";
    public const int MaxSaveSlots = 3;
    private const bool EnableAutoSave = false;
    private const float AutoSaveInterval = 8f;
    private const float PositionSaveThreshold = 0.2f;

    private static GameSaveSystem instance;
    private static bool shouldApplySaveOnNextScene;
    private static int activeSaveSlot = 1;

    private PlayerHealth playerHealth;
    private PlayerProgression playerProgression;
    private PlayerResources playerResources;
    private PlayerInventory playerInventory;
    private PlayerQuestLog playerQuestLog;
    private bool isApplyingSave;
    private float nextAutoSaveTime;
    private Vector3 lastSavedPosition;

    public static int ActiveSaveSlot => activeSaveSlot;
    public static bool HasSave => HasSaveInSlot(activeSaveSlot);
    public static string SavePath => GetSavePath(activeSaveSlot);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureRuntimeInstance()
    {
        EnsureInstance();
    }

    public static GameSaveSystem EnsureInstance()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject existing = GameObject.Find(nameof(GameSaveSystem));
        if (existing != null && existing.TryGetComponent(out GameSaveSystem saveSystem))
        {
            instance = saveSystem;
            return instance;
        }

        GameObject owner = new GameObject(nameof(GameSaveSystem));
        instance = owner.AddComponent<GameSaveSystem>();
        DontDestroyOnLoad(owner);
        return instance;
    }

    public static void LoadSavedGameOrScene(string fallbackSceneName)
    {
        LoadSavedGameOrScene(fallbackSceneName, activeSaveSlot);
    }

    public static void BeginNewGame()
    {
        EnsureInstance();
        shouldApplySaveOnNextScene = false;
    }

    public static void LoadSavedGameOrScene(string fallbackSceneName, int saveSlot)
    {
        EnsureInstance();
        activeSaveSlot = ClampSaveSlot(saveSlot);

        GameSaveData saveData = TryLoadData(activeSaveSlot);
        string sceneToLoad = ResolveLoadableSceneName(saveData?.sceneName, fallbackSceneName);
        shouldApplySaveOnNextScene = saveData != null && sceneToLoad == saveData.sceneName;

        if (string.IsNullOrWhiteSpace(sceneToLoad))
        {
            return;
        }

        SceneManager.LoadScene(sceneToLoad);
    }

    private static string ResolveLoadableSceneName(string savedSceneName, string fallbackSceneName)
    {
        if (!string.IsNullOrWhiteSpace(savedSceneName) && Application.CanStreamedLevelBeLoaded(savedSceneName))
        {
            return savedSceneName;
        }

        return fallbackSceneName;
    }

    public static void DeleteSave()
    {
        DeleteSave(activeSaveSlot);
    }

    public static void DeleteSave(int saveSlot)
    {
        shouldApplySaveOnNextScene = false;
        activeSaveSlot = ClampSaveSlot(saveSlot);

        if (!HasSaveInSlot(activeSaveSlot))
        {
            return;
        }

        File.Delete(GetSavePath(activeSaveSlot));
    }

    public static GameSaveData TryLoadData()
    {
        return TryLoadData(activeSaveSlot);
    }

    public static GameSaveData TryLoadData(int saveSlot)
    {
        saveSlot = ClampSaveSlot(saveSlot);
        string savePath = GetSavePath(saveSlot);
        if (!File.Exists(savePath))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(savePath);
            return JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to read save data at {savePath}: {exception.Message}");
            return null;
        }
    }

    public static bool HasSaveInSlot(int saveSlot)
    {
        return File.Exists(GetSavePath(saveSlot));
    }

    public static string GetSavePath(int saveSlot)
    {
        saveSlot = ClampSaveSlot(saveSlot);
        string fileName = saveSlot == 1 ? SaveFileName : string.Format(SaveSlotFileNameFormat, saveSlot);
        return Path.Combine(Application.persistentDataPath, fileName);
    }

    public static void SetActiveSaveSlot(int saveSlot)
    {
        activeSaveSlot = ClampSaveSlot(saveSlot);
    }

    public static string GetSaveSlotSummary(int saveSlot)
    {
        GameSaveData saveData = TryLoadData(saveSlot);
        if (saveData == null)
        {
            return "Empty";
        }

        string scene = string.IsNullOrWhiteSpace(saveData.sceneName) ? "Unknown Scene" : saveData.sceneName;
        if (DateTime.TryParse(saveData.savedAtUtc, out DateTime savedAtUtc))
        {
            return $"{scene}  {savedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}";
        }

        return scene;
    }

    public bool SaveCurrentGame()
    {
        return SaveCurrentGame(activeSaveSlot);
    }

    public bool SaveCurrentGame(int saveSlot)
    {
        if (playerHealth == null || playerProgression == null)
        {
            BindPlayer();
        }

        if (isApplyingSave || playerHealth == null || playerProgression == null || playerHealth.IsDead || playerHealth.CurrentHealth <= 0)
        {
            return false;
        }

        activeSaveSlot = ClampSaveSlot(saveSlot);
        GameSaveData saveData = BuildSaveData();
        saveData.saveSlot = activeSaveSlot;
        WriteSaveData(saveData, activeSaveSlot);
        lastSavedPosition = saveData.playerPosition;
        return true;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        UnbindPlayer();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (EnableAutoSave && isPaused)
        {
            SaveCurrentGame();
        }
    }

    private void OnApplicationQuit()
    {
        if (EnableAutoSave)
        {
            SaveCurrentGame();
        }
    }

    private void Update()
    {
        if (!EnableAutoSave)
        {
            return;
        }

        if (Time.unscaledTime < nextAutoSaveTime)
        {
            return;
        }

        nextAutoSaveTime = Time.unscaledTime + AutoSaveInterval;

        if (playerHealth == null || Vector3.Distance(playerHealth.transform.position, lastSavedPosition) < PositionSaveThreshold)
        {
            return;
        }

        SaveCurrentGame();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindPlayer();
        ApplySaveIfAvailable(scene.name);
    }

    private void BindPlayer()
    {
        UnbindPlayer();

        playerHealth = FindObjectOfType<PlayerHealth>();
        if (playerHealth == null)
        {
            return;
        }

        playerProgression = PlayerProgression.GetOrAdd(playerHealth.gameObject);
        playerResources = PlayerResources.GetOrAdd(playerHealth.gameObject);
        playerInventory = PlayerInventory.GetOrAdd(playerHealth.gameObject);
        playerQuestLog = PlayerQuestLog.GetOrAdd(playerHealth.gameObject);
        PlayerInteractor.GetOrAdd(playerHealth.gameObject);
        GameplayPauseMenu.GetOrAdd(playerHealth.gameObject);
        DeveloperModifier.GetOrAdd(playerHealth.gameObject);
        InventoryUI.GetOrAdd(playerHealth.gameObject);
        QuestLogUI.GetOrAdd(playerHealth.gameObject);
        playerHealth.HealthChanged += OnHealthChanged;

        if (playerProgression != null)
        {
            playerProgression.ProgressionChanged += OnProgressionChanged;
        }

        if (playerInventory != null)
        {
            playerInventory.InventoryChanged += OnInventoryChanged;
        }

        if (playerQuestLog != null)
        {
            playerQuestLog.QuestLogChanged += OnQuestLogChanged;
        }
    }

    private void UnbindPlayer()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= OnHealthChanged;
        }

        if (playerProgression != null)
        {
            playerProgression.ProgressionChanged -= OnProgressionChanged;
        }

        if (playerInventory != null)
        {
            playerInventory.InventoryChanged -= OnInventoryChanged;
        }

        if (playerQuestLog != null)
        {
            playerQuestLog.QuestLogChanged -= OnQuestLogChanged;
        }

        playerHealth = null;
        playerProgression = null;
        playerResources = null;
        playerInventory = null;
        playerQuestLog = null;
    }

    private void ApplySaveIfAvailable(string loadedSceneName)
    {
        if (playerHealth == null || playerProgression == null)
        {
            return;
        }

        GameSaveData saveData = TryLoadData(activeSaveSlot);
        if (!shouldApplySaveOnNextScene || saveData == null || saveData.sceneName != loadedSceneName)
        {
            lastSavedPosition = playerHealth.transform.position;
            shouldApplySaveOnNextScene = false;
            return;
        }

        isApplyingSave = true;
        playerProgression.ApplySaveData(
            saveData.ashEssence,
            saveData.vitalityLevel,
            saveData.strengthLevel,
            saveData.fortitudeLevel,
            saveData.version >= 5 ? saveData.mindLevel : 0,
            saveData.version >= 5 ? saveData.enduranceLevel : 0,
            saveData.dashUnlocked,
            saveData.doubleJumpUnlocked,
            saveData.combo2Unlocked,
            saveData.combo3Unlocked,
            saveData.enchantedStrikeUnlocked,
            saveData.chargeAttackUnlocked,
            saveData.swordWaveUnlocked,
            saveData.ultimateUnlocked,
            saveData.agilityLevel,
            false);
        playerInventory?.ApplySaveData(
            saveData.inventoryItems,
            saveData.version >= 7 ? saveData.equipmentItems : null,
            saveData.version >= 8 ? saveData.quickConsumableItemIds : null);
        playerQuestLog?.ApplySaveData(saveData.version >= 6 ? saveData.questEntries : null);
        playerHealth.ApplySavedHealth(saveData.currentHealth);
        bool hasSavedResources = saveData.version >= 3;
        playerResources?.ApplySavedResources(
            hasSavedResources ? saveData.currentStamina : playerResources.MaxStamina,
            hasSavedResources ? saveData.currentMana : playerResources.MaxMana,
            hasSavedResources ? saveData.currentPoise : playerResources.MaxPoise);
        playerHealth.transform.position = saveData.playerPosition;
        lastSavedPosition = saveData.playerPosition;
        isApplyingSave = false;
        shouldApplySaveOnNextScene = false;
    }

    private void OnHealthChanged(int currentHealth, int maxHealth)
    {
        if (EnableAutoSave)
        {
            SaveCurrentGame();
        }
    }

    private void OnProgressionChanged()
    {
        if (EnableAutoSave)
        {
            SaveCurrentGame();
        }
    }

    private void OnInventoryChanged()
    {
        if (EnableAutoSave)
        {
            SaveCurrentGame();
        }
    }

    private void OnQuestLogChanged()
    {
        if (EnableAutoSave)
        {
            SaveCurrentGame();
        }
    }

    private GameSaveData BuildSaveData()
    {
        return new GameSaveData
        {
            savedAtUtc = DateTime.UtcNow.ToString("O"),
            saveSlot = activeSaveSlot,
            sceneName = SceneManager.GetActiveScene().name,
            playerPosition = playerHealth.transform.position,
            currentHealth = playerHealth.CurrentHealth,
            ashEssence = playerProgression.AshEssence,
            vitalityLevel = playerProgression.GetLevel(PlayerProgression.UpgradeType.Vitality),
            mindLevel = playerProgression.GetLevel(PlayerProgression.UpgradeType.Mind),
            strengthLevel = playerProgression.GetLevel(PlayerProgression.UpgradeType.Strength),
            fortitudeLevel = playerProgression.GetLevel(PlayerProgression.UpgradeType.Fortitude),
            enduranceLevel = playerProgression.GetLevel(PlayerProgression.UpgradeType.Endurance),
            agilityLevel = playerProgression.GetLevel(PlayerProgression.UpgradeType.Agility),
            currentStamina = playerResources != null ? playerResources.CurrentStamina : 0f,
            currentMana = playerResources != null ? playerResources.CurrentMana : 0f,
            currentPoise = playerResources != null ? playerResources.CurrentPoise : 0f,
            dashUnlocked = playerProgression.HasSkill(PlayerProgression.SkillType.Dash),
            doubleJumpUnlocked = playerProgression.HasSkill(PlayerProgression.SkillType.DoubleJump),
            combo2Unlocked = playerProgression.HasSkill(PlayerProgression.SkillType.Combo2),
            combo3Unlocked = playerProgression.HasSkill(PlayerProgression.SkillType.Combo3),
            enchantedStrikeUnlocked = playerProgression.HasSkill(PlayerProgression.SkillType.EnchantedStrike),
            chargeAttackUnlocked = playerProgression.HasSkill(PlayerProgression.SkillType.ChargeAttack),
            swordWaveUnlocked = playerProgression.HasSkill(PlayerProgression.SkillType.SwordWave),
            ultimateUnlocked = playerProgression.HasSkill(PlayerProgression.SkillType.Ultimate),
            inventoryItems = playerInventory != null ? playerInventory.BuildSaveData() : Array.Empty<InventorySaveEntry>(),
            equipmentItems = playerInventory != null ? playerInventory.BuildEquipmentSaveData() : Array.Empty<EquipmentSaveEntry>(),
            quickConsumableItemIds = playerInventory != null ? playerInventory.BuildQuickSlotSaveData() : Array.Empty<string>(),
            questEntries = playerQuestLog != null ? playerQuestLog.BuildSaveData() : Array.Empty<QuestSaveEntry>()
        };
    }

    private static void WriteSaveData(GameSaveData saveData, int saveSlot)
    {
        string savePath = GetSavePath(saveSlot);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            string json = JsonUtility.ToJson(saveData, true);
            File.WriteAllText(savePath, json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to write save data at {savePath}: {exception.Message}");
        }
    }

    private static int ClampSaveSlot(int saveSlot)
    {
        return Mathf.Clamp(saveSlot, 1, MaxSaveSlots);
    }
}
