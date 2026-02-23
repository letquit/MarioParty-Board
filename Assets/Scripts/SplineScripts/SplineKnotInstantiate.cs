using UnityEngine;
using UnityEngine.Splines;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 在样条线的每个节点上实例化预制体的游戏对象组件
/// </summary>
[ExecuteAlways]
public class SplineKnotInstantiate : MonoBehaviour
{
    /// <summary>
    /// 样条线容器，用于获取样条线数据
    /// </summary>
    [SerializeField] private SplineContainer splineContainer;

    /// <summary>
    /// 要实例化的预制体对象
    /// </summary>
    [SerializeField] private GameObject prefabToInstantiate;

    [Header("Parameters")]
    /// <summary>
    /// 位置偏移量，应用于所有节点的位置
    /// </summary>
    public Vector3 positionOffset;

    [Header("Data")]
    /// <summary>
    /// 存储所有样条线的数据集合
    /// </summary>
    public List<SplineData> splineDatas = new List<SplineData>();

    /// <summary>
    /// 当脚本启用时调用，初始化样条线容器并订阅事件
    /// </summary>
    private void OnEnable()
    {
        if (splineContainer == null)
            splineContainer = GetComponent<SplineContainer>();

        Spline.Changed += OnSplineChanged;
        UpdateSplineData();
    }

    /// <summary>
    /// 当脚本禁用时调用，取消订阅样条线事件
    /// </summary>
    private void OnDisable()
    {
        Spline.Changed -= OnSplineChanged;
    }

    /// <summary>
    /// 当样条线发生更改时调用的回调方法
    /// </summary>
    /// <param name="spline">发生更改的样条线</param>
    /// <param name="knotIndex">发生更改的节点索引</param>
    /// <param name="modification">样条线修改类型</param>
    private void OnSplineChanged(Spline spline, int knotIndex, SplineModification modification)
    {
        UpdateSplineData();
        UpdateKnotPositions();
    }


    /// <summary>
    /// 在编辑器中验证时调用，更新样条线数据和节点位置
    /// </summary>
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            if (splineContainer == null)
                splineContainer = GetComponent<SplineContainer>();

            UpdateSplineData();
            UpdateKnotPositions();
        }
    }

    /// <summary>
    /// 更新样条线数据，重新构建节点实例
    /// </summary>
    private void UpdateSplineData()
    {
        if (splineContainer == null || prefabToInstantiate == null)
            return;

        // Create a dictionary of existing knot data to preserve references
        Dictionary<(int, int), SplineKnotData> existingKnotData = new Dictionary<(int, int), SplineKnotData>();
        foreach (var splineData in splineDatas)
        {
            for (int i = 0; i < splineData.knots.Count; i++)
            {
                if (splineData.knots[i] != null && splineData.knots[i].gameObject != null)
                {
                    existingKnotData.Add((splineDatas.IndexOf(splineData), i), splineData.knots[i]);
                }
            }
        }

        // Clear and rebuild spline data
        splineDatas.Clear();

        for (int splineIndex = 0; splineIndex < splineContainer.Splines.Count; splineIndex++)
        {
            var spline = splineContainer.Splines[splineIndex];
            var splineData = new SplineData { knots = new List<SplineKnotData>() };

            for (int knotIndex = 0; knotIndex < spline.Count; knotIndex++)
            {
                // First check if this knot is linked to another knot
                var splineKnotIndex = new SplineKnotIndex(splineIndex, knotIndex);
                if (splineContainer.KnotLinkCollection.TryGetKnotLinks(splineKnotIndex, out var connectedKnots))
                {
                    // Look for the original knot (one with lowest indices)
                    var originalKnot = (splineIndex, knotIndex);
                    foreach (var linkedKnot in connectedKnots)
                    {
                        if (linkedKnot.Spline < originalKnot.Item1 ||
                            (linkedKnot.Spline == originalKnot.Item1 && linkedKnot.Knot < originalKnot.Item2))
                        {
                            originalKnot = (linkedKnot.Spline, linkedKnot.Knot);
                        }
                    }

                    // If we found an original knot with existing data, use that
                    if (existingKnotData.TryGetValue(originalKnot, out var originalKnotData))
                    {
                        splineData.knots.Add(originalKnotData);
                        continue;
                    }
                }

                // If we get here, either:
                // 1. This is not a linked knot, or
                // 2. This is the original knot in a linked set
                // In either case, check for existing data first
                if (existingKnotData.TryGetValue((splineIndex, knotIndex), out var existingKnot))
                {
                    splineData.knots.Add(existingKnot);
                }
                else
                {
                    InstantiateNewKnot(spline[knotIndex], splineIndex, knotIndex, splineData);
                }
            }

            splineDatas.Add(splineData);
        }

        // Schedule cleanup for next frame to avoid OnValidate errors
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorApplication.delayCall += () =>
            {
                if (this == null) return; // Check if object still exists
                CleanupUnusedKnots();
            };
        }
        else
#endif
        {
            CleanupUnusedKnots();
        }
    }

    /// <summary>
    /// 清理未使用的节点实例
    /// </summary>
    private void CleanupUnusedKnots()
    {
        var knotsToDelete = new List<SplineKnotData>();

        // Find all knots that need to be deleted
        for (int i = 0; i < transform.childCount; i++)
        {
            if (transform.GetChild(i).TryGetComponent<SplineKnotData>(out SplineKnotData leftOverData))
            {
                bool isUsed = false;
                foreach (SplineData splineData in splineDatas)
                {
                    if (splineData.knots.Contains(leftOverData))
                    {
                        isUsed = true;
                        break;
                    }
                }

                if (!isUsed)
                {
                    knotsToDelete.Add(leftOverData);
                }
            }
        }

        // Delete the unused knots
        foreach (var knotToDelete in knotsToDelete)
        {
            if (knotToDelete != null && knotToDelete.gameObject != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    DestroyImmediate(knotToDelete.gameObject);
                else
#endif
                    Destroy(knotToDelete.gameObject);
            }
        }
    }


    /// <summary>
    /// 实例化新的节点对象
    /// </summary>
    /// <param name="knot">贝塞尔节点数据</param>
    /// <param name="splineIndex">样条线索引</param>
    /// <param name="knotIndex">节点索引</param>
    /// <param name="splineData">样条线数据引用</param>
    private void InstantiateNewKnot(BezierKnot knot, int splineIndex, int knotIndex, SplineData splineData)
    {
        GameObject instantiatedObject;
#if UNITY_EDITOR
        if (PrefabUtility.IsPartOfPrefabAsset(prefabToInstantiate))
        {
            instantiatedObject = (GameObject)PrefabUtility.InstantiatePrefab(prefabToInstantiate, transform);
        }
        else
        {
            instantiatedObject = Instantiate(prefabToInstantiate, transform);
        }
#else
        instantiatedObject = Instantiate(prefabToInstantiate, transform);
#endif

        instantiatedObject.name = $"S{splineIndex}K{knotIndex}";
        instantiatedObject.transform.position = (Vector3)knot.Position + splineContainer.transform.position;
        instantiatedObject.transform.rotation = knot.Rotation;

        if (instantiatedObject.TryGetComponent<SplineKnotData>(out SplineKnotData data))
        {
            data.knotIndex = new SplineKnotIndex(splineIndex, knotIndex);
            splineData.knots.Add(data);
        }
        else
        {
            Debug.LogError("The instantiated prefab does not have a SplineKnotData component!");
            return;
        }
    }

    /// <summary>
    /// 更新所有节点的位置和旋转
    /// </summary>
    private void UpdateKnotPositions()
    {
        try
        {
            for (int i = 0; i < splineDatas.Count; i++)
            {
                // Check if spline index is valid
                if (i >= splineContainer.Splines.Count)
                {
                    UpdateSplineData(); // Refresh data if splines were removed
                    return;
                }

                var spline = splineContainer.Splines[i];

                for (int j = 0; j < splineDatas[i].knots.Count; j++)
                {
                    // Check if knot index is valid
                    if (j >= spline.Count)
                    {
                        UpdateSplineData(); // Refresh data if knots were removed
                        return;
                    }

                    var knot = spline[j];
                    var knotData = splineDatas[i].knots[j];

                    if (knotData != null && knotData.gameObject != null)
                    {
                        knotData.gameObject.transform.position = (Vector3)knot.Position +
                                                                 splineContainer.transform.position + positionOffset;
                        knotData.gameObject.transform.rotation = knot.Rotation;
                    }
                }
            }
        }
        catch (System.ArgumentOutOfRangeException)
        {
            // If we hit any array bounds issues, refresh the data
            UpdateSplineData();
        }
    }

    /// <summary>
    /// 当对象销毁时调用，重置数据和对象
    /// </summary>
    private void OnDestroy()
    {
        ResetDataAndObjects();
    }

    /// <summary>
    /// 删除所有数据和实例对象
    /// </summary>
    [ContextMenu("Delete Data")]
    public void ResetDataAndObjects()
    {
        foreach (SplineData splineData in splineDatas)
        {
            foreach (SplineKnotData knotData in splineData.knots)
            {
                if (knotData != null && knotData.gameObject != null)
                {
                    DestroyImmediate(knotData.gameObject);
                }
            }
        }

        splineDatas.Clear();
    }

    /// <summary>
    /// 重置并重新填充数据
    /// </summary>
    [ContextMenu("Clear and Populate")]
    public void ResetAndPopulate()
    {
        ResetDataAndObjects();
        UpdateSplineData();
        UpdateKnotPositions();
    }

    /// <summary>
    /// 样条线数据类，存储单个样条线的所有节点数据
    /// </summary>
    [System.Serializable]
    public class SplineData
    {
        /// <summary>
        /// 节点数据列表
        /// </summary>
        public List<SplineKnotData> knots;
    }
}