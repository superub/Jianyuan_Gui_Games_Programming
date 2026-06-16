using System;
using UnityEngine;

public enum QuestObjectiveType
{
    TalkToNpc,
    KillEnemy,
    CollectItem,
    DefeatBoss
}

public enum QuestState
{
    Inactive,
    Active,
    ReadyToComplete,
    Completed
}

[Serializable]
public class QuestObjectiveDefinition
{
    public QuestObjectiveType objectiveType = QuestObjectiveType.TalkToNpc;
    public string targetId;
    public string description;
    public int requiredAmount = 1;
}

[Serializable]
public class QuestRewardItem
{
    public ItemDefinition item;
    public int quantity = 1;
}

[CreateAssetMenu(fileName = "NewQuest", menuName = "Ashen Spire/Quests/Quest Definition")]
public class QuestDefinition : ScriptableObject
{
    [Header("Identity")]
    public string questId = "new_quest";
    public string title = "New Quest";
    [TextArea(2, 5)] public string summary;

    [Header("Flow")]
    public bool autoStart;
    public string[] prerequisiteQuestIds;
    public QuestObjectiveDefinition[] objectives;

    [Header("Rewards")]
    public int ashEssenceReward;
    public QuestRewardItem[] rewardItems;

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(questId))
        {
            questId = name;
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            title = name;
        }

        if (objectives == null)
        {
            return;
        }

        foreach (QuestObjectiveDefinition objective in objectives)
        {
            if (objective != null)
            {
                objective.requiredAmount = Mathf.Max(1, objective.requiredAmount);
            }
        }

        if (rewardItems == null)
        {
            return;
        }

        foreach (QuestRewardItem rewardItem in rewardItems)
        {
            if (rewardItem != null)
            {
                rewardItem.quantity = Mathf.Max(1, rewardItem.quantity);
            }
        }
    }
}
