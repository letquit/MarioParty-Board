using UnityEngine;

/// <summary>
/// 眼睛处理器类，用于管理和修改角色眼睛的表情
/// </summary>
public class EyeHandler : MonoBehaviour
{
    [SerializeField] private Renderer jammoRenderer;
    private Material eyeMaterialInstance;

    /// <summary>
    /// 初始化方法，在游戏对象启动时创建眼睛材质实例并应用到渲染器
    /// </summary>
    private void Start()
    {
        // 创建眼睛材质的新实例以避免影响其他对象的材质
        eyeMaterialInstance = new Material(jammoRenderer.sharedMaterials[1]);

        // 将新创建的眼睛材质实例应用到渲染器的第二个材质槽位
        Material[] materials = jammoRenderer.materials;
        materials[1] = eyeMaterialInstance;
        jammoRenderer.materials = materials;
    }

    /// <summary>
    /// 修改眼睛表情的方法
    /// </summary>
    /// <param name="type">眼睛表情类型，可选值包括"happy"、"sad"、"default"</param>
    public void ModifyEyes(string type)
    {
        // 检查眼睛材质实例是否已初始化
        if (eyeMaterialInstance == null)
        {
            Debug.LogError("Eye material instance not initialized!");
            return;
        }

        // 根据表情类型设置纹理偏移量
        Vector2 offset = Vector2.zero;
        switch (type)
        {
            case "happy":
                offset = new Vector2(.33f, 0);
                break;
            case "sad":
                offset = new Vector2(0, -.33f);
                break;
            case "default":
                offset = Vector2.zero;
                break;
        }

        // 应用纹理偏移到眼睛材质的主纹理
        eyeMaterialInstance.SetTextureOffset("_MainTex", offset);
    }
}