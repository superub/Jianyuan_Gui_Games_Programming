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
    public float dialogueUiScale = 1.6f;
    public bool facePlayer = true;
    public bool spriteFacesRight = false;
    public bool deferToAttachedServices = true;

    [Header("Debug")]
    public bool alwaysShowDebugGizmos = true;
    public Color interactionGizmoColor = new Color(0.45f, 0.9f, 1f, 0.95f);

    private static StoryNpc activeNpc;

    private Transform player;
    private int currentLineIndex = -1;
    private GUIStyle nameStyle;
    private GUIStyle promptStyle;
    private GUIStyle dialogueStyle;
    private float activeUiScale = 1f;
    private float styleUiScale = -1f;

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

        if (deferToAttachedServices && HasAttachedService())
        {
            if (IsTalking)
            {
                CloseDialogue();
            }

            if (isInRange && facePlayer)
            {
                FacePlayer();
            }

            return;
        }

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

        activeUiScale = GetEffectiveUiScale();
        EnsureStyles();

        Vector3 screenWorldPosition = transform.position + labelWorldOffset;
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(screenWorldPosition);

        if (screenPosition.z > 0f)
        {
            Rect nameRect = new Rect(screenPosition.x - S(100f), Screen.height - screenPosition.y - S(42f), S(200f), S(30f));
            GUI.Label(nameRect, npcName, nameStyle);

            if (IsPlayerInRange() && !IsTalking && (!deferToAttachedServices || !HasAttachedService()))
            {
                Rect promptRect = new Rect(screenPosition.x - S(100f), Screen.height - screenPosition.y - S(10f), S(200f), S(28f));
                GUI.Label(promptRect, $"[{interactKey}] {interactionVerb}", promptStyle);
            }
        }

        if (!IsTalking || dialogueLines == null || dialogueLines.Length == 0)
        {
            return;
        }

        float width = Mathf.Min(dialogueBoxSize.x * activeUiScale, Screen.width - 64f);
        float height = Mathf.Min(dialogueBoxSize.y * activeUiScale, Screen.height - 96f);
        Rect boxRect = new Rect((Screen.width - width) * 0.5f, Screen.height - height - S(32f), width, height);
        GUI.Box(boxRect, string.Empty);

        Rect titleRect = new Rect(boxRect.x + S(16f), boxRect.y + S(12f), boxRect.width - S(32f), S(30f));
        Rect bodyRect = new Rect(boxRect.x + S(16f), boxRect.y + S(52f), boxRect.width - S(32f), boxRect.height - S(104f));
        Rect hintRect = new Rect(boxRect.x + S(16f), boxRect.yMax - S(34f), boxRect.width - S(32f), S(22f));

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

    private bool HasAttachedService()
    {
        MonoBehaviour[] behaviours = GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour != null && behaviour != this && behaviour is IPlayerInteractable)
            {
                return true;
            }
        }

        return false;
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

        float deltaX = player.position.x - transform.position.x;
        if (Mathf.Abs(deltaX) < 0.02f)
        {
            return;
        }

        bool playerIsOnRight = deltaX > 0f;
        float facingScaleSign = playerIsOnRight == spriteFacesRight ? 1f : -1f;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * facingScaleSign;
        transform.localScale = scale;
    }

    private void EnsureStyles()
    {
        if (nameStyle == null || !Mathf.Approximately(styleUiScale, activeUiScale))
        {
            styleUiScale = activeUiScale;
            nameStyle = new GUIStyle(GUI.skin.label);
            nameStyle.alignment = TextAnchor.MiddleCenter;
            nameStyle.fontStyle = FontStyle.Bold;
            nameStyle.fontSize = Mathf.RoundToInt(14 * activeUiScale);
            nameStyle.normal.textColor = Color.white;

            promptStyle = new GUIStyle(GUI.skin.label);
            promptStyle.alignment = TextAnchor.MiddleCenter;
            promptStyle.fontSize = Mathf.RoundToInt(12 * activeUiScale);
            promptStyle.normal.textColor = new Color(0.92f, 0.92f, 0.78f);

            dialogueStyle = new GUIStyle(GUI.skin.label);
            dialogueStyle.wordWrap = true;
            dialogueStyle.fontSize = Mathf.RoundToInt(16 * activeUiScale);
            dialogueStyle.normal.textColor = Color.white;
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
