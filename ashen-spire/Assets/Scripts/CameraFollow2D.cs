using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public Vector3 followOffset = new Vector3(0f, 0.2f, -10f);
    public float followSpeed = 6f;
    public bool snapOnStart = true;
    public CameraRoom2D currentRoom;
    public float roomTransitionDuration = 0.45f;
    public bool autoFindTarget = true;
    public bool autoSelectRoomOnStart = true;
    public bool autoSelectRoomWhenTargetLeavesRoom = true;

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
        EnsureTarget();

        if (target != null && autoSelectRoomOnStart)
        {
            CameraRoom2D targetRoom = FindRoomContainingTarget();
            if (targetRoom != null)
            {
                currentRoom = targetRoom;
            }
        }

        if (target != null && snapOnStart)
        {
            Vector3 snappedPosition = GetDesiredCameraPosition();
            transform.position = currentRoom != null ? ClampToCurrentRoom(snappedPosition) : snappedPosition;
        }
    }

    private void LateUpdate()
    {
        EnsureTarget();

        if (target == null)
        {
            return;
        }

        if (autoSelectRoomWhenTargetLeavesRoom && !IsTargetInsideCurrentRoom())
        {
            CameraRoom2D targetRoom = FindRoomContainingTarget();
            if (targetRoom != null)
            {
                SetCurrentRoom(targetRoom, true);
            }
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

    private void EnsureTarget()
    {
        if (!autoFindTarget || target != null)
        {
            return;
        }

        PlayerMovement player = FindObjectOfType<PlayerMovement>();
        if (player != null)
        {
            target = player.transform;
        }
    }

    private bool IsTargetInsideCurrentRoom()
    {
        return currentRoom == null || target == null || currentRoom.WorldRect.Contains(target.position);
    }

    private CameraRoom2D FindRoomContainingTarget()
    {
        if (target == null)
        {
            return null;
        }

        CameraRoom2D[] rooms = FindObjectsOfType<CameraRoom2D>();
        CameraRoom2D closestRoom = null;
        float closestDistance = float.PositiveInfinity;

        foreach (CameraRoom2D room in rooms)
        {
            if (room == null)
            {
                continue;
            }

            Rect roomRect = room.WorldRect;
            if (!roomRect.Contains(target.position))
            {
                continue;
            }

            float distance = Vector2.SqrMagnitude((Vector2)target.position - roomRect.center);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestRoom = room;
            }
        }

        return closestRoom;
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
