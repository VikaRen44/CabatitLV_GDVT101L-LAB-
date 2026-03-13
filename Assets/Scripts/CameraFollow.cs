using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Auto Target")]
    public bool autoFindTarget = true;
    public string playerTag = "Player";
    public float refindInterval = 0.25f;

    private float _nextRefindTime;
    private Transform target;

    [Header("Follow")]
    [Tooltip("Base camera offset before yaw rotation is applied.")]
    public Vector3 offset = new Vector3(0f, 20f, -20f);

    [Tooltip("Extra world-space offset from the target.")]
    public Vector3 targetOffset = Vector3.zero;

    [Header("Position Smoothing")]
    public bool smoothFollow = true;
    public float followSmooth = 6f;
    public float snapDistance = 50f;

    [Header("Turn With Movement Direction")]
    [Tooltip("If true, camera rotates only when the player is moving.")]
    public bool rotateWithMovement = true;

    [Tooltip("Minimum movement needed before camera starts rotating.")]
    public float movementThreshold = 0.05f;

    [Tooltip("How fast camera yaw turns toward movement direction.")]
    public float yawSmooth = 4f;

    [Tooltip("Ignore tiny angle changes to reduce jitter.")]
    public float minYawChange = 1.5f;

    [Tooltip("Optional: when true, camera keeps last good yaw while idle.")]
    public bool keepLastYawWhenIdle = true;

    [Header("Fixed Camera Tilt")]
    [Tooltip("Fixed pitch angle for the camera.")]
    public float pitch = 35f;

    [Tooltip("Optional yaw offset so the angle feels nicer.")]
    public float yawOffset = 0f;

    [Header("Orthographic Zoom Toggle")]
    public bool enableFirstPersonToggle = true;
    public float firstPersonZoom = 400f;
    public float followZoom = 1000f;
    public float zoomSmooth = 6f;

    private bool firstPerson;
    private Camera cam;
    private bool forceSnap;

    private Vector3 _lastTargetPos;
    private float _currentYaw;
    private bool _hasInitialYaw;

    void Start()
    {
        cam = GetComponent<Camera>();
        TryAutoFindTarget(true);

        if (cam != null && cam.orthographic)
            cam.orthographicSize = followZoom;

        InitializeYawIfPossible();
        ApplyRotation(true);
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
        UpdateRotationFromMovement();
        UpdateFollow();

        _lastTargetPos = target.position;
    }

    void InitializeYawIfPossible()
    {
        if (!target) return;

        _lastTargetPos = target.position;

        Vector3 startDir = target.forward;
        startDir.y = 0f;

        if (startDir.sqrMagnitude < 0.0001f)
            startDir = Vector3.forward;

        _currentYaw = Mathf.Atan2(startDir.x, startDir.z) * Mathf.Rad2Deg + yawOffset;
        _hasInitialYaw = true;
    }

    void UpdateRotationFromMovement()
    {
        if (!rotateWithMovement || !target)
            return;

        Vector3 frameMove = target.position - _lastTargetPos;
        frameMove.y = 0f;

        if (frameMove.magnitude < movementThreshold)
        {
            if (!keepLastYawWhenIdle)
                ApplyRotation();
            return;
        }

        Vector3 moveDir = frameMove.normalized;
        float targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg + yawOffset;

        float yawDelta = Mathf.Abs(Mathf.DeltaAngle(_currentYaw, targetYaw));
        if (yawDelta < minYawChange)
            return;

        float t = 1f - Mathf.Exp(-yawSmooth * Time.deltaTime);
        _currentYaw = Mathf.LerpAngle(_currentYaw, targetYaw, t);

        ApplyRotation();
    }

    void ApplyRotation(bool instant = false)
    {
        Quaternion desired = Quaternion.Euler(pitch, _currentYaw, 0f);

        if (instant)
            transform.rotation = desired;
        else
            transform.rotation = desired;
    }

    void UpdateFollow()
    {
        if (!target) return;

        Quaternion yawRot = Quaternion.Euler(0f, _currentYaw, 0f);
        Vector3 rotatedOffset = yawRot * offset;
        Vector3 desiredPos = target.position + targetOffset + rotatedOffset;

        if (forceSnap ||
            !smoothFollow ||
            (transform.position - desiredPos).sqrMagnitude > snapDistance * snapDistance)
        {
            transform.position = desiredPos;
            forceSnap = false;
        }
        else
        {
            float t = 1f - Mathf.Exp(-followSmooth * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPos, t);
        }
    }

    void UpdateZoom()
    {
        if (!cam || !cam.orthographic) return;

        float targetSize = firstPerson ? firstPersonZoom : followZoom;
        float t = 1f - Mathf.Exp(-zoomSmooth * Time.deltaTime);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, t);
    }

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
            _lastTargetPos = target.position;
            forceSnap = true;

            Vector3 startDir = target.forward;
            startDir.y = 0f;

            if (startDir.sqrMagnitude < 0.0001f)
                startDir = Vector3.forward;

            _currentYaw = Mathf.Atan2(startDir.x, startDir.z) * Mathf.Rad2Deg + yawOffset;
            _hasInitialYaw = true;
            ApplyRotation(true);
        }
    }

    public void SetTarget(Transform newTarget, bool snapNow = true)
    {
        target = newTarget;

        if (target != null)
        {
            _lastTargetPos = target.position;

            if (!_hasInitialYaw)
            {
                Vector3 startDir = target.forward;
                startDir.y = 0f;

                if (startDir.sqrMagnitude < 0.0001f)
                    startDir = Vector3.forward;

                _currentYaw = Mathf.Atan2(startDir.x, startDir.z) * Mathf.Rad2Deg + yawOffset;
                _hasInitialYaw = true;
            }
        }

        if (snapNow)
            ForceSnap();
    }

    public Transform GetTarget()
    {
        return target;
    }

    public void ForceSnap()
    {
        forceSnap = true;
    }
}