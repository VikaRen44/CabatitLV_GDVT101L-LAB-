using System.Collections.Generic;
using UnityEngine;

public class CoinLineSpawner : MonoBehaviour
{
    public enum SpawnMode { ByCount, BySpacing }

    [Header("Prefab")]
    public GameObject coinPrefab;

    [Header("Line Points")]
    public Transform pointA;
    public Transform pointB;

    [Header("Spawn Settings")]
    public SpawnMode mode = SpawnMode.BySpacing;
    public int count = 10;
    public float spacing = 1.5f;

    [Header("Placement")]
    public Vector3 worldOffset = new Vector3(0f, 0.25f, 0f);
    public bool flattenToPointAY = true;
    public bool rotateHoldersToLine = false;

    [Header("Lifecycle")]
    public bool spawnOnStart = true;
    public bool clearBeforeSpawn = true;

    [Header("Parenting")]
    public bool parentHoldersToSpawner = true;

    private readonly List<GameObject> _holders = new List<GameObject>();

    private void Start()
    {
        if (spawnOnStart) Spawn();
    }

    [ContextMenu("Spawn")]
    public void Spawn()
    {
        if (!coinPrefab || !pointA || !pointB)
        {
            Debug.LogError("CoinLineSpawner: Assign coinPrefab, pointA, pointB.");
            return;
        }

        if (clearBeforeSpawn) Clear();

        Vector3 a = pointA.position;
        Vector3 b = pointB.position;
        if (flattenToPointAY) b.y = a.y;

        Vector3 dir = b - a;
        float length = dir.magnitude;
        if (length < 0.001f)
        {
            Debug.LogError($"CoinLineSpawner: A and B too close. A={a}, B={b}");
            return;
        }

        Vector3 forward = dir / length;
        Quaternion holderRot = rotateHoldersToLine ? Quaternion.LookRotation(forward, Vector3.up) : Quaternion.identity;

        if (mode == SpawnMode.ByCount)
        {
            int n = Mathf.Max(1, count);
            if (n == 1) { SpawnHolder(a, holderRot); return; }

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / (n - 1);
                SpawnHolder(Vector3.Lerp(a, b, t), holderRot);
            }
        }
        else
        {
            float s = Mathf.Max(0.01f, spacing);
            int n = Mathf.FloorToInt(length / s) + 1;
            n = Mathf.Max(1, n);

            for (int i = 0; i < n; i++)
            {
                float dist = Mathf.Min(i * s, length);
                SpawnHolder(a + forward * dist, holderRot);
            }
        }
    }

    private void SpawnHolder(Vector3 worldPos, Quaternion holderRot)
    {
        // HOLDER at correct world position
        GameObject holder = new GameObject("CoinHolder");
        holder.transform.SetPositionAndRotation(worldPos + worldOffset, holderRot);

        // ✅ Critical: prevent parent scaling from shrinking coins
        holder.transform.localScale = Vector3.one;

        if (parentHoldersToSpawner)
            holder.transform.SetParent(transform, worldPositionStays: true);

        // Spawn coin as child at local zero. DO NOT override scale.
        GameObject coin = Instantiate(coinPrefab, holder.transform);
        coin.transform.localPosition = Vector3.zero;
        coin.transform.localRotation = Quaternion.identity;
        // ❌ do NOT set coin.transform.localScale here

        _holders.Add(holder);
    }

    [ContextMenu("Clear")]
    public void Clear()
    {
        for (int i = _holders.Count - 1; i >= 0; i--)
        {
            if (_holders[i])
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) DestroyImmediate(_holders[i]);
                else Destroy(_holders[i]);
#else
                Destroy(_holders[i]);
#endif
            }
        }
        _holders.Clear();
    }

    private void OnDrawGizmos()
    {
        if (!pointA || !pointB) return;

        Vector3 a = pointA.position;
        Vector3 b = pointB.position;
        if (flattenToPointAY) b.y = a.y;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(a, b);
    }
}
