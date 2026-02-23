using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;

/// <summary>
/// 按钮美化组件，提供按钮选中和取消选中的视觉效果
/// 实现Unity事件系统中的选中和取消选中接口
/// </summary>
public class ButtonPolish : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    private RectTransform rectTransform;
    private Vector2 originalRectPos;
    [SerializeField] private Vector2 offset;
    [SerializeField] private TextMeshProUGUI buttonText;
    [SerializeField] private Color textSelectionColor;
    private Color originalSelectionColor;

    /// <summary>
    /// 当按钮被取消选中时调用的方法
    /// 将按钮位置和文本颜色恢复到原始状态
    /// </summary>
    /// <param name="eventData">事件数据，包含触发事件的相关信息</param>
    public void OnDeselect(BaseEventData eventData)
    {
        // 将按钮位置动画恢复到原始位置
        rectTransform.DOAnchorPos(originalRectPos, .3f).SetEase(Ease.OutBack);
        if (buttonText != null)
        {
            // 恢复文本颜色到原始颜色
            buttonText.color = originalSelectionColor;
        }
    }

    /// <summary>
    /// 当按钮被选中时调用的方法
    /// 触发按钮的视觉反馈效果，包括缩放震动和位置偏移
    /// </summary>
    /// <param name="eventData">事件数据，包含触发事件的相关信息</param>
    public void OnSelect(BaseEventData eventData)
    {
        // 完成当前所有动画并应用缩放震动效果
        transform.DOComplete();
        transform.DOShakeScale(.2f, .2f, 10, 90, true);

        // 将按钮位置移动到偏移后的位置
        rectTransform.DOAnchorPos(originalRectPos + offset, .3f).SetEase(Ease.OutBack);
        if (buttonText != null)
        {
            // 更改文本颜色为选中状态颜色
            buttonText.color = textSelectionColor;
        }
    }

    /// <summary>
    /// 初始化组件，在游戏对象启动时设置初始状态
    /// 获取必要的组件引用并保存原始状态值
    /// </summary>
    void Start()
    {
        // 获取RectTransform组件用于位置操作
        rectTransform = GetComponent<RectTransform>();
        // 保存按钮的原始锚点位置
        originalRectPos = rectTransform.anchoredPosition;
        if (buttonText != null)
        {
            // 保存文本的原始颜色以便后续恢复
            originalSelectionColor = buttonText.color;
        }
    }
}