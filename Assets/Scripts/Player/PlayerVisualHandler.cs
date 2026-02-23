using UnityEngine;
using DG.Tweening;
using UnityEngine.Splines;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Animations.Rigging;
using Unity.Cinemachine;

/// <summary>
/// 玩家视觉处理器，负责处理玩家模型的动画、骰子旋转、粒子效果等视觉表现
/// </summary>
public class PlayerVisualHandler : MonoBehaviour
{
    private Animator animator;
    private PlayerController playerController;
    private PlayerStats playerStats;
    private SplineKnotAnimate splineKnotAnimator;
    private SplineKnotInstantiate splineKnotData;

    [Header("References")] [SerializeField]
    private Transform playerModel;

    [SerializeField] private Transform playerDice;
    [SerializeField] private Transform junctionVisual;
    [SerializeField] private Transform junctionArrowPrefab;
    private List<GameObject> junctionList;

    [Header("JumpParameters")] [SerializeField]
    private Color selectedJunctionColor;

    [SerializeField] private Color defaultJunctionColor;


    [Header("Jump Parameters")] [SerializeField]
    private int jumpPower = 1;

    [SerializeField] private float jumpDuration = .2f;

    [Header("Dice Parameters")] public float rotationSpeed = 360f;
    public float tiltAmplitude = 15f;
    public float tiltFrequency = 2f;
    private float tiltTime = 0f;
    [SerializeField] private float numberAnimationSpeed = .15f;
    private TextMeshPro[] numberLabels;

    [Header("States")] private bool diceSpinning;

    [Header("Dynamic Animation")] [SerializeField]
    private Rig headRig;

    [Header("Particles")] [SerializeField] private ParticleSystem coinGainParticle;
    [SerializeField] private ParticleSystem coinLossParticle;
    [SerializeField] private ParticleSystem diceHitParticle;
    [SerializeField] private ParticleSystem diceResultParticle;
    private float particleRepeatInterval;


    /// <summary>
    /// 初始化组件并订阅相关事件
    /// </summary>
    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        playerController = GetComponentInParent<PlayerController>();
        playerStats = GetComponentInParent<PlayerStats>();
        splineKnotAnimator = GetComponentInParent<SplineKnotAnimate>();
        numberLabels = GetComponentsInChildren<TextMeshPro>();
        playerDice.gameObject.SetActive(false);
        if (FindAnyObjectByType<SplineKnotInstantiate>() != null)
            splineKnotData = FindAnyObjectByType<SplineKnotInstantiate>();
        particleRepeatInterval = coinGainParticle.emission.GetBurst(0).repeatInterval;

        // 订阅玩家控制器的各种事件
        playerController.OnRollStart.AddListener(OnRollStart);
        playerController.OnRollJump.AddListener(OnRollJump);
        playerController.OnRollCancel.AddListener(OnRollCancel);
        playerController.OnRollDisplay.AddListener(OnRollDisplay);
        playerController.OnRollEnd.AddListener(OnRollEnd);
        playerController.OnMovementStart.AddListener(OnMovementStart);

        // 订阅路径节点动画器的相关事件
        splineKnotAnimator.OnEnterJunction.AddListener(OnEnterJunction);
        splineKnotAnimator.OnJunctionSelection.AddListener(OnJunctionSelection);
        splineKnotAnimator.OnKnotLand.AddListener(OnKnotLand);
    }

    /// <summary>
    /// 处理骰子开始滚动的视觉效果
    /// </summary>
    private void OnRollStart()
    {
        transform.DOLookAt(Camera.main.transform.position, .35f, AxisConstraint.Y);

        DOVirtual.Float(0, 1, .4f, SetHeadWeight);

        diceSpinning = true;

        StartCoroutine(RandomDiceNumberCoroutine());

        playerDice.gameObject.SetActive(true);
        playerDice.DOScale(0, .3f).From();
    }

    /// <summary>
    /// 处理骰子滚动取消的视觉效果
    /// </summary>
    private void OnRollCancel()
    {
        DOVirtual.Float(1, 0, .4f, SetHeadWeight);
        diceSpinning = false;
        playerDice.DOComplete();
        playerDice.DOScale(0, .12f).OnComplete(() =>
        {
            playerDice.gameObject.SetActive(false);
            playerDice.transform.localScale = Vector3.one;
        });
    }

    /// <summary>
    /// 处理骰子跳跃的视觉效果
    /// </summary>
    private void OnRollJump()
    {
        playerModel.DOComplete();
        playerModel.DOJump(transform.position, jumpPower, 1, jumpDuration);
        animator.SetTrigger("RollJump");
    }

    /// <summary>
    /// 显示骰子结果的视觉效果
    /// </summary>
    /// <param name="roll">骰子点数</param>
    private void OnRollDisplay(int roll)
    {
        diceHitParticle.Play();
        if (diceHitParticle.GetComponent<CinemachineImpulseSource>() != null)
            diceHitParticle.GetComponent<CinemachineImpulseSource>().GenerateImpulse();
        playerDice.DOComplete();
        diceSpinning = false;
        SetDiceNumber(roll);
        playerDice.transform.eulerAngles = Vector3.zero;
        Vector3 diceLocalPos = playerDice.localPosition;
        playerDice.DOLocalJump(diceLocalPos, .8f, 1, .25f);
        playerDice.DOPunchScale(Vector3.one / 4, .3f, 10, 1);
    }


    /// <summary>
    /// 处理骰子滚动结束的视觉效果
    /// </summary>
    private void OnRollEnd()
    {
        playerDice.gameObject.SetActive(false);
        diceResultParticle.Play();
    }

    /// <summary>
    /// 处理移动开始的视觉效果
    /// </summary>
    /// <param name="movement">是否开始移动</param>
    private void OnMovementStart(bool movement)
    {
        if (movement)
        {
            DOVirtual.Float(1, 0, .2f, SetHeadWeight);
            transform.DOLocalRotate(Vector3.zero, .3f);
        }
        else
        {
            transform.DOLookAt(Camera.main.transform.position, .35f, AxisConstraint.Y);
        }
    }

    /// <summary>
    /// 设置头部权重
    /// </summary>
    /// <param name="headWeight">头部权重值</param>
    void SetHeadWeight(float headWeight)
    {
        headRig.weight = headWeight;
    }

    /// <summary>
    /// 处理到达路径节点时的视觉效果，包括硬币增减动画
    /// </summary>
    /// <param name="index">路径节点索引</param>
    private void OnKnotLand(SplineKnotIndex index)
    {
        SplineKnotData data = splineKnotData.splineDatas[index.Spline].knots[index.Knot];

        short count = (short)(data.coinGain > 0 ? 1 : Mathf.Clamp(Mathf.Abs(data.coinGain), 0, playerStats.Coins));
        int cycle = data.coinGain > 0 ? Mathf.Abs(data.coinGain) : 1;
        ParticleSystem.Burst burst =
            new ParticleSystem.Burst(0, count, count, cycle, particleRepeatInterval / Mathf.Sqrt(count));
        coinGainParticle.emission.SetBurst(0, burst);
        coinLossParticle.emission.SetBurst(0, burst);
        int animationRepetition = coinGainParticle.emission.GetBurst(0).cycleCount;
        bool firstAnimation = true;


        if (data.coinGain > 0)
        {
            coinGainParticle.Play();
            StartCoroutine(StatUpdateCoroutine());
        }
        else if (data.coinGain < 0)
        {
            coinLossParticle.Play();
            StartCoroutine(DelayCoroutine());

            IEnumerator DelayCoroutine()
            {
                yield return new WaitForSeconds(.15f);
                playerStats.UpdateStats();
            }
        }

        // 根据硬币增减设置相应的表情动画
        animator.SetTrigger(data.coinGain > 0 ? "Happy" : "Sad");

        IEnumerator StatUpdateCoroutine()
        {
            animationRepetition--;
            yield return new WaitForSeconds(firstAnimation
                ? coinGainParticle.main.startLifetime.constant
                : coinGainParticle.emission.GetBurst(0).repeatInterval);
            firstAnimation = false;
            playerStats.CoinAnimation(data.coinGain > 0 ? 1 : -1);
            if (animationRepetition > 0)
                StartCoroutine(StatUpdateCoroutine());
        }
    }

    /// <summary>
    /// 处理进入交叉路口的视觉效果
    /// </summary>
    /// <param name="junction">是否进入交叉路口</param>
    private void OnEnterJunction(bool junction)
    {
        animator.SetBool("InJunction", junction);

        if (!junction)
        {
            foreach (GameObject go in junctionList)
            {
                go.transform.DOComplete();
                go.transform.GetChild(0).DOComplete();
                Destroy(go);
            }

            return;
        }
        else
        {
        }

        junctionList = new List<GameObject>();
        junctionVisual.DOComplete();
        junctionVisual.DOScale(0, .2f).From().SetEase(Ease.OutBack);
        for (int i = 0; i < splineKnotAnimator.walkableKnots.Count; i++)
        {
            GameObject junctionObject = Instantiate(junctionArrowPrefab.gameObject, junctionVisual);
            junctionList.Add(junctionObject);
            junctionObject.transform.LookAt(splineKnotAnimator.GetJunctionPathPosition(i), transform.up);
        }
    }


    /// <summary>
    /// 处理交叉路口选择的视觉效果
    /// </summary>
    /// <param name="junctionIndex">选中的交叉路口索引</param>
    private void OnJunctionSelection(int junctionIndex)
    {
        for (int i = 0; i < junctionList.Count; i++)
        {
            if (i != junctionIndex)
            {
                junctionList[i].GetComponentInChildren<Renderer>().material.color = defaultJunctionColor;
                junctionList[i].transform.GetChild(0).DOComplete();
                junctionList[i].transform.GetChild(0).DOScale(.2f, .2f);
            }
        }

        junctionList[junctionIndex].GetComponentInChildren<Renderer>().material.color = selectedJunctionColor;
        junctionList[junctionIndex].transform.DOComplete();
        junctionList[junctionIndex].transform.DOPunchScale(Vector3.one / 4, .3f, 10, 1);
        junctionList[junctionIndex].transform.GetChild(0).DOComplete();
        junctionList[junctionIndex].transform.GetChild(0).DOScale(.8f, .3f).SetEase(Ease.OutBack);
    }


    /// <summary>
    /// 更新动画混合和骰子旋转
    /// </summary>
    void Update()
    {
        float speed = splineKnotAnimator.isMoving ? 1 : 0;
        speed = splineKnotAnimator.Paused ? 0 : speed;
        float fadeSpeed = splineKnotAnimator.isMoving ? .1f : .05f;

        animator.SetFloat("Blend", speed, fadeSpeed, Time.deltaTime);

        if (!diceSpinning)
            return;

        SpinDice();
    }

    /// <summary>
    /// 执行骰子旋转动画
    /// </summary>
    void SpinDice()
    {
        playerDice.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

        tiltTime += Time.deltaTime * tiltFrequency;
        float tiltAngle = Mathf.Sin(tiltTime) * tiltAmplitude;

        playerDice.rotation = Quaternion.Euler(tiltAngle, playerDice.rotation.eulerAngles.y, 0);
    }

    /// <summary>
    /// 随机更新骰子数字的协程
    /// </summary>
    /// <returns>协程迭代器</returns>
    IEnumerator RandomDiceNumberCoroutine()
    {
        if (diceSpinning == false)
            yield break;

        int num = Random.Range(1, 11);
        SetDiceNumber(num);
        yield return new WaitForSeconds(numberAnimationSpeed);
        StartCoroutine(RandomDiceNumberCoroutine());
    }

    /// <summary>
    /// 设置骰子显示的数字
    /// </summary>
    /// <param name="value">要显示的数字</param>
    public void SetDiceNumber(int value)
    {
        foreach (TextMeshPro p in numberLabels)
        {
            p.text = value.ToString();
        }
    }
}