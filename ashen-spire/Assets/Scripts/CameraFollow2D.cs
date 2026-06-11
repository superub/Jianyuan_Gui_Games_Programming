using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public Vector3 followOffset = new Vector3(0f, 0.2f, -10f);
    public float followSpeed = 6f;
    public bool snapOnStart = true;
    public CameraRoom2D currentRoom;
    public float roomTransitionDuration = 0.45f;

    private Camera targetCamera;
    private bool isRoomTransitioning;
    private Vector3 transitionStartPosition;
    private Vector3 transitionEndPosition;
    private float transitionElapsed;

    public CameraRoom2D CurrentRoom => currentRoom;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void Start()
    {
        if (target != null && snapOnStart)
        {
            Vector3 snappedPosition = GetDesiredCameraPosition();
            transform.position = currentRoom != null ? ClampToCurrentRoom(snappedPosition) : snappedPosition;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (isRoomTransitioning)
        {
            UpdateRoomTransition();
            return;
        }

        Vector3 targetPosition = GetDesiredCameraPosition();
        targetPosition = currentRoom != null ? ClampToCurrentRoom(targetPosition) : targetPosition;
        transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);
    }

    public void TransitionToRoom(CameraRoom2D nextRoom)
    {
        if (nextRoom == null)
        {
            return;
        }

        currentRoom = nextRoom;
        transitionStartPosition = transform.position;
        transitionEndPosition = ClampToCurrentRoom(GetDesiredCameraPosition());
        transitionElapsed = 0f;
        isRoomTransitioning = true;
    }

    public void SetCurrentRoom(CameraRoom2D room, bool snapImmediately = false)
    {
        currentRoom = room;
        isRoomTransitioning = false;

        if (snapImmediately && target != null)
        {
            Vector3 targetPosition = currentRoom != null ? ClampToCurrentRoom(GetDesiredCameraPosition()) : GetDesiredCameraPosition();
            transform.position = targetPosition;
        }
    }

    private void UpdateRoomTransition()
    {
        transitionElapsed += Time.deltaTime;
        float duration = Mathf.Max(0.01f, roomTransitionDuration);
        float t = Mathf.Clamp01(transitionElapsed / duration);
        float eased = Mathf.SmoothStep(0f, 1f, t);
        transform.position = Vector3.Lerp(transitionStartPosition, transitionEndPosition, eased);

        if (t >= 1f)
        {
            isRoomTransitioning = false;
        }
    }

    private Vector3 GetDesiredCameraPosition()
    {
        return target.position + followOffset;
    }

    private Vector3 ClampToCurrentRoom(Vector3 desiredPosition)
    {
        if (currentRoom == null)
        {
            return desiredPosition;
        }

        float halfHeight = targetCamera != null ? targetCamera.orthographicSize : 5f;
        float halfWidth = targetCamera != null ? halfHeight * targetCamera.aspect : halfHeight * (16f / 9f);
        return currentRoom.ClampCameraPosition(desiredPosition, halfWidth, halfHeight);
    }
}
