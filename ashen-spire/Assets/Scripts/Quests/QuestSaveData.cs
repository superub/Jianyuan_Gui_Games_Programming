using System;

[Serializable]
public class QuestSaveEntry
{
    public string questId;
    public QuestState state;
    public int[] objectiveProgress;
    public bool rewardsClaimed;
}
