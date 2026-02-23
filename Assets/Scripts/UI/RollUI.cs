using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 骰子滚动UI控制器，负责显示玩家骰子滚动结果的文本界面
/// </summary>
public class RollUI : MonoBehaviour
{
    /// <summary>
    /// 玩家控制器引用
    /// </summary>
    public PlayerController player;

    /// <summary>
    /// 玩家骰子Transform引用
    /// </summary>
    public Transform playerDice;

    /// <summary>
    /// 滚动文本组件
    /// </summary>
    private TextMeshProUGUI rollTextMesh;

    /// <summary>
    /// 缩放缓动曲线
    /// </summary>
    public AnimationCurve scaleEase;

    [Header("Parameters")]
    /// <summary>
    /// 文本偏移量
    /// </summary>
    [SerializeField]
    private Vector3 textOffset;

    /// <summary>
    /// 跟随平滑度
    /// </summary>
    [SerializeField] private float followSmoothness = 5;

    /// <summary>
    /// 是否正在滚动状态
    /// </summary>
    private bool rolling = false;

    /// <summary>
    /// 初始化方法，在对象开始时设置文本组件并注册事件监听器
    /// </summary>
    void Start()
    {
        rollTextMesh = GetComponentInChildren<TextMeshProUGUI>();
        rollTextMesh.gameObject.SetActive(false);

        player.OnRollEnd.AddListener(OnRollEnd);
        player.OnRollDisplay.AddListener(OnRollUpdate);
        player.OnMovementStart.AddListener(OnMovementUpdate);
        player.OnMovementUpdate.AddListener(OnRollUpdate);
    }

    /// <summary>
    /// 当移动更新时的回调方法
    /// </summary>
    /// <param name="arg0">移动状态参数</param>
    private void OnMovementUpdate(bool arg0)
    {
        rolling = false;
    }

    /// <summary>
    /// 当组件启用时的回调方法，设置滚动状态为true
    /// </summary>
    private void OnEnable()
    {
        rolling = true;
    }

    /// <summary>
    /// 在每一帧最后执行，用于更新滚动文本的位置跟随效果
    /// 根据滚动状态决定跟随骰子位置或玩家位置加上偏移量
    /// </summary>
    private void LateUpdate()
    {
        // 计算移动混合值，用于平滑插值
        float movementBlend = Mathf.Pow(0.5f, Time.deltaTime * followSmoothness);

        // 根据滚动状态选择不同的跟随目标位置
        Vector3 screenPosition =
            Camera.main.WorldToScreenPoint(rolling ? playerDice.position : player.transform.position + textOffset);

        // 使用线性插值平滑地将文本位置移动到目标位置
        rollTextMesh.transform.position = Vector3.Lerp(rollTextMesh.transform.position, screenPosition, movementBlend);
    }

    /// <summary>
    /// 当骰子滚动更新时的回调方法，更新显示的数字
    /// </summary>
    /// <param name="roll">当前骰子点数</param>
    private void OnRollUpdate(int roll)
    {
        if (roll == 0)
            rollTextMesh.gameObject.SetActive(false);
        rollTextMesh.text = roll.ToString();
    }

    /// <summary>
    /// 当骰子滚动结束时的回调方法，显示动画效果
    /// </summary>
    private void OnRollEnd()
    {
        rollTextMesh.gameObject.SetActive(true);

        rollTextMesh.transform.DOComplete();
        rollTextMesh.transform.DOScale(0, .2f).From().SetEase(scaleEase);
    }
}