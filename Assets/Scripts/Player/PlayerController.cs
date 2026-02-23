using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

/// <summary>
/// 玩家控制器，负责处理玩家的移动、掷骰子和状态管理
/// </summary>
[RequireComponent(typeof(SplineKnotAnimate))]
public class PlayerController : MonoBehaviour
{
    private PlayerStats stats;
    private SplineKnotAnimate splineKnotAnimator;
    private SplineKnotInstantiate splineKnotData;
    [SerializeField] private int roll = 0;

    [Header("Parameters")] [SerializeField]
    private float jumpDelay = .5f; // 掷骰子跳跃延迟时间

    [SerializeField] private float resultDelay = .5f; // 掷骰子结果显示延迟时间
    [SerializeField] private float startMoveDelay = .5f; // 开始移动前的延迟时间

    [Header("Events")] [HideInInspector] public UnityEvent OnRollStart; // 掷骰子开始事件
    [HideInInspector] public UnityEvent OnRollJump; // 掷骰子跳跃事件
    [HideInInspector] public UnityEvent<int> OnRollDisplay; // 掷骰子结果显示事件
    [HideInInspector] public UnityEvent OnRollEnd; // 掷骰子结束事件
    [HideInInspector] public UnityEvent OnRollCancel; // 掷骰子取消事件
    [HideInInspector] public UnityEvent<bool> OnMovementStart; // 移动开始事件
    [HideInInspector] public UnityEvent<int> OnMovementUpdate; // 移动更新事件

    [Header("States")] public bool isRolling; // 是否正在掷骰子
    public bool allowInput = true; // 是否允许输入

    /// <summary>
    /// 初始化组件和事件监听器
    /// </summary>
    void Start()
    {
        stats = GetComponent<PlayerStats>();
        splineKnotAnimator = GetComponent<SplineKnotAnimate>();

        // 注册动画器的各种事件监听器
        splineKnotAnimator.OnDestinationKnot.AddListener(OnDestinationKnot);
        splineKnotAnimator.OnKnotEnter.AddListener(OnKnotEnter);
        splineKnotAnimator.OnKnotLand.AddListener(OnKnotLand);

        if (FindAnyObjectByType<SplineKnotInstantiate>() != null)
            splineKnotData = FindAnyObjectByType<SplineKnotInstantiate>();
    }

    /// <summary>
    /// 当到达目标节点时的回调处理
    /// </summary>
    /// <param name="index">节点索引</param>
    private void OnDestinationKnot(SplineKnotIndex index)
    {
        SplineKnotData data = splineKnotData.splineDatas[index.Spline].knots[index.Knot];
        if (data.skipStepCount)
            splineKnotAnimator.SkipStepCount = true;
    }

    /// <summary>
    /// 当节点着陆时的回调处理，包含延迟执行的逻辑
    /// </summary>
    /// <param name="index">节点索引</param>
    private void OnKnotLand(SplineKnotIndex index)
    {
        SplineKnotData data = splineKnotData.splineDatas[index.Spline].knots[index.Knot];

        StartCoroutine(DelayCoroutine());

        IEnumerator DelayCoroutine()
        {
            yield return new WaitForSeconds(.08f);
            data.Land(stats);
            OnMovementStart.Invoke(false);
            yield return new WaitForSeconds(2);
            if (FindAnyObjectByType<TurnUI>() != null)
            {
                FindAnyObjectByType<TurnUI>().StartPlayerTurn(this);
            }
        }
    }

    /// <summary>
    /// 当进入节点时的回调处理
    /// </summary>
    /// <param name="index">节点索引</param>
    private void OnKnotEnter(SplineKnotIndex index)
    {
        SplineKnotData data = splineKnotData.splineDatas[index.Spline].knots[index.Knot];
        //Debug.Log($"Entered: S{data.knotIndex.Spline}K{data.knotIndex.Knot}");
        data.EnterKnot(splineKnotAnimator);
        OnMovementUpdate.Invoke(splineKnotAnimator.Step);
    }

    /// <summary>
    /// 准备掷骰子状态
    /// </summary>
    public void PrepareToRoll()
    {
        isRolling = true;

        OnRollStart.Invoke();
    }

    /// <summary>
    /// 掷骰子序列协程，处理完整的掷骰子流程
    /// </summary>
    /// <returns>协程枚举器</returns>
    IEnumerator RollSequence()
    {
        allowInput = false;
        OnRollJump.Invoke();

        roll = Random.Range(1, 11);

        yield return new WaitForSeconds(jumpDelay);

        OnRollDisplay.Invoke(roll);

        yield return new WaitForSeconds(resultDelay);

        isRolling = false;
        OnRollEnd.Invoke();

        yield return new WaitForSeconds(startMoveDelay);

        splineKnotAnimator.Animate(roll);

        OnMovementStart.Invoke(true);
        OnMovementUpdate.Invoke(roll);
        allowInput = true;
    }

    /// <summary>
    /// 设置是否允许输入
    /// </summary>
    /// <param name="allow">是否允许输入</param>
    public void AllowInput(bool allow)
    {
        allowInput = allow;
    }

    /// <summary>
    /// 跳跃输入处理，用于触发掷骰子或处理交叉点
    /// </summary>
    void OnJump()
    {
        if (!allowInput)
            return;


        if (splineKnotAnimator.isMoving)
            return;

        if (splineKnotAnimator.inJunction)
        {
            splineKnotAnimator.inJunction = false;
        }
        else
        {
            if (isRolling)
            {
                StartCoroutine(RollSequence());
            }
        }
    }

    /// <summary>
    /// 移动输入处理，用于在交叉点选择路径
    /// </summary>
    /// <param name="value">输入值</param>
    void OnMove(InputValue value)
    {
        if (!allowInput)
            return;

        if (value.Get<Vector2>().y != 0)
            splineKnotAnimator.AddToJunctionIndex(-(int)value.Get<Vector2>().y);
    }

    /// <summary>
    /// 取消输入处理，用于取消当前的掷骰子操作
    /// </summary>
    void OnCancel()
    {
        if (!allowInput)
            return;

        if (!isRolling)
            return;

        isRolling = false;

        if (FindAnyObjectByType<TurnUI>() != null)
        {
            FindAnyObjectByType<TurnUI>().StartPlayerTurn(this);
        }

        OnRollCancel.Invoke();
    }
}