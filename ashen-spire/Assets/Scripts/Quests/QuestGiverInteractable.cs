using UnityEngine;

[DisallowMultipleComponent]
public class QuestGiverInteractable : MonoBehaviour, IPlayerInteractable
{
    [Header("Identity")]
    public string npcId = "npc";
    public string npcName = "NPC";

    [Header("Quest")]
    public QuestDefinition quest;
    public string questId;
    public QuestDefinition[] quests;
    public string[] questIds;
    public bool completeWhenReady = true;

    [Header("Dialogue")]
    [TextArea(2, 4)] public string[] unavailableLines;
    [TextArea(2, 4)] public string[] startLines;
    [TextArea(2, 4)] public string[] progressLines;
    [TextArea(2, 4)] public string[] readyLines;
    [TextArea(2, 4)] public string[] completedLines;
    [TextArea(2, 4)] public string[] fallbackLines;

    [Header("UI")]
    public Vector2 dialogueBoxSize = new Vector2(680f, 190f);
    public float dialogueUiScale = 1.6f;
    public bool showObjectiveText = true;

    private static QuestGiverInteractable activeDialogue;

    private PlayerQuestLog questLog;
    private QuestDefinition activeQuest;
    private string[] activeLines;
    private int activeLineIndex = -1;
    private string activeObjectiveText;
    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle hintStyle;
    private float activeUiScale = 1f;
    private float styleUiScale = -1f;

    public string InteractionPrompt => GetPrompt();
    private bool IsOpen => activeDialogue == this && activeLineIndex >= 0;

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.E))
        {
            AdvanceDialogue();
        }

        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseDialogue();
        }
    }

    private void OnGUI()
    {
        if (!IsOpen)
        {
            return;
        }

        activeUiScale = GetEffectiveUiScale();
        EnsureStyles();

        float width = Mathf.Min(dialogueBoxSize.x * activeUiScale, Screen.width - 64f);
        float height = Mathf.Min(dialogueBoxSize.y * activeUiScale, Screen.height - 96f);
        Rect boxRect = new Rect((Screen.width - width) * 0.5f, Screen.height - height - S(32f), width, height);
        GUI.Box(boxRect, string.Empty);

        Rect titleRect = new Rect(boxRect.x + S(18f), boxRect.y + S(12f), boxRect.width - S(36f), S(30f));
        Rect bodyRect = new Rect(boxRect.x + S(18f), boxRect.y + S(52f), boxRect.width - S(36f), boxRect.height - S(104f));
        Rect hintRect = new Rect(boxRect.x + S(18f), boxRect.yMax - S(34f), boxRect.width - S(36f), S(22f));

        string title = activeQuest != null ? $"{npcName} - {activeQuest.title}" : npcName;
        GUI.Label(titleRect, title, titleStyle);

        string line = activeLines != null && activeLineIndex >= 0 && activeLineIndex < activeLines.Length
            ? activeLines[activeLineIndex]
            : string.Empty;
        if (showObjectiveText && !string.IsNullOrWhiteSpace(activeObjectiveText))
        {
            line = $"{line}\n\n{activeObjectiveText}";
        }

        GUI.Label(bodyRect, line, bodyStyle);
        GUI.Label(hintRect, "Press E to continue / Esc to close", hintStyle);
    }

    public bool CanInteract(PlayerInventory inventory)
    {
        if (inventory == null)
        {
            return false;
        }

        PlayerQuestLog playerQuestLog = PlayerQuestLog.GetOrAdd(inventory.gameObject);
        if (playerQuestLog == null)
        {
            return false;
        }

        PlayerQuestLog previousQuestLog = questLog;
        questLog = playerQuestLog;
        QuestDefinition candidate = ResolveQuest();
        questLog = previousQuestLog;

        if (candidate == null)
        {
            return fallbackLines != null && fallbackLines.Length > 0;
        }

        QuestState state = playerQuestLog.GetQuestState(candidate.questId);
        return state == QuestState.Active
            || state == QuestState.ReadyToComplete
            || (state == QuestState.Inactive && playerQuestLog.CanStartQuest(candidate));
    }

    public void Interact(PlayerInventory inventory)
    {
        if (inventory == null)
        {
            return;
        }

        questLog = PlayerQuestLog.GetOrAdd(inventory.gameObject);
        QuestEvents.ReportNpcTalked(npcId);
        activeQuest = ResolveQuest();

        if (activeDialogue != null && activeDialogue != this)
        {
            activeDialogue.CloseDialogue();
        }

        if (activeQuest == null)
        {
            OpenDialogue(GetFallbackLines(), null);
            return;
        }

        QuestState state = questLog.GetQuestState(activeQuest.questId);
        if (state == QuestState.Completed)
        {
            OpenDialogue(GetLinesOrDefault(completedLines, $"Quest already completed: {activeQuest.title}"), null);
            return;
        }

        if (state == QuestState.Inactive)
        {
            if (!questLog.CanStartQuest(activeQuest))
            {
                OpenDialogue(GetLinesOrDefault(unavailableLines, "Not yet. Finish your other duties first, then come back to me."), null);
                return;
            }

            questLog.StartQuest(activeQuest);
            QuestEvents.ReportNpcTalked(npcId);
            bool completedImmediately = questLog.IsReadyToComplete(activeQuest) && completeWhenReady;
            if (completedImmediately)
            {
                questLog.CompleteQuest(activeQuest);
            }

            activeObjectiveText = completedImmediately ? null : questLog.GetObjectiveProgressText(activeQuest);
            OpenDialogue(GetLinesOrDefault(startLines, $"New Quest: {activeQuest.title}"), activeObjectiveText);
            return;
        }

        if (questLog.IsReadyToComplete(activeQuest))
        {
            if (completeWhenReady)
            {
                questLog.CompleteQuest(activeQuest);
                OpenDialogue(GetLinesOrDefault(readyLines, $"Quest Complete: {activeQuest.title}"), null);
            }
            else
            {
                OpenDialogue(GetLinesOrDefault(readyLines, "The objective is complete. Come back when you are ready to claim the reward."), null);
            }

            return;
        }

        activeObjectiveText = questLog.GetObjectiveProgressText(activeQuest);
        OpenDialogue(GetLinesOrDefault(progressLines, "Almost there. Keep working toward the objective."), activeObjectiveText);
    }

    public void CloseDialogue()
    {
        if (activeDialogue == this)
        {
            activeDialogue = null;
        }

        activeLines = null;
        activeLineIndex = -1;
        activeObjectiveText = null;
    }

    private void OpenDialogue(string[] lines, string objectiveText)
    {
        activeDialogue = this;
        activeLines = lines;
        activeObjectiveText = objectiveText;
        activeLineIndex = 0;
    }

    private void AdvanceDialogue()
    {
        activeLineIndex++;
        if (activeLines == null || activeLineIndex >= activeLines.Length)
        {
            CloseDialogue();
        }
    }

    private QuestDefinition ResolveQuest()
    {
        if (questLog == null)
        {
            return quest;
        }

        ListQuestBuffer buffer = BuildQuestBuffer();
        QuestDefinition fallback = null;

        foreach (QuestDefinition candidate in buffer.Quests)
        {
            if (candidate == null)
            {
                continue;
            }

            QuestState state = questLog.GetQuestState(candidate.questId);
            if (state == QuestState.Active || state == QuestState.ReadyToComplete)
            {
                return candidate;
            }

            if (state == QuestState.Inactive && questLog.CanStartQuest(candidate))
            {
                return candidate;
            }

            if (fallback == null)
            {
                fallback = candidate;
            }
        }

        return fallback;
    }

    private string GetPrompt()
    {
        PlayerQuestLog playerQuestLog = questLog;
        if (playerQuestLog == null)
        {
            PlayerHealth playerHealth = FindObjectOfType<PlayerHealth>();
            playerQuestLog = playerHealth != null ? PlayerQuestLog.GetOrAdd(playerHealth.gameObject) : null;
        }

        QuestDefinition resolvedQuest = playerQuestLog != null ? ResolvePromptQuest(playerQuestLog) : quest;
        return resolvedQuest != null ? $"Talk: {resolvedQuest.title}" : $"Talk: {npcName}";
    }

    private QuestDefinition ResolvePromptQuest(PlayerQuestLog playerQuestLog)
    {
        QuestDefinition previousQuest = activeQuest;
        PlayerQuestLog previousQuestLog = questLog;
        questLog = playerQuestLog;
        QuestDefinition resolvedQuest = ResolveQuest();
        questLog = previousQuestLog;
        activeQuest = previousQuest;
        return resolvedQuest;
    }

    private ListQuestBuffer BuildQuestBuffer()
    {
        ListQuestBuffer buffer = new ListQuestBuffer();
        buffer.Add(quest);

        if (!string.IsNullOrWhiteSpace(questId))
        {
            buffer.Add(questLog.ResolveQuest(questId));
        }

        if (quests != null)
        {
            foreach (QuestDefinition entry in quests)
            {
                buffer.Add(entry);
            }
        }

        if (questIds != null)
        {
            foreach (string entryId in questIds)
            {
                buffer.Add(questLog.ResolveQuest(entryId));
            }
        }

        return buffer;
    }

    private string[] GetFallbackLines()
    {
        return GetLinesOrDefault(fallbackLines, "No quest has been configured here yet.");
    }

    private static string[] GetLinesOrDefault(string[] lines, string fallback)
    {
        return lines != null && lines.Length > 0 ? lines : new[] { fallback };
    }

    private void EnsureStyles()
    {
        if (titleStyle == null || !Mathf.Approximately(styleUiScale, activeUiScale))
        {
            styleUiScale = activeUiScale;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = Mathf.RoundToInt(17 * activeUiScale)
            };
            titleStyle.normal.textColor = new Color(1f, 0.88f, 0.66f);

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                fontSize = Mathf.RoundToInt(15 * activeUiScale)
            };
            bodyStyle.normal.textColor = Color.white;

            hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(12 * activeUiScale)
            };
            hintStyle.normal.textColor = new Color(0.84f, 0.82f, 0.72f);
        }
    }

    private float GetEffectiveUiScale()
    {
        float desiredScale = Mathf.Max(1f, dialogueUiScale);
        float maxWidthScale = (Screen.width - 64f) / Mathf.Max(1f, dialogueBoxSize.x);
        float maxHeightScale = (Screen.height - 96f) / Mathf.Max(1f, dialogueBoxSize.y);
        return Mathf.Max(1f, Mathf.Min(desiredScale, maxWidthScale, maxHeightScale));
    }

    private float S(float value)
    {
        return value * activeUiScale;
    }

    private void OnDisable()
    {
        if (activeDialogue == this)
        {
            activeDialogue = null;
        }
    }

    private class ListQuestBuffer
    {
        public readonly System.Collections.Generic.List<QuestDefinition> Quests = new System.Collections.Generic.List<QuestDefinition>();

        public void Add(QuestDefinition quest)
        {
            if (quest == null || Quests.Contains(quest))
            {
                return;
            }

            Quests.Add(quest);
        }
    }
}
