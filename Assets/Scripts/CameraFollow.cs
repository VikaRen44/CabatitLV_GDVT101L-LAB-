using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    [Header("Auto Target")]
    public bool autoFindTarget = true;
    public string playerTag = "Player";
    public float refindInterval = 0.25f;

    private float _nextRefindTime;
    private Transform target;

    [Header("Follow Offset (Isometric)")]
    public Vector3 offset = new Vector3(0, 20, -20);

    [Header("Smooth Follow")]
    public bool smoothFollow = true;
    public float smoothTime = 6f;

    [Header("Spring / Bouncy Feel")]
    public bool springFollow = true;
    public float springStrength = 18f;
    public float springDamping = 10f;

    private Vector3 _springVelocity;

    [Header("Snap Distance")]
    public float snapDistance = 50f;

    [Header("First Person Toggle (Orthographic Safe)")]
    public bool enableFirstPersonToggle = true;
    public float firstPersonZoom = 400f;
    public float followZoom = 1000f;
    public float zoomSmooth = 6f;

    private bool firstPerson;
    private Camera cam;

    private bool forceSnap;

    void Start()
    {
        cam = GetComponent<Camera>();
        TryAutoFindTarget(true);

        if (target && offset == Vector3.zero)
            offset = transform.position - target.position;
    }

    void LateUpdate()
    {
        TryAutoFindTarget(false);
        if (!target) return;

        if (enableFirstPersonToggle &&
            Keyboard.current != null &&
            Keyboard.current.tabKey.wasPressedThisFrame)
        {
            firstPerson = !firstPerson;
        }

        UpdateZoom();
        UpdateFollow();
    }

    // =============================
    // FOLLOW CAMERA
    // =============================
    void UpdateFollow()
    {
        Vector3 desired = target.position + offset;

        if (forceSnap ||
            (transform.position - desired).sqrMagnitude > snapDistance * snapDistance ||
            !smoothFollow)
        {
            transform.position = desired;
            forceSnap = false;
            _springVelocity = Vector3.zero;
            return;
        }

        if (!springFollow)
        {
            float t = 1f - Mathf.Exp(-smoothTime * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
            return;
        }

        // spring follow (bouncy feel)
        Vector3 displacement = desired - transform.position;
        Vector3 accel = displacement * springStrength - _springVelocity * springDamping;

        _springVelocity += accel * Time.deltaTime;
        transform.position += _springVelocity * Time.deltaTime;
    }

    // =============================
    // ORTHOGRAPHIC ZOOM INSTEAD OF FPS
    // =============================
    void UpdateZoom()
    {
        if (!cam) return;

        float targetSize = firstPerson ? firstPersonZoom : followZoom;
        cam.orthographicSize = Mathf.Lerp(
            cam.orthographicSize,
            targetSize,
            1f - Mathf.Exp(-zoomSmooth * Time.deltaTime)
        );
    }

    // =============================
    // TARGET FINDING
    // =============================
    void TryAutoFindTarget(bool force)
    {
        if (!autoFindTarget) return;
        if (target != null) return;

        if (!force && Time.time < _nextRefindTime) return;
        _nextRefindTime = Time.time + refindInterval;

        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player)
        {
            target = player.transform;
            forceSnap = true;
        }
    }

    public void ForceSnap() => forceSnap = true;
}
