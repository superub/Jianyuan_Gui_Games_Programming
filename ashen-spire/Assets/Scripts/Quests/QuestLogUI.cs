using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class QuestLogUI : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.Q;
    public Vector2 panelSize = new Vector2(560f, 440f);

    private PlayerQuestLog questLog;
    private bool isOpen;
    private Vector2 scrollPosition;
    private GUIStyle titleStyle;
    private GUIStyle questTitleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle stateStyle;

    public static QuestLogUI GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        QuestLogUI ui = owner.GetComponent<QuestLogUI>();
        if (ui == null)
        {
            ui = owner.AddComponent<QuestLogUI>();
        }

        return ui;
    }

    private void Awake()
    {
        questLog = PlayerQuestLog.GetOrAdd(gameObject);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            isOpen = !isOpen;
        }

        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            isOpen = false;
        }
    }

    private void OnGUI()
    {
        if (!isOpen)
        {
            return;
        }

        EnsureStyles();

        Rect panel = new Rect((Screen.width - panelSize.x) * 0.5f, (Screen.height - panelSize.y) * 0.5f, panelSize.x, panelSize.y);
        GUI.Box(panel, string.Empty);
        GUI.Label(new Rect(panel.x + 22f, panel.y + 16f, panel.width - 44f, 28f), "Quest Log", titleStyle);

        Rect contentRect = new Rect(panel.x + 22f, panel.y + 56f, panel.width - 44f, panel.height - 96f);
        List<QuestDefinition> visibleQuests = GetVisibleQuests();
        float contentHeight = Mathf.Max(contentRect.height, visibleQuests.Count * 132f);
        scrollPosition = GUI.BeginScrollView(contentRect, scrollPosition, new Rect(0f, 0f, contentRect.width - 18f, contentHeight));

        float y = 0f;
        foreach (QuestDefinition quest in visibleQuests)
        {
            DrawQuestCard(new Rect(0f, y, contentRect.width - 24f, 120f), quest);
            y += 132f;
        }

        if (visibleQuests.Count == 0)
        {
            GUI.Label(new Rect(8f, 8f, contentRect.width - 24f, 32f), "No active quests yet.", bodyStyle);
        }

        GUI.EndScrollView();

        if (GUI.Button(new Rect(panel.xMax - 94f, panel.yMax - 34f, 72f, 24f), "Close"))
        {
            isOpen = false;
        }
    }

    private List<QuestDefinition> GetVisibleQuests()
    {
        if (questLog == null)
        {
            questLog = PlayerQuestLog.GetOrAdd(gameObject);
        }

        List<QuestDefinition> quests = new List<QuestDefinition>();
        if (questLog == null)
        {
            return quests;
        }

        foreach (QuestDefinition quest in questLog.AllQuests)
        {
            QuestState state = questLog.GetQuestState(quest.questId);
            if (state == QuestState.Active || state == QuestState.ReadyToComplete || state == QuestState.Completed)
            {
                quests.Add(quest);
            }
        }

        return quests;
    }

    private void DrawQuestCard(Rect rect, QuestDefinition quest)
    {
        QuestState state = questLog.GetQuestState(quest.questId);
        GUI.Box(rect, string.Empty);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f), quest.title, questTitleStyle);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 34f, rect.width - 24f, 20f), StateLabel(state), stateStyle);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 58f, rect.width - 24f, 52f), questLog.GetObjectiveProgressText(quest), bodyStyle);
    }

    private static string StateLabel(QuestState state)
    {
        return state switch
        {
            QuestState.Active => "In Progress",
            QuestState.ReadyToComplete => "Return to NPC",
            QuestState.Completed => "Completed",
            _ => state.ToString()
        };
    }

    private void EnsureStyles()
    {
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 22
            };
            titleStyle.normal.textColor = new Color(1f, 0.86f, 0.58f);
        }

        if (questTitleStyle == null)
        {
            questTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 16
            };
            questTitleStyle.normal.textColor = Color.white;
        }

        if (bodyStyle == null)
        {
            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                fontSize = 13
            };
            bodyStyle.normal.textColor = new Color(0.9f, 0.88f, 0.8f);
        }

        if (stateStyle == null)
        {
            stateStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12
            };
            stateStyle.normal.textColor = new Color(0.58f, 0.92f, 1f);
        }
    }
}
