using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TargetSpawner : MonoBehaviour
{
    [Header("生成設定")]
    [SerializeField] private GameObject targetPrefab;
    [SerializeField] private float spawnInterval = 1.0f;   // 檢查生成間隔
    [SerializeField] private int maxConcurrentTargets = 4; // 同時存在的活靶數量

    [Header("隨機距離設定 (Random Radius)")]
    [Tooltip("標靶與玩家的最短距離")]
    [SerializeField] private float minSpawnRadius = 6f;

    [Tooltip("標靶與玩家的最遠距離")]
    [SerializeField] private float maxSpawnRadius = 14f;

    [Header("高度設定 (貼地)")]
    [Tooltip("標靶生成的垂直高度 (依全景照片路面高度微調)")]
    [SerializeField] private float groundHeight = -1.5f;

    [Header("生成角度範圍設定 (Spawn Arc)")]
    [Tooltip("標靶生成的水平總角度（180 表示僅在前方半圓生成）")]
    [SerializeField, Range(10f, 360f)] private float spawnArcAngle = 180f;

    [Tooltip("生成扇形的中心方向角（度，0 = 世界 +Z 正前方）")]
    [SerializeField] private float centerAngle = 0f;

    private List<GameObject> activeTargets = new List<GameObject>();

    void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            // 清理已銷毀的標靶參考
            activeTargets.RemoveAll(t => t == null);

            // 場上數量未達上限就補生
            if (activeTargets.Count < maxConcurrentTargets && targetPrefab != null)
            {
                SpawnGroundTarget();
            }
        }
    }

    private void SpawnGroundTarget()
    {
        // 1. 水平扇形範圍隨機方位角（預設前方 180 度：-90° ~ +90°）
        float halfArc = spawnArcAngle * 0.5f;
        float angleDeg = centerAngle + Random.Range(-halfArc, halfArc);
        float angle = angleDeg * Mathf.Deg2Rad;

        // 2. 隨機距離 (在最小與最大半徑之間隨機)
        float currentRadius = Random.Range(minSpawnRadius, maxSpawnRadius);

        // 3. 換算水平位置
        float x = currentRadius * Mathf.Sin(angle);
        float z = currentRadius * Mathf.Cos(angle);

        // 4. 固定 Y 軸高度保持貼地
        Vector3 spawnPosition = new Vector3(x, groundHeight, z);

        // 5. 生成並加入追蹤清單
        GameObject newTarget = Instantiate(targetPrefab, spawnPosition, Quaternion.identity);
        activeTargets.Add(newTarget);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 origin = new Vector3(0f, groundHeight, 0f);
        float halfArc = spawnArcAngle * 0.5f;
        float minAngleDeg = centerAngle - halfArc;
        float maxAngleDeg = centerAngle + halfArc;

        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.8f);
        DrawRadiusArc(origin, minSpawnRadius, minAngleDeg, maxAngleDeg);
        DrawRadiusArc(origin, maxSpawnRadius, minAngleDeg, maxAngleDeg);

        Vector3 leftDir = new Vector3(Mathf.Sin(minAngleDeg * Mathf.Deg2Rad), 0f, Mathf.Cos(minAngleDeg * Mathf.Deg2Rad));
        Vector3 rightDir = new Vector3(Mathf.Sin(maxAngleDeg * Mathf.Deg2Rad), 0f, Mathf.Cos(maxAngleDeg * Mathf.Deg2Rad));
        Gizmos.DrawLine(origin + leftDir * minSpawnRadius, origin + leftDir * maxSpawnRadius);
        Gizmos.DrawLine(origin + rightDir * minSpawnRadius, origin + rightDir * maxSpawnRadius);
    }

    private void DrawRadiusArc(Vector3 origin, float radius, float startAngleDeg, float endAngleDeg)
    {
        const int segments = 24;
        Vector3 prev = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float angleRad = Mathf.Lerp(startAngleDeg, endAngleDeg, t) * Mathf.Deg2Rad;
            Vector3 point = origin + new Vector3(Mathf.Sin(angleRad), 0f, Mathf.Cos(angleRad)) * radius;
            if (i > 0)
            {
                Gizmos.DrawLine(prev, point);
            }
            prev = point;
        }
    }
#endif
}