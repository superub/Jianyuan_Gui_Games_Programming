using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerQuestLog : MonoBehaviour
{
    private const string QuestDefinitionsResourcePath = "QuestDefinitions";

    private readonly Dictionary<string, QuestDefinition> questCatalog = new Dictionary<string, QuestDefinition>();
    private readonly Dictionary<string, QuestRuntimeState> questStates = new Dictionary<string, QuestRuntimeState>();

    private PlayerInventory inventory;
    private PlayerProgression progression;

    public event Action QuestLogChanged;

    public IEnumerable<QuestDefinition> AllQuests => questCatalog.Values;

    public static PlayerQuestLog GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        PlayerQuestLog questLog = owner.GetComponent<PlayerQuestLog>();
        if (questLog == null)
        {
            questLog = owner.AddComponent<PlayerQuestLog>();
        }

        return questLog;
    }

    private void Awake()
    {
        inventory = PlayerInventory.GetOrAdd(gameObject);
        progression = PlayerProgression.GetOrAdd(gameObject);
        LoadQuestCatalog();
        SubscribeEvents();
        RefreshAutoStartedQuests();
        RefreshActiveQuestProgress();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    public QuestDefinition ResolveQuest(string questId)
    {
        if (string.IsNullOrWhiteSpace(questId))
        {
            return null;
        }

        if (questCatalog.Count == 0)
        {
            LoadQuestCatalog();
        }

        return questCatalog.TryGetValue(questId, out QuestDefinition quest) ? quest : null;
    }

    public QuestState GetQuestState(string questId)
    {
        return questStates.TryGetValue(questId, out QuestRuntimeState state)
            ? state.State
            : QuestState.Inactive;
    }

    public bool HasCompletedQuest(string questId)
    {
        return GetQuestState(questId) == QuestState.Completed;
    }

    public bool CanStartQuest(QuestDefinition quest)
    {
        if (quest == null || string.IsNullOrWhiteSpace(quest.questId))
        {
            return false;
        }

        QuestState state = GetQuestState(quest.questId);
        return state == QuestState.Inactive && HasCompletedPrerequisites(quest);
    }

    public bool StartQuest(QuestDefinition quest)
    {
        if (!CanStartQuest(quest))
        {
            return false;
        }

        QuestRuntimeState state = CreateRuntimeState(quest, QuestState.Active);
        questStates[quest.questId] = state;
        RefreshQuestProgress(quest, state);
        NotifyChanged();
        return true;
    }

    public bool CompleteQuest(QuestDefinition quest)
    {
        if (quest == null || !questStates.TryGetValue(quest.questId, out QuestRuntimeState state))
        {
            return false;
        }

        RefreshQuestProgress(quest, state);
        if (state.State != QuestState.ReadyToComplete && state.State != QuestState.Completed)
        {
            return false;
        }

        if (!state.RewardsClaimed)
        {
            GrantRewards(quest);
            state.RewardsClaimed = true;
        }

        state.State = QuestState.Completed;
        RefreshAutoStartedQuests();
        NotifyChanged();
        return true;
    }

    public bool IsReadyToComplete(QuestDefinition quest)
    {
        if (quest == null || !questStates.TryGetValue(quest.questId, out QuestRuntimeState state))
        {
            return false;
        }

        RefreshQuestProgress(quest, state);
        return state.State == QuestState.ReadyToComplete || state.State == QuestState.Completed;
    }

    public string GetObjectiveProgressText(QuestDefinition quest)
    {
        if (quest == null)
        {
            return string.Empty;
        }

        QuestRuntimeState state = GetOrCreateRuntimeState(quest, QuestState.Inactive);
        RefreshQuestProgress(quest, state);

        QuestObjectiveDefinition[] objectives = quest.objectives;
        if (objectives == null || objectives.Length == 0)
        {
            return "No objectives.";
        }

        List<string> lines = new List<string>();
        for (int index = 0; index < objectives.Length; index++)
        {
            QuestObjectiveDefinition objective = objectives[index];
            if (objective == null)
            {
                continue;
            }

            int required = Mathf.Max(1, objective.requiredAmount);
            int current = Mathf.Clamp(state.GetObjectiveProgress(index), 0, required);
            string description = string.IsNullOrWhiteSpace(objective.description)
                ? objective.objectiveType.ToString()
                : objective.description;
            lines.Add($"{description}  {current}/{required}");
        }

        return string.Join("\n", lines);
    }

    public QuestSaveEntry[] BuildSaveData()
    {
        List<QuestSaveEntry> entries = new List<QuestSaveEntry>();
        foreach (KeyValuePair<string, QuestRuntimeState> pair in questStates)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == null || pair.Value.State == QuestState.Inactive)
            {
                continue;
            }

            entries.Add(new QuestSaveEntry
            {
                questId = pair.Key,
                state = pair.Value.State,
                objectiveProgress = pair.Value.BuildProgressCopy(),
                rewardsClaimed = pair.Value.RewardsClaimed
            });
        }

        return entries.ToArray();
    }

    public void ApplySaveData(QuestSaveEntry[] saveEntries)
    {
        LoadQuestCatalog();
        questStates.Clear();

        if (saveEntries != null)
        {
            foreach (QuestSaveEntry saveEntry in saveEntries)
            {
                if (saveEntry == null || string.IsNullOrWhiteSpace(saveEntry.questId))
                {
                    continue;
                }

                QuestDefinition quest = ResolveQuest(saveEntry.questId);
                if (quest == null)
                {
                    continue;
                }

                QuestRuntimeState state = CreateRuntimeState(quest, saveEntry.state);
                state.ApplyProgress(saveEntry.objectiveProgress);
                state.RewardsClaimed = saveEntry.rewardsClaimed;
                questStates[quest.questId] = state;
            }
        }

        RefreshAutoStartedQuests();
        RefreshActiveQuestProgress();
        NotifyChanged();
    }

    private void LoadQuestCatalog()
    {
        QuestDefinition[] quests = Resources.LoadAll<QuestDefinition>(QuestDefinitionsResourcePath);
        foreach (QuestDefinition quest in quests)
        {
            if (quest == null || string.IsNullOrWhiteSpace(quest.questId))
            {
                continue;
            }

            questCatalog[quest.questId] = quest;
        }
    }

    private void SubscribeEvents()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged += HandleInventoryChanged;
        }

        QuestEvents.NpcTalked += HandleNpcTalked;
        QuestEvents.EnemyKilled += HandleEnemyKilled;
        QuestEvents.BossDefeated += HandleBossDefeated;
    }

    private void UnsubscribeEvents()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged -= HandleInventoryChanged;
        }

        QuestEvents.NpcTalked -= HandleNpcTalked;
        QuestEvents.EnemyKilled -= HandleEnemyKilled;
        QuestEvents.BossDefeated -= HandleBossDefeated;
    }

    private void HandleInventoryChanged()
    {
        RefreshActiveQuestProgress();
    }

    private void HandleNpcTalked(string npcId)
    {
        ReportObjectiveProgress(QuestObjectiveType.TalkToNpc, npcId, 1);
    }

    private void HandleEnemyKilled(string enemyId)
    {
        ReportObjectiveProgress(QuestObjectiveType.KillEnemy, enemyId, 1);
    }

    private void HandleBossDefeated(string bossId)
    {
        ReportObjectiveProgress(QuestObjectiveType.DefeatBoss, bossId, 1);
    }

    private void ReportObjectiveProgress(QuestObjectiveType objectiveType, string targetId, int amount)
    {
        if (string.IsNullOrWhiteSpace(targetId) || amount <= 0)
        {
            return;
        }

        bool changed = false;
        foreach (QuestDefinition quest in questCatalog.Values)
        {
            if (quest == null || !questStates.TryGetValue(quest.questId, out QuestRuntimeState state) || state.State != QuestState.Active)
            {
                continue;
            }

            QuestObjectiveDefinition[] objectives = quest.objectives;
            if (objectives == null)
            {
                continue;
            }

            for (int index = 0; index < objectives.Length; index++)
            {
                QuestObjectiveDefinition objective = objectives[index];
                if (objective == null || objective.objectiveType != objectiveType || objective.targetId != targetId)
                {
                    continue;
                }

                int required = Mathf.Max(1, objective.requiredAmount);
                int before = state.GetObjectiveProgress(index);
                state.SetObjectiveProgress(index, Mathf.Min(required, before + amount));
                changed |= before != state.GetObjectiveProgress(index);
            }

            RefreshQuestProgress(quest, state);
        }

        if (changed)
        {
            NotifyChanged();
        }
    }

    private void RefreshAutoStartedQuests()
    {
        foreach (QuestDefinition quest in questCatalog.Values)
        {
            if (quest != null && quest.autoStart && CanStartQuest(quest))
            {
                StartQuest(quest);
            }
        }
    }

    private void RefreshActiveQuestProgress()
    {
        bool changed = false;
        foreach (QuestDefinition quest in questCatalog.Values)
        {
            if (quest == null || !questStates.TryGetValue(quest.questId, out QuestRuntimeState state))
            {
                continue;
            }

            QuestState before = state.State;
            int[] beforeProgress = state.BuildProgressCopy();
            RefreshQuestProgress(quest, state);
            changed |= before != state.State || !HasSameProgress(beforeProgress, state.BuildProgressCopy());
        }

        if (changed)
        {
            NotifyChanged();
        }
    }

    private void RefreshQuestProgress(QuestDefinition quest, QuestRuntimeState state)
    {
        if (quest == null || state == null || state.State == QuestState.Completed || state.State == QuestState.Inactive)
        {
            return;
        }

        QuestObjectiveDefinition[] objectives = quest.objectives;
        if (objectives == null || objectives.Length == 0)
        {
            state.State = QuestState.ReadyToComplete;
            return;
        }

        bool allComplete = true;
        for (int index = 0; index < objectives.Length; index++)
        {
            QuestObjectiveDefinition objective = objectives[index];
            if (objective == null)
            {
                continue;
            }

            if (objective.objectiveType == QuestObjectiveType.CollectItem && inventory != null)
            {
                state.SetObjectiveProgress(index, inventory.GetItemCount(objective.targetId));
            }

            int required = Mathf.Max(1, objective.requiredAmount);
            allComplete &= state.GetObjectiveProgress(index) >= required;
        }

        state.State = allComplete ? QuestState.ReadyToComplete : QuestState.Active;
    }

    private bool HasCompletedPrerequisites(QuestDefinition quest)
    {
        if (quest.prerequisiteQuestIds == null)
        {
            return true;
        }

        foreach (string prerequisiteQuestId in quest.prerequisiteQuestIds)
        {
            if (string.IsNullOrWhiteSpace(prerequisiteQuestId))
            {
                continue;
            }

            if (!HasCompletedQuest(prerequisiteQuestId))
            {
                return false;
            }
        }

        return true;
    }

    private void GrantRewards(QuestDefinition quest)
    {
        if (quest.ashEssenceReward > 0)
        {
            if (progression == null)
            {
                progression = PlayerProgression.GetOrAdd(gameObject);
            }

            progression?.AddAshEssence(quest.ashEssenceReward);
        }

        if (inventory == null)
        {
            inventory = PlayerInventory.GetOrAdd(gameObject);
        }

        if (inventory == null || quest.rewardItems == null)
        {
            return;
        }

        foreach (QuestRewardItem rewardItem in quest.rewardItems)
        {
            if (rewardItem != null && rewardItem.item != null)
            {
                inventory.AddItem(rewardItem.item, Mathf.Max(1, rewardItem.quantity));
            }
        }
    }

    private QuestRuntimeState GetOrCreateRuntimeState(QuestDefinition quest, QuestState defaultState)
    {
        if (questStates.TryGetValue(quest.questId, out QuestRuntimeState state))
        {
            return state;
        }

        state = CreateRuntimeState(quest, defaultState);
        questStates[quest.questId] = state;
        return state;
    }

    private static QuestRuntimeState CreateRuntimeState(QuestDefinition quest, QuestState state)
    {
        int objectiveCount = quest != null && quest.objectives != null ? quest.objectives.Length : 0;
        return new QuestRuntimeState(state, objectiveCount);
    }

    private static bool HasSameProgress(int[] left, int[] right)
    {
        if (left == null || right == null || left.Length != right.Length)
        {
            return false;
        }

        for (int index = 0; index < left.Length; index++)
        {
            if (left[index] != right[index])
            {
                return false;
            }
        }

        return true;
    }

    private void NotifyChanged()
    {
        QuestLogChanged?.Invoke();
    }

    private class QuestRuntimeState
    {
        private readonly int[] objectiveProgress;

        public QuestState State;
        public bool RewardsClaimed;

        public QuestRuntimeState(QuestState state, int objectiveCount)
        {
            State = state;
            objectiveProgress = new int[Mathf.Max(0, objectiveCount)];
        }

        public int GetObjectiveProgress(int objectiveIndex)
        {
            return objectiveIndex >= 0 && objectiveIndex < objectiveProgress.Length
                ? objectiveProgress[objectiveIndex]
                : 0;
        }

        public void SetObjectiveProgress(int objectiveIndex, int value)
        {
            if (objectiveIndex < 0 || objectiveIndex >= objectiveProgress.Length)
            {
                return;
            }

            objectiveProgress[objectiveIndex] = Mathf.Max(0, value);
        }

        public void ApplyProgress(int[] savedProgress)
        {
            if (savedProgress == null)
            {
                return;
            }

            int count = Mathf.Min(objectiveProgress.Length, savedProgress.Length);
            for (int index = 0; index < count; index++)
            {
                objectiveProgress[index] = Mathf.Max(0, savedProgress[index]);
            }
        }

        public int[] BuildProgressCopy()
        {
            int[] progress = new int[objectiveProgress.Length];
            Array.Copy(objectiveProgress, progress, objectiveProgress.Length);
            return progress;
        }
    }
}
