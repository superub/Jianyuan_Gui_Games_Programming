using UnityEngine;
using UnityEngine.UI;

public class SolarSystemInteractionController : MonoBehaviour
{
    public static SolarSystemInteractionController Instance { get; private set; }

    [Header("References")]
    public Camera targetCamera;
    public GameObject infoPanel;
    public Text titleText;
    public Text descriptionText;
    public Button backButton;
    public Button exitButton;
    public AudioSource uiAudioSource;
    public AudioSource ambientAudioSource;

    [Header("Smoothing")]
    public float pivotSmoothTime = 0.22f;
    public float moveSmoothTime = 0.22f;
    public float fieldOfViewLerpSpeed = 4f;

    [Header("Manual Controls")]
    public float rotationSpeed = 3.5f;
    public float zoomSpeed = 9f;
    public float minPitch = -20f;
    public float maxPitch = 80f;
    public float minDistance = 4f;
    public float maxDistance = 120f;

    [Header("Field Of View")]
    public float focusedFieldOfView = 40f;
    public float defaultFieldOfView = 60f;
    public float uiVolume = 0.7f;
    public float ambientVolume = 0.18f;

    private CelestialBodyInteractable currentBody;
    private Vector3 overviewPivot = Vector3.zero;

    private Vector3 currentPivot;
    private Vector3 targetPivot;
    private Vector3 pivotVelocity;
    private Vector3 moveVelocity;

    private float currentYaw;
    private float currentPitch;
    private float currentDistance;

    private float targetYaw;
    private float targetPitch;
    private float targetDistance;
    private float targetFieldOfView;
    private AudioClip focusClip;
    private AudioClip backClip;
    private AudioClip ambientClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null)
        {
            InitializeOverviewFromCamera();
            targetFieldOfView = targetCamera.fieldOfView;
        }

        SetupAudio();

        if (backButton != null)
        {
            backButton.onClick.AddListener(ReturnToOverview);
        }

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(ExitApplication);
        }

        SetInfoVisible(false);
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ExitApplication();
            return;
        }

        HandleManualInput();
        UpdateTargetPivot();
        UpdateCameraTransform();
    }

    public void FocusBody(CelestialBodyInteractable body)
    {
        if (body == null || targetCamera == null)
        {
            return;
        }

        currentBody = body;
        body.PlaySelectionFeedback();

        float scaleMultiplier = Mathf.Max(1f, GetLargestScale(body.transform));
        Vector3 offset = body.FocusOffset * scaleMultiplier;
        Vector3 desiredPosition = body.transform.position + offset;

        targetPivot = body.transform.position;
        targetDistance = Mathf.Clamp(offset.magnitude, minDistance, maxDistance);
        SetOrbitAnglesFromPosition(desiredPosition, targetPivot);
        targetFieldOfView = focusedFieldOfView;

        if (titleText != null)
        {
            titleText.text = body.DisplayName;
        }

        if (descriptionText != null)
        {
            descriptionText.text = body.Description;
        }

        PlayUiClip(focusClip, uiVolume);
        SetInfoVisible(true);
    }

    public void ReturnToOverview()
    {
        currentBody = null;
        targetPivot = overviewPivot;
        targetFieldOfView = defaultFieldOfView;
        PlayUiClip(backClip, uiVolume * 0.82f);
        SetInfoVisible(false);
    }

    private void HandleManualInput()
    {
        if (Input.GetMouseButton(1))
        {
            targetYaw += Input.GetAxis("Mouse X") * rotationSpeed * 50f * Time.deltaTime;
            targetPitch -= Input.GetAxis("Mouse Y") * rotationSpeed * 50f * Time.deltaTime;
            targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
        }

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.001f)
        {
            targetDistance -= scroll * zoomSpeed;
            targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
        }
    }

    private void UpdateTargetPivot()
    {
        if (currentBody == null)
        {
            targetPivot = overviewPivot;
            return;
        }

        targetPivot = currentBody.transform.position;
    }

    private void UpdateCameraTransform()
    {
        currentPivot = Vector3.SmoothDamp(currentPivot, targetPivot, ref pivotVelocity, pivotSmoothTime);
        currentYaw = Mathf.LerpAngle(currentYaw, targetYaw, 6f * Time.deltaTime);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, 6f * Time.deltaTime);
        currentDistance = Mathf.Lerp(currentDistance, targetDistance, 5f * Time.deltaTime);

        Quaternion rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 desiredPosition = currentPivot - (rotation * Vector3.forward * currentDistance);

        targetCamera.transform.position = Vector3.SmoothDamp(
            targetCamera.transform.position,
            desiredPosition,
            ref moveVelocity,
            moveSmoothTime);
        targetCamera.transform.rotation = Quaternion.Slerp(
            targetCamera.transform.rotation,
            rotation,
            7f * Time.deltaTime);
        targetCamera.fieldOfView = Mathf.Lerp(
            targetCamera.fieldOfView,
            targetFieldOfView,
            fieldOfViewLerpSpeed * Time.deltaTime);
    }

    private void InitializeOverviewFromCamera()
    {
        overviewPivot = Vector3.zero;
        targetPivot = overviewPivot;
        currentPivot = overviewPivot;

        Vector3 offset = targetCamera.transform.position - overviewPivot;
        float distance = offset.magnitude;

        currentDistance = distance;
        targetDistance = distance;

        Vector3 euler = targetCamera.transform.rotation.eulerAngles;
        currentYaw = euler.y;
        targetYaw = currentYaw;

        currentPitch = NormalizeAngle(euler.x);
        targetPitch = currentPitch;

        defaultFieldOfView = targetCamera.fieldOfView;
    }

    private void SetOrbitAnglesFromPosition(Vector3 cameraPosition, Vector3 pivot)
    {
        Vector3 direction = (cameraPosition - pivot).normalized;
        Quaternion rotation = Quaternion.LookRotation(-direction, Vector3.up);
        Vector3 euler = rotation.eulerAngles;

        targetYaw = euler.y;
        targetPitch = Mathf.Clamp(NormalizeAngle(euler.x), minPitch, maxPitch);
    }

    private void SetInfoVisible(bool visible)
    {
        if (infoPanel != null)
        {
            infoPanel.SetActive(visible);
        }

        if (backButton != null)
        {
            backButton.gameObject.SetActive(visible);
        }
    }

    private void SetupAudio()
    {
        focusClip = ProceduralSpaceAudio.CreateFocusClip();
        backClip = ProceduralSpaceAudio.CreateBackClip();
        ambientClip = ProceduralSpaceAudio.CreateAmbientClip();

        if (uiAudioSource == null)
        {
            uiAudioSource = gameObject.AddComponent<AudioSource>();
        }

        uiAudioSource.playOnAwake = false;
        uiAudioSource.loop = false;
        uiAudioSource.spatialBlend = 0f;

        if (ambientAudioSource == null)
        {
            ambientAudioSource = gameObject.AddComponent<AudioSource>();
        }

        ambientAudioSource.playOnAwake = false;
        ambientAudioSource.loop = true;
        ambientAudioSource.spatialBlend = 0f;
        ambientAudioSource.volume = ambientVolume;
        ambientAudioSource.clip = ambientClip;

        if (!ambientAudioSource.isPlaying)
        {
            ambientAudioSource.Play();
        }
    }

    private void PlayUiClip(AudioClip clip, float volume)
    {
        if (uiAudioSource == null || clip == null)
        {
            return;
        }

        uiAudioSource.PlayOneShot(clip, volume);
    }

    public void ExitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static float GetLargestScale(Transform target)
    {
        Vector3 scale = target.lossyScale;
        return Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
    }

    private static float NormalizeAngle(float angle)
    {
        while (angle > 180f)
        {
            angle -= 360f;
        }

        while (angle < -180f)
        {
            angle += 360f;
        }

        return angle;
    }
}
