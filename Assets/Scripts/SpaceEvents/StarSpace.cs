using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 星星空间事件类，处理星星购买相关的游戏逻辑
/// </summary>
public class StarSpace : SpaceEvent
{
    private CameraHandler cameraHandler;
    private TurnUI turnUI;
    private PlayableDirector starTimelineDirector;
    private SplineKnotAnimate currentSplineKnotAnimator;


    [SerializeField] private int starCost = 20;
    [SerializeField] private Transform starTransform;

    /// <summary>
    /// 初始化组件和事件监听器
    /// </summary>
    private void Start()
    {
        cameraHandler = FindAnyObjectByType<CameraHandler>();
        turnUI = FindAnyObjectByType<TurnUI>();
        starTimelineDirector = FindAnyObjectByType<PlayableDirector>();

        turnUI.StarButton.onClick.AddListener(OnStarBuyClick);
        turnUI.CancelStarButton.onClick.AddListener(OnStarCancel);
    }

    /// <summary>
    /// 处理取消星星购买的回调函数
    /// 恢复动画播放状态并隐藏星星相关UI
    /// </summary>
    private void OnStarCancel()
    {
        currentSplineKnotAnimator.Paused = false;
        FocusOnStar(false);
        turnUI.FadeRollText(false);
    }

    /// <summary>
    /// 处理星星购买按钮点击的回调函数
    /// 执行购买逻辑和星星获取动画序列
    /// </summary>
    private void OnStarBuyClick()
    {
        //Get Current Player, this would need to be adjusted with multiplayer
        // TODO: multiplayer or singleplayer
        PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();
        if (playerStats.Coins < starCost)
            return;


        StartCoroutine(StarSequence());

        /// <summary>
        /// 执行星星购买动画序列的协程
        /// 包括扣费、播放动画、增加星星等步骤
        /// </summary>
        IEnumerator StarSequence()
        {
            playerStats.AddCoins(-starCost);
            playerStats.UpdateStats();

            cameraHandler.ZoomCamera(false);
            turnUI.ShowStarPurchaseUI(false);
            starTransform.DOScale(0, .1f);
            starTimelineDirector.Play();

            // 等待时间轴播放完成
            yield return new WaitUntil(() => starTimelineDirector.state == PlayState.Paused);

            playerStats.AddStars(1);
            playerStats.UpdateStats();

            FocusOnStar(false);
            starTransform.DOScale(1, .5f).SetEase(Ease.OutBack);
            currentSplineKnotAnimator.Paused = false;
            turnUI.FadeRollText(false);
        }
    }

    /// <summary>
    /// 开始星星空间事件
    /// </summary>
    /// <param name="animator">当前 spline 动画器</param>
    public override void StartEvent(SplineKnotAnimate animator)
    {
        base.StartEvent(animator);
        currentSplineKnotAnimator = animator;
        FocusOnStar(true);
        turnUI.FadeRollText(true);
    }

    /// <summary>
    /// 控制相机聚焦到星星的显示效果
    /// </summary>
    /// <param name="focus">是否聚焦到星星</param>
    public void FocusOnStar(bool focus)
    {
        FindAnyObjectByType<CameraHandler>().ZoomCamera(focus);
        turnUI.ShowStarPurchaseUI(focus);

        // 根据聚焦状态调整动画对象的朝向
        if (focus)
            currentSplineKnotAnimator.transform.GetChild(0).DOLookAt(starTransform.position, .5f, AxisConstraint.Y);
        else
            currentSplineKnotAnimator.transform.GetChild(0).DOLocalRotate(Vector3.zero, .3f);
    }
}