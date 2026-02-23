using UnityEngine;

/// <summary>
/// 表示一个空间事件类，继承自MonoBehaviour，用于处理与空间相关的事件逻辑
/// </summary>
public class SpaceEvent : MonoBehaviour
{
    /// <summary>
    /// 启动事件的方法，用于开始执行特定的动画或事件序列
    /// </summary>
    /// <param name="animator">用于控制路径节点动画的SplineKnotAnimate组件实例</param>
    /// <returns>无返回值</returns>
    virtual public void StartEvent(SplineKnotAnimate animator)
    {
    }
}