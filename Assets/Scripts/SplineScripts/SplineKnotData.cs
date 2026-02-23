using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;

/// <summary>
/// 螺旋路径节点数据组件，用于管理路径上特定节点的行为和属性
/// </summary>
public class SplineKnotData : MonoBehaviour
{
    /// <summary>
    /// 当前节点在螺旋路径中的索引位置
    /// </summary>
    public SplineKnotIndex knotIndex;

    /// <summary>
    /// 玩家着陆到此节点时触发的事件
    /// </summary>
    [HideInInspector] public UnityEvent<int> OnLand;

    /// <summary>
    /// 着陆此节点时玩家获得的硬币数量
    /// </summary>
    public int coinGain = 3;

    /// <summary>
    /// 是否暂停移动动画
    /// </summary>
    [SerializeField] private bool pauseMovement = false;

    /// <summary>
    /// 是否跳过步数计算
    /// </summary>
    [SerializeField] public bool skipStepCount = false;

    /// <summary>
    /// 是否为星形节点
    /// </summary>
    [SerializeField] private bool starKnot = false;

    [Header("Event")]
    /// <summary>
    /// 关联的空间事件对象
    /// </summary>
    [SerializeField]
    private SpaceEvent spaceEvent;

    private void OnValidate()
    {
        //gameObject.hideFlags = HideFlags.NotEditable;
    }

    /// <summary>
    /// 进入节点时的处理方法
    /// </summary>
    /// <param name="splineKnotAnimator">螺旋路径节点动画器</param>
    public void EnterKnot(SplineKnotAnimate splineKnotAnimator)
    {
        // 设置动画暂停状态
        splineKnotAnimator.Paused = pauseMovement;

        // 如果存在空间事件，则启动该事件
        if (spaceEvent != null)
            spaceEvent.StartEvent(splineKnotAnimator);
    }

    /// <summary>
    /// 玩家在此节点着陆时的处理方法
    /// </summary>
    /// <param name="playerStats">玩家统计数据</param>
    public void Land(PlayerStats playerStats)
    {
        // 给玩家增加硬币
        playerStats.AddCoins(coinGain);
        // 触发着陆事件
        OnLand.Invoke(coinGain);
    }
}