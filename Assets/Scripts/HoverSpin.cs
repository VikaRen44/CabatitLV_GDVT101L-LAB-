using UnityEngine;

public class HoverSpin : MonoBehaviour
{
    [Header("Hover")]
    public bool hover = true;
    public float hoverAmplitude = 0.08f;
    public float hoverFrequency = 1.5f;
    public bool useUnscaledTime = false;

    [Header("Spin")]
    public bool spin = true;
    public Vector3 spinAxis = Vector3.up;
    public float spinSpeed = 120f;

    [Header("Extra Tilt")]
    public bool bobRotate = false;
    public float tiltAngle = 6f;
    public float tiltFrequency = 1.2f;

    [Header("Desync Options")]
    [Tooltip("Prevents all coins from hovering in sync.")]
    public bool randomizePhase = true;

    [Tooltip("Randomize starting spin rotation.")]
    public bool randomizeSpinStart = true;

    Vector3 _startLocalPos;
    Quaternion _startLocalRot;
    float _phase;

    void Awake()
    {
        CacheStartState();
    }

    void OnEnable()
    {
        CacheStartState();
    }

    void CacheStartState()
    {
        _startLocalPos = transform.localPosition;
        _startLocalRot = transform.localRotation;

        if (randomizePhase)
            _phase = Random.Range(0f, Mathf.PI * 2f);

        if (randomizeSpinStart && spin)
            transform.Rotate(spinAxis.normalized, Random.Range(0f, 360f), Space.Self);
    }

    void Update()
    {
        float time = useUnscaledTime ? Time.unscaledTime : Time.time;
        float t = time + _phase;

        // Hover
        if (hover)
        {
            float y = Mathf.Sin(t * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude;
            transform.localPosition = _startLocalPos + new Vector3(0f, y, 0f);
        }

        // Spin
        if (spin)
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(spinAxis.normalized, spinSpeed * dt, Space.Self);
        }

        // Optional tilt
        if (bobRotate)
        {
            float tilt = Mathf.Sin(t * tiltFrequency * Mathf.PI * 2f) * tiltAngle;
            transform.localRotation = _startLocalRot * Quaternion.Euler(tilt, 0f, 0f);
        }
    }
}
