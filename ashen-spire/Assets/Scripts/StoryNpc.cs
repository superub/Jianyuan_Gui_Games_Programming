using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class StoryNpc : MonoBehaviour
{
    [Header("Identity")]
    public string npcName = "NPC";
    public string role = "Villager";

    [Header("Dialogue")]
    [TextArea(2, 4)]
    public string[] dialogueLines;
    public KeyCode interactKey = KeyCode.E;
    public float interactionRadius = 1.8f;
    public string interactionVerb = "Talk";

    [Header("Visual")]
    public Vector3 labelWorldOffset = new Vector3(0f, 1.35f, 0f);
    public Vector2 dialogueBoxSize = new Vector2(640f, 150f);
    public bool facePlayer = true;

    [Header("Debug")]
    public bool alwaysShowDebugGizmos = true;
    public Color interactionGizmoColor = new Color(0.45f, 0.9f, 1f, 0.95f);

    private static StoryNpc activeNpc;

    private Transform player;
    private int currentLineIndex = -1;
    private GUIStyle nameStyle;
    private GUIStyle promptStyle;
    private GUIStyle dialogueStyle;

    public bool IsTalking => activeNpc == this && currentLineIndex >= 0;

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        if (player == null)
        {
            FindPlayer();
            return;
        }

        bool isInRange = IsPlayerInRange();

        if (!isInRange && IsTalking)
        {
            CloseDialogue();
            return;
        }

        if (!isInRange)
        {
            return;
        }

        if (facePlayer)
        {
            FacePlayer();
        }

        if (!Input.GetKeyDown(interactKey))
        {
            return;
        }

        if (activeNpc != null && activeNpc != this)
        {
            activeNpc.CloseDialogue();
        }

        if (!IsTalking)
        {
            OpenDialogue();
            return;
        }

        AdvanceDialogue();
    }

    private void OnGUI()
    {
        if (Camera.main == null || player == null)
        {
            return;
        }

        EnsureStyles();

        Vector3 screenWorldPosition = transform.position + labelWorldOffset;
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(screenWorldPosition);

        if (screenPosition.z > 0f)
        {
            Rect nameRect = new Rect(screenPosition.x - 90f, Screen.height - screenPosition.y - 34f, 180f, 26f);
            GUI.Label(nameRect, npcName, nameStyle);

            if (IsPlayerInRange() && !IsTalking)
            {
                Rect promptRect = new Rect(screenPosition.x - 80f, Screen.height - screenPosition.y - 10f, 160f, 24f);
                GUI.Label(promptRect, $"[{interactKey}] {interactionVerb}", promptStyle);
            }
        }

        if (!IsTalking || dialogueLines == null || dialogueLines.Length == 0)
        {
            return;
        }

        float width = dialogueBoxSize.x;
        float height = dialogueBoxSize.y;
        Rect boxRect = new Rect((Screen.width - width) * 0.5f, Screen.height - height - 32f, width, height);
        GUI.Box(boxRect, string.Empty);

        Rect titleRect = new Rect(boxRect.x + 16f, boxRect.y + 12f, boxRect.width - 32f, 24f);
        Rect bodyRect = new Rect(boxRect.x + 16f, boxRect.y + 42f, boxRect.width - 32f, boxRect.height - 72f);
        Rect hintRect = new Rect(boxRect.x + 16f, boxRect.yMax - 28f, boxRect.width - 32f, 18f);

        GUI.Label(titleRect, $"{npcName} - {role}", nameStyle);
        GUI.Label(bodyRect, dialogueLines[currentLineIndex], dialogueStyle);
        GUI.Label(hintRect, $"Press {interactKey} to continue", promptStyle);
    }

    private void OpenDialogue()
    {
        if (dialogueLines == null || dialogueLines.Length == 0)
        {
            return;
        }

        activeNpc = this;
        currentLineIndex = 0;
    }

    private void AdvanceDialogue()
    {
        currentLineIndex++;
        if (dialogueLines == null || currentLineIndex >= dialogueLines.Length)
        {
            CloseDialogue();
        }
    }

    public void CloseDialogue()
    {
        if (activeNpc == this)
        {
            activeNpc = null;
        }

        currentLineIndex = -1;
    }

    private bool IsPlayerInRange()
    {
        if (player == null)
        {
            return false;
        }

        return Vector2.Distance(transform.position, player.position) <= interactionRadius;
    }

    private void FindPlayer()
    {
        PlayerMovement playerMovement = FindObjectOfType<PlayerMovement>();
        player = playerMovement != null ? playerMovement.transform : null;
    }

    private void FacePlayer()
    {
        if (player == null)
        {
            return;
        }

        Vector3 scale = transform.localScale;
        if (player.position.x < transform.position.x)
        {
            scale.x = -Mathf.Abs(scale.x);
        }
        else
        {
            scale.x = Mathf.Abs(scale.x);
        }

        transform.localScale = scale;
    }

    private void EnsureStyles()
    {
        if (nameStyle == null)
        {
            nameStyle = new GUIStyle(GUI.skin.label);
            nameStyle.alignment = TextAnchor.MiddleCenter;
            nameStyle.fontStyle = FontStyle.Bold;
            nameStyle.normal.textColor = Color.white;
        }

        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.label);
            promptStyle.alignment = TextAnchor.MiddleCenter;
            promptStyle.normal.textColor = new Color(0.92f, 0.92f, 0.78f);
        }

        if (dialogueStyle == null)
        {
            dialogueStyle = new GUIStyle(GUI.skin.label);
            dialogueStyle.wordWrap = true;
            dialogueStyle.fontSize = 16;
            dialogueStyle.normal.textColor = Color.white;
        }
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowDebugGizmos)
        {
            return;
        }

        Gizmos.color = interactionGizmoColor;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }

    private void OnDisable()
    {
        if (activeNpc == this)
        {
            activeNpc = null;
        }
    }
}
