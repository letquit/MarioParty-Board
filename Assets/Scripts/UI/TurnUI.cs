using UnityEngine.Events;
using System.Collections;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// 管理游戏回合界面显示和交互的组件类
/// 负责处理玩家回合中的UI显示、相机偏移、统计数据更新等功能
/// </summary>
public class TurnUI : MonoBehaviour
{
    [SerializeField] private PlayerController currentPlayer;
    [SerializeField] private CanvasGroup actionsCanvasGroup;
    [SerializeField] private CanvasGroup rollCanvasGroup;
    [SerializeField] private CanvasGroup starPurchasCanvasGroup;

    [Header("Coin and Star References")] [SerializeField]
    private TextMeshProUGUI startCountLabel;

    [SerializeField] private TextMeshProUGUI coinCountLabel;

    [Header("States")] private bool isShowingBoard;

    [Header("Turn UI References")] [SerializeField]
    private Button diceButton;

    [SerializeField] private Button itemButton;
    [SerializeField] private Button boardButton;

    [Header("Star Purchase UI References")] [SerializeField]
    private Button starConfirmButton;

    public Button StarButton => starConfirmButton;
    [SerializeField] private Button starCancelButton;
    public Button CancelStarButton => starCancelButton;


    [Header("Overlay Camera Settings")] [SerializeField]
    private CinemachineCameraOffset overlayCameraOffset;

    private Vector3 originalCameraOffset;
    [SerializeField] private float disableCameraOffset;

    private GameObject lastSelectedButton;
    private PlayerStats currentPlayerStats;


    /// <summary>
    /// 初始化组件并设置初始状态
    /// 设置画布组透明度、按钮事件监听器、保存原始相机偏移等
    /// </summary>
    void Awake()
    {
        actionsCanvasGroup.alpha = 0;
        diceButton.onClick.AddListener(OnDiceButtonSelect);
        boardButton.onClick.AddListener(OnBoardButtonSelect);
        originalCameraOffset = overlayCameraOffset.Offset;
        lastSelectedButton = diceButton.gameObject;
        currentPlayerStats = currentPlayer.GetComponent<PlayerStats>();
        currentPlayerStats.OnInitialize.AddListener(UpdatePlayerStats);
        currentPlayerStats.OnAnimation.AddListener(StatAnimation);

        StartPlayerTurn(currentPlayer);

        EventSystem.current.GetComponent<InputSystemUIInputModule>().cancel.action.performed += CancelPerformed;
    }

    /// <summary>
    /// 执行硬币数量动画效果
    /// </summary>
    /// <param name="coinCount">当前硬币数量</param>
    private void StatAnimation(int coinCount)
    {
        coinCountLabel.text = coinCount.ToString();
    }

    /// <summary>
    /// 更新玩家统计数据到UI显示
    /// 将星星和硬币数量同步到对应的文本标签
    /// </summary>
    private void UpdatePlayerStats()
    {
        startCountLabel.text = currentPlayerStats.Stars.ToString();
        coinCountLabel.text = currentPlayerStats.Coins.ToString();
    }

    /// <summary>
    /// 开始指定玩家的回合
    /// 设置当前玩家并显示相应的UI界面
    /// </summary>
    /// <param name="player">开始回合的玩家控制器</param>
    public void StartPlayerTurn(PlayerController player)
    {
        currentPlayer = player;
        ShowUI(true);
    }

    /// <summary>
    /// 处理骰子按钮点击事件
    /// 准备玩家进行掷骰操作并隐藏UI界面
    /// </summary>
    private void OnDiceButtonSelect()
    {
        lastSelectedButton = diceButton.gameObject;
        currentPlayer.PrepareToRoll();
        ShowUI(false);
    }

    /// <summary>
    /// 处理棋盘按钮点击事件
    /// 切换到棋盘视图模式
    /// </summary>
    private void OnBoardButtonSelect()
    {
        lastSelectedButton = boardButton.gameObject;
        SetBoardView(true);
    }

    /// <summary>
    /// 设置棋盘视图的显示状态
    /// 控制相机处理器显示或隐藏棋盘，并相应地显示或隐藏UI
    /// </summary>
    /// <param name="view">是否显示棋盘视图</param>
    void SetBoardView(bool view)
    {
        if (FindAnyObjectByType<CameraHandler>() != null)
        {
            FindAnyObjectByType<CameraHandler>().ShowBoard(view);
            ShowUI(!view);
            isShowingBoard = view;
        }
    }

    /// <summary>
    /// 显示或隐藏UI界面
    /// 包括相机偏移动画和画布组淡入淡出效果
    /// </summary>
    /// <param name="show">是否显示UI</param>
    void ShowUI(bool show)
    {
        DOVirtual.Float(show ? disableCameraOffset : 0, show ? 0 : disableCameraOffset, .4f, CameraOffset);
        actionsCanvasGroup.DOFade(show ? 1 : 0, .3f);

        StartCoroutine(EventSystemSelectionDelay());

        IEnumerator EventSystemSelectionDelay()
        {
            yield return new WaitForSeconds(show ? .3f : 0);
            EventSystem.current.SetSelectedGameObject(show ? lastSelectedButton : null);
        }
    }

    /// <summary>
    /// 处理取消输入事件
    /// 当处于棋盘视图时，执行取消操作会关闭棋盘视图
    /// </summary>
    /// <param name="context">输入动作回调上下文</param>
    private void CancelPerformed(InputAction.CallbackContext context)
    {
        if (isShowingBoard)
        {
            SetBoardView(false);
        }
    }


    /// <summary>
    /// 设置相机偏移量
    /// 根据传入的x值调整相机偏移位置
    /// </summary>
    /// <param name="x">相机偏移的x轴数值</param>
    void CameraOffset(float x)
    {
        overlayCameraOffset.Offset = originalCameraOffset + new Vector3(x, 0, 0);
    }

    /// <summary>
    /// 淡入或淡出掷骰文本
    /// 控制掷骰相关UI元素的透明度变化
    /// </summary>
    /// <param name="fadeText">是否淡出文本（true为淡出，false为淡入）</param>
    public void FadeRollText(bool fadeText)
    {
        rollCanvasGroup.DOFade(fadeText ? 0 : 1, .3f);
    }

    /// <summary>
    /// 显示或隐藏星星购买UI
    /// 控制星星购买界面的显示状态和焦点管理
    /// </summary>
    /// <param name="show">是否显示星星购买UI</param>
    public void ShowStarPurchaseUI(bool show)
    {
        //FadeRollText(show);
        starPurchasCanvasGroup.DOFade(show ? 1 : 0, .2f);
        if (show)
            EventSystem.current.SetSelectedGameObject(starConfirmButton.gameObject);
        else
            EventSystem.current.SetSelectedGameObject(null);
    }
}