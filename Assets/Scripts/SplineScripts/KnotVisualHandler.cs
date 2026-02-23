using DG.Tweening;
using UnityEngine;

/// <summary>
/// 负责处理绳结视觉效果的组件类
/// </summary>
public class KnotVisualHandler : MonoBehaviour
{
    private SplineKnotData knotData;
    private Renderer knotRenderer;

    private Color originalEmissionColor;
    private Color landEmissionColor;
    [SerializeField] private float glowIntensity = 2;
    [SerializeField] private float glowDelay = .2f;


    /// <summary>
    /// 初始化组件，获取相关数据和渲染器，并设置发光颜色
    /// </summary>
    void Start()
    {
        knotData = GetComponentInParent<SplineKnotData>();
        knotRenderer = GetComponentInChildren<Renderer>();

        // 计算原始发射颜色和着陆时的发射颜色
        originalEmissionColor = knotRenderer.materials[1].color;
        float factor = Mathf.Pow(2, glowIntensity);
        landEmissionColor = new Color(originalEmissionColor.r * factor, originalEmissionColor.g * factor,
            originalEmissionColor.b * factor);

        knotData.OnLand.AddListener(OnLand);
    }

    /// <summary>
    /// 当绳结着陆时触发的回调函数，执行发光动画效果
    /// </summary>
    /// <param name="coinGain">获得的硬币数量</param>
    private void OnLand(int coinGain)
    {
        // 执行发光动画：先变为高亮颜色，然后恢复原色，带有延迟效果
        knotRenderer.materials[1].DOColor(landEmissionColor, .4f)
            .OnComplete(() => knotRenderer.materials[1].DOColor(originalEmissionColor, .4f)).SetDelay(glowDelay);
    }
}