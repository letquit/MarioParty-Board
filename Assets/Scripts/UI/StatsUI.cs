using TMPro;
using UnityEngine;

/// <summary>
/// 负责管理游戏界面中统计数据（星星数量和硬币数量）显示的UI组件
/// </summary>
public class StatsUI : MonoBehaviour
{
    /// <summary>
    /// 显示星星数量的文本组件
    /// </summary>
    [SerializeField] private TextMeshProUGUI starCount;

    /// <summary>
    /// 显示硬币数量的文本组件
    /// </summary>
    [SerializeField] private TextMeshProUGUI coinCount;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
    }
}