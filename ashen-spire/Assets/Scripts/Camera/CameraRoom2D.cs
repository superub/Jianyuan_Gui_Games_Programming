using UnityEngine;

public class CameraRoom2D : MonoBehaviour
{
    public Vector2 roomSize = new Vector2(16f, 9f);
    public bool alwaysShowGizmos = true;
    public Color gizmoColor = new Color(0.3f, 0.9f, 1f, 0.8f);

    public Rect WorldRect
    {
        get
        {
            Vector2 center = transform.position;
            Vector2 halfSize = roomSize * 0.5f;
            return Rect.MinMaxRect(
                center.x - halfSize.x,
                center.y - halfSize.y,
                center.x + halfSize.x,
                center.y + halfSize.y);
        }
    }

    public Vector3 ClampCameraPosition(Vector3 desiredPosition, float halfWidth, float halfHeight)
    {
        Rect rect = WorldRect;
        float minX = rect.xMin + halfWidth;
        float maxX = rect.xMax - halfWidth;
        float minY = rect.yMin + halfHeight;
        float maxY = rect.yMax - halfHeight;

        float clampedX = rect.width <= halfWidth * 2f ? rect.center.x : Mathf.Clamp(desiredPosition.x, minX, maxX);
        float clampedY = rect.height <= halfHeight * 2f ? rect.center.y : Mathf.Clamp(desiredPosition.y, minY, maxY);
        return new Vector3(clampedX, clampedY, desiredPosition.z);
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowGizmos)
        {
            return;
        }

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(transform.position, new Vector3(roomSize.x, roomSize.y, 0f));
    }
}
