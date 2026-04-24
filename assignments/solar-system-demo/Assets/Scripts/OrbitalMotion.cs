using UnityEngine;

public class OrbitalMotion : MonoBehaviour
{
    [Header("Orbit")]
    public Transform orbitCenter;
    public Vector3 orbitAxis = Vector3.up;
    public float orbitSpeed = 10f;
    public float startOrbitAngle;

    [Header("Self Rotation")]
    public Vector3 selfRotationAxis = Vector3.up;
    public float selfRotationSpeed = 25f;

    private bool initialized;

    private void Start()
    {
        InitializeOrbit();
    }

    private void OnValidate()
    {
        orbitAxis = orbitAxis == Vector3.zero ? Vector3.up : orbitAxis.normalized;
        selfRotationAxis = selfRotationAxis == Vector3.zero ? Vector3.up : selfRotationAxis.normalized;
    }

    private void Update()
    {
        if (!initialized)
        {
            InitializeOrbit();
        }

        if (orbitCenter != null && orbitSpeed != 0f)
        {
            transform.RotateAround(orbitCenter.position, orbitAxis, orbitSpeed * Time.deltaTime);
        }

        if (selfRotationSpeed != 0f)
        {
            transform.Rotate(selfRotationAxis, selfRotationSpeed * Time.deltaTime, Space.Self);
        }
    }

    private void InitializeOrbit()
    {
        if (initialized)
        {
            return;
        }

        orbitAxis = orbitAxis == Vector3.zero ? Vector3.up : orbitAxis.normalized;
        selfRotationAxis = selfRotationAxis == Vector3.zero ? Vector3.up : selfRotationAxis.normalized;

        if (orbitCenter != null && Mathf.Abs(startOrbitAngle) > 0.001f)
        {
            Vector3 offset = transform.position - orbitCenter.position;
            offset = Quaternion.AngleAxis(startOrbitAngle, orbitAxis) * offset;
            transform.position = orbitCenter.position + offset;
        }

        initialized = true;
    }
}
