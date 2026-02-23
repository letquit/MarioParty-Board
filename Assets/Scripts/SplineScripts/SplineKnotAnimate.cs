using UnityEngine;
using UnityEngine.Splines;
using System.Linq;
using Unity.Mathematics;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Events;

/// <summary>
/// 动画控制类，用于在样条路径上移动对象并处理节点间的连接和交叉点逻辑
/// </summary>
public class SplineKnotAnimate : MonoBehaviour
{
    [SerializeField] private SplineContainer splineContainer;

    [Header("Movement Parameters")] [SerializeField]
    private float moveSpeed = 10;

    [SerializeField] private float movementLerp = 10;
    [SerializeField] private float rotationLerp = 10;
    private int remainingSteps;
    public int Step => remainingSteps;

    [Header("Knot Logic")] public SplineKnotIndex currentKnot;
    public SplineKnotIndex nextKnot;
    private IReadOnlyList<SplineKnotIndex> connectedKnots;

    [Header("Interpolation")] private float currentT;

    [Header("Junction Parameters")] public int junctionIndex = 0;
    public List<SplineKnotIndex> walkableKnots = new List<SplineKnotIndex>();

    [Header("States")] public bool isMoving = false;
    public bool inJunction = false;
    public bool Paused = false;
    [HideInInspector] public bool SkipStepCount = false;

    [Header("Events")] [HideInInspector] public UnityEvent<bool> OnEnterJunction;
    [HideInInspector] public UnityEvent<int> OnJunctionSelection;
    [HideInInspector] public UnityEvent<SplineKnotIndex> OnDestinationKnot;
    [HideInInspector] public UnityEvent<SplineKnotIndex> OnKnotEnter;
    [HideInInspector] public UnityEvent<SplineKnotIndex> OnKnotLand;

    /// <summary>
    /// 初始化组件，设置起始位置和相关参数
    /// </summary>
    void Start()
    {
        if (splineContainer == null)
        {
            Debug.LogError("Spline Container not assigned!");
            return;
        }

        // Initialize position at first knot
        currentKnot.Knot = 0;
        currentKnot.Spline = 0;
        currentT = 0;
        Spline spline = splineContainer.Splines[currentKnot.Spline];
        nextKnot = new SplineKnotIndex(currentKnot.Spline, (currentKnot.Knot + 1) % spline.Knots.Count());
    }

    private void Update()
    {
        MoveAndRotate();
    }

    /// <summary>
    /// 开始动画移动指定步数
    /// </summary>
    /// <param name="stepAmount">要移动的步数，默认为1</param>
    public void Animate(int stepAmount = 1)
    {
        if (isMoving)
        {
            Debug.Log("Already animating");
            return;
        }

        remainingSteps = stepAmount;
        StartCoroutine(MoveAlongSpline());
    }

    /// <summary>
    /// 沿着样条路径移动的协程，处理节点间移动、交叉点逻辑和步数计算
    /// </summary>
    /// <returns>IEnumerator</returns>
    IEnumerator MoveAlongSpline()
    {
        if (inJunction)
        {
            yield return new WaitUntil(() => inJunction == false);
            OnEnterJunction.Invoke(false);
            SelectJunctionPath(junctionIndex);
        }

        if (Paused)
            yield return new WaitUntil(() => Paused == false);

        isMoving = true;

        Spline spline = splineContainer.Splines[currentKnot.Spline];
        nextKnot = new SplineKnotIndex(currentKnot.Spline, (currentKnot.Knot + 1) % spline.Knots.Count());
        currentT = spline.ConvertIndexUnit(currentKnot.Knot, PathIndexUnit.Knot, PathIndexUnit.Normalized);
        float nextT;

        OnDestinationKnot.Invoke(nextKnot);

        if (nextKnot.Knot == 0 && spline.Closed)
            nextT = 1f;
        else
            nextT = spline.ConvertIndexUnit(nextKnot.Knot, PathIndexUnit.Knot, PathIndexUnit.Normalized);

        while (currentT != nextT)
        {
            // Move currentT toward nextT using the adjusted speed
            currentT = Mathf.MoveTowards(currentT, nextT, AdjustedMovementSpeed(spline) * Time.deltaTime);
            yield return null;
        }

        if (currentT >= nextT)
        {
            currentKnot = nextKnot;
            nextKnot = new SplineKnotIndex(currentKnot.Spline, (currentKnot.Knot + 1) % spline.Knots.Count());

            if (nextT == 1)
                currentT = 0;

            splineContainer.KnotLinkCollection.TryGetKnotLinks(currentKnot, out connectedKnots);

            if (IsJunctionKnot(currentKnot))
            {
                inJunction = true;
                junctionIndex = 0;
                isMoving = false;
                OnEnterJunction.Invoke(true);
                OnJunctionSelection.Invoke(junctionIndex);
            }
            else
            {
                //Movement only count on non-junction knots and when nothin overrides the skip property
                if (!SkipStepCount)
                    remainingSteps--;
                else
                    SkipStepCount = false;
            }

            OnKnotEnter.Invoke(currentKnot);

            if (IsLastKnot(currentKnot) && connectedKnots != null)
            {
                foreach (SplineKnotIndex connKnot in connectedKnots)
                {
                    if (!IsLastKnot(connKnot))
                    {
                        currentKnot = connKnot;
                        currentT = splineContainer.Splines[currentKnot.Spline]
                            .ConvertIndexUnit(connKnot.Knot, PathIndexUnit.Knot, PathIndexUnit.Normalized);
                    }
                }
            }

            if (remainingSteps > 0)
            {
                StartCoroutine(MoveAlongSpline());
            }
            else
            {
                isMoving = false;
                OnKnotLand.Invoke(currentKnot);
            }
        }
    }

    /// <summary>
    /// 处理对象的位置移动和旋转插值
    /// </summary>
    void MoveAndRotate()
    {
        float movementBlend = Mathf.Pow(0.5f, Time.deltaTime * movementLerp);

        Vector3 targetPosition = (Vector3)splineContainer.EvaluatePosition(currentKnot.Spline, currentT);
        transform.position = Vector3.Lerp(targetPosition, transform.position, movementBlend);

        splineContainer.Splines[currentKnot.Spline]
            .Evaluate(currentT, out float3 position, out float3 direction, out float3 up);

        Vector3 worldDirection = splineContainer.transform.TransformDirection(direction);

        if (worldDirection.sqrMagnitude > 0.0001f && isMoving)
            transform.rotation = Quaternion.Lerp(transform.rotation,
                Quaternion.LookRotation(worldDirection, Vector3.up), rotationLerp * Time.deltaTime);
    }

    /// <summary>
    /// 在交叉点索引上增加指定数量，用于选择不同的路径
    /// </summary>
    /// <param name="amount">要增加的数量</param>
    public void AddToJunctionIndex(int amount)
    {
        if (!inJunction)
            return;
        junctionIndex = (int)Mathf.Repeat(junctionIndex + amount, walkableKnots.Count);
        OnJunctionSelection.Invoke(junctionIndex);
    }

    /// <summary>
    /// 根据索引选择交叉点路径并更新当前位置
    /// </summary>
    /// <param name="index">要选择的路径索引</param>
    public void SelectJunctionPath(int index)
    {
        if (walkableKnots.Count < 1)
            return;

        SplineKnotIndex selectedKnot = walkableKnots[index];
        currentKnot = selectedKnot;

        Spline spline = splineContainer.Splines[currentKnot.Spline];
        nextKnot = new SplineKnotIndex(currentKnot.Spline, (currentKnot.Knot + 1) % spline.Knots.Count());

        currentT = splineContainer.Splines[currentKnot.Spline]
            .ConvertIndexUnit(currentKnot.Knot, PathIndexUnit.Knot, PathIndexUnit.Normalized);

        walkableKnots.Clear();
    }

    /// <summary>
    /// 获取指定索引处交叉点路径的位置
    /// </summary>
    /// <param name="index">路径索引</param>
    /// <returns>世界空间中的位置向量</returns>
    public Vector3 GetJunctionPathPosition(int index)
    {
        if (walkableKnots.Count < 1)
            return Vector3.zero;

        SplineKnotIndex walkableKnotIndex = walkableKnots[index];
        Spline walkableSpline = splineContainer.Splines[walkableKnotIndex.Spline];
        SplineKnotIndex nextWalkableKnotIndex = new SplineKnotIndex(walkableKnotIndex.Spline,
            (walkableKnotIndex.Knot + 1) % walkableSpline.Knots.Count());
        Vector3 knotPosition = (Vector3)walkableSpline.Knots.ToArray()[nextWalkableKnotIndex.Knot].Position +
                               splineContainer.transform.position;
        return knotPosition;
    }

    /// <summary>
    /// 判断指定节点是否为交叉点（有多个可行走路径的节点）
    /// </summary>
    /// <param name="knotIndex">要检查的节点索引</param>
    /// <returns>如果是交叉点则返回true，否则返回false</returns>
    bool IsJunctionKnot(SplineKnotIndex knotIndex)
    {
        walkableKnots.Clear();

        if (connectedKnots == null || connectedKnots.Count == 0)
            return false;

        int divergingPaths = 0;

        // Check each connected spline
        foreach (SplineKnotIndex connection in connectedKnots)
        {
            var spline = splineContainer.Splines[connection.Spline];

            if (!IsLastKnot(connection))
            {
                divergingPaths++;
                walkableKnots.Add(connection);
            }
        }

        // Sort walkableKnots by spline index number
        walkableKnots.Sort((knot1, knot2) => knot1.Spline.CompareTo(knot2.Spline));

        if (divergingPaths <= 1)
            walkableKnots.Clear();

        // If we have more than one path starting from this knot, it's an origin
        return divergingPaths > 1;
    }


    /// <summary>
    /// 判断指定节点是否为样条线的最后一个节点
    /// </summary>
    /// <param name="knotIndex">要检查的节点索引</param>
    /// <returns>如果是最后一个节点则返回true，否则返回false</returns>
    bool IsLastKnot(SplineKnotIndex knotIndex)
    {
        var spline = splineContainer.Splines[knotIndex.Spline];
        return knotIndex.Knot >= spline.Knots.ToArray().Length - 1 && !splineContainer.Splines[knotIndex.Spline].Closed;
    }

    /// <summary>
    /// 根据样条线长度调整移动速度，确保在不同长度的样条线上保持一致的移动体验
    /// </summary>
    /// <param name="spline">目标样条线</param>
    /// <returns>调整后的移动速度</returns>
    float AdjustedMovementSpeed(Spline spline)
    {
        // Calculate the total spline length
        float splineLength = spline.GetLength();

        // Adjust speed relative to spline length
        return moveSpeed / splineLength;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        if (inJunction)
            Gizmos.DrawSphere(GetJunctionPathPosition(junctionIndex), 1);
    }
}