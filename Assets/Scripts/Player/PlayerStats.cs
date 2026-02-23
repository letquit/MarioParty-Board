using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 玩家统计数据管理类，负责管理玩家的金币和星星数量
/// </summary>
public class PlayerStats : MonoBehaviour
{
    [SerializeField] private int coins;
    public int Coins => coins;
    [SerializeField] private int stars;
    public int Stars => stars;
    public int coinsBeforeChange;

    [HideInInspector] public UnityEvent OnInitialize;
    [HideInInspector] public UnityEvent<int> OnAnimation;

    private void Start()
    {
        OnInitialize.Invoke();
        coinsBeforeChange = coins;
    }

    /// <summary>
    /// 添加指定数量的金币到玩家账户
    /// </summary>
    /// <param name="amount">要添加的金币数量</param>
    public void AddCoins(int amount)
    {
        coinsBeforeChange = coins;
        coins += amount;
        coins = Mathf.Clamp(coins, 0, 999);
    }

    /// <summary>
    /// 添加指定数量的星星到玩家账户
    /// </summary>
    /// <param name="amount">要添加的星星数量</param>
    public void AddStars(int amount)
    {
        stars += amount;
        stars = Mathf.Clamp(stars, 0, 999);
    }

    /// <summary>
    /// 触发金币动画效果
    /// </summary>
    /// <param name="value">用于动画计算的数值</param>
    public void CoinAnimation(int value)
    {
        coinsBeforeChange += value;
        OnAnimation.Invoke(coinsBeforeChange);
    }

    /// <summary>
    /// 更新玩家统计数据，重新初始化并记录当前金币数量
    /// </summary>
    public void UpdateStats()
    {
        OnInitialize.Invoke();
        coinsBeforeChange = coins;
    }
}