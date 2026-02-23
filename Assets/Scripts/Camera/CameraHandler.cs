using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 相机处理器，负责管理游戏中的相机切换和缩放功能
/// </summary>
public class CameraHandler : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private PlayerController playerController;

    [SerializeField] private SplineKnotAnimate splineKnotAnimator;
    [SerializeField] private CinemachineCamera defaultCamera;
    [SerializeField] private CinemachineCamera zoomCamera;
    [SerializeField] private CinemachineCamera junctionCamera;
    [SerializeField] private CinemachineCamera boardCamera;
    // [SerializeField] private Volume depthOfFieldVolume;

    [Header("States")] private bool isZoomed = false;

    /// <summary>
    /// 初始化相机处理器，设置组件引用和事件监听器
    /// </summary>
    private void Start()
    {
        splineKnotAnimator = playerController.GetComponent<SplineKnotAnimate>();

        playerController.OnRollStart.AddListener(OnRollStart);
        playerController.OnRollCancel.AddListener(OnRollCancel);
        playerController.OnMovementStart.AddListener(OnMovementStart);
        splineKnotAnimator.OnEnterJunction.AddListener(OnEnterJunction);
    }

    /// <summary>
    /// 处理进入交叉路口事件，调整相机优先级
    /// </summary>
    /// <param name="junction">是否进入交叉路口</param>
    private void OnEnterJunction(bool junction)
    {
        junctionCamera.Priority = junction ? 10 : -1;
    }

    /// <summary>
    /// 处理移动开始事件，根据移动状态执行缩放序列或取消缩放
    /// </summary>
    /// <param name="started">移动是否开始</param>
    private void OnMovementStart(bool started)
    {
        if (!started)
        {
            StartCoroutine(ZoomSequence());

            IEnumerator ZoomSequence()
            {
                playerController.AllowInput(false);
                ZoomCamera(true);
                yield return new WaitForSeconds(1.5f);
                ZoomCamera(false);
                playerController.AllowInput(true);
            }
        }
        else
        {
            ZoomCamera(false);
        }
    }


    /// <summary>
    /// 处理滚动开始事件，激活相机缩放
    /// </summary>
    private void OnRollStart()
    {
        ZoomCamera(true);
    }

    /// <summary>
    /// 处理滚动取消事件，取消相机缩放
    /// </summary>
    private void OnRollCancel()
    {
        ZoomCamera(false);
    }

    /// <summary>
    /// 更新方法，用于处理深度场效果（当前被注释）
    /// </summary>
    private void Update()
    {
        //depthOfFieldVolume.weight = Mathf.Lerp(depthOfFieldVolume.weight, isZoomed ? 1 : -1, 10 * Time.deltaTime);
    }

    /// <summary>
    /// 控制相机缩放状态
    /// </summary>
    /// <param name="zoom">是否启用缩放</param>
    public void ZoomCamera(bool zoom)
    {
        defaultCamera.Priority = zoom ? -1 : 1;
        zoomCamera.Priority = zoom ? 1 : -1;
        isZoomed = zoom;
    }

    /// <summary>
    /// 显示或隐藏棋盘相机视图
    /// </summary>
    /// <param name="showBoard">是否显示棋盘</param>
    public void ShowBoard(bool showBoard)
    {
        defaultCamera.Priority = showBoard ? -1 : 1;
        boardCamera.Priority = showBoard ? 1 : -1;
    }
}