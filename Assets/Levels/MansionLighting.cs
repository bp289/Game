using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Depth-based lighting for the mansion, before RetroPrint and the weapon camera.</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
[ImageEffectAllowedInSceneView]
public sealed class MansionLighting : MonoBehaviour, IWeaponLighting
{
    [SerializeField] Light sun;
    [SerializeField] Shader shader;
    [SerializeField, Range(0, 2)] float contactShadows = 1;
    [SerializeField, Range(0, 2)] float moonbeams = 1;
    [SerializeField, Range(0, 2)] float haze = 1;
    [SerializeField, Range(0, 2)] float highlights = 1;

    Camera view;
    Material effect;
    RenderTexture lightDepth;
    Quaternion cachedRotation;
    bool requestedDepth;
    double nextRefresh;
    readonly System.Collections.Generic.Dictionary<Material, Shader> weaponMaterials = new();
    Shader weaponShader;
    Matrix4x4 worldToSun;
    float sunSpan;

    public void RegisterWeaponMaterial(Material material)
    {
        if (!weaponShader) weaponShader = Resources.Load<Shader>("MansionWeapon");
        weaponMaterials.TryAdd(material, material.shader);
    }

    public void UnregisterWeaponMaterial(Material material) => weaponMaterials.Remove(material);

    void RestoreWeaponPaint()
    {
        foreach (var pair in weaponMaterials)
            if (pair.Key && pair.Key.shader == weaponShader) pair.Key.shader = pair.Value;
    }

    // The overlay draws after this camera, including when the game is paused.
    // Bind this camera's map directly so other scenes and cameras stay independent.
    void LightWeapons(Vector3 direction, Color tint)
    {
        if (!weaponShader || !weaponShader.isSupported) return;
        foreach (var pair in weaponMaterials)
        {
            var mat = pair.Key;
            if (!mat) continue;
            if (mat.shader != weaponShader)
            {
                bool chambers = !mat.HasProperty("_MainTex");
                mat.shader = weaponShader;
                mat.SetFloat("_Chambers", chambers ? 1 : 0);
            }
            mat.SetTexture("_SunDepth", lightDepth);
            mat.SetMatrix("_WorldToSun", worldToSun);
            mat.SetFloat("_Span", sunSpan);
            mat.SetVector("_ToSun", direction);
            mat.SetColor("_SunTint", tint);
            mat.SetFloat("_Highlights", highlights);
        }
    }

    void OnEnable()
    {
        view = GetComponent<Camera>();
        requestedDepth = (view.depthTextureMode & DepthTextureMode.Depth) == 0;
        view.depthTextureMode |= DepthTextureMode.Depth;
    }

    void OnDisable()
    {
        RestoreWeaponPaint();
        if (view && requestedDepth) view.depthTextureMode &= ~DepthTextureMode.Depth;
        if (lightDepth) lightDepth.Release();
        Release(lightDepth);
        Release(effect);
        lightDepth = null;
        effect = null;
    }

    static void Release(Object resource)
    {
        if (!resource) return;
        if (Application.isPlaying) Destroy(resource);
        else DestroyImmediate(resource);
    }

    // The shafts, highlight mask and held models share this map. Unity draws the
    // real-time surface shadows. The architecture is stationary during play.
    void CacheSunDepth()
    {
        if (!lightDepth)
        {
            lightDepth = new RenderTexture(1536, 1536, 24, RenderTextureFormat.RFloat)
            {
                name = "Mansion sunlight depth",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
        }
        if (!lightDepth.IsCreated()) lightDepth.Create();
        cachedRotation = sun.transform.rotation;
        nextRefresh = Time.realtimeSinceStartupAsDouble + 0.5;

        var renderers = FindObjectsByType<MeshRenderer>();
        Bounds bounds = default;
        bool found = false;
        using var commands = new CommandBuffer { name = "Cache mansion sunlight" };
        commands.SetRenderTarget(lightDepth);
        commands.ClearRenderTarget(true, true, Color.white);
        foreach (var r in renderers)
        {
            if (!r.enabled || r.gameObject.scene != sun.gameObject.scene ||
                r.shadowCastingMode == ShadowCastingMode.Off ||
                (sun.cullingMask & view.cullingMask & (1 << r.gameObject.layer)) == 0 ||
                !r.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;

            if (!found) bounds = r.bounds;
            else bounds.Encapsulate(r.bounds);
            found = true;
            for (int i = 0; i < filter.sharedMesh.subMeshCount; i++)
                commands.DrawRenderer(r, effect, i, 0);
        }

        // The bounding sphere keeps the map aligned as the view turns.
        sunSpan = 2 * (bounds.extents.magnitude + 1);
        worldToSun = Matrix4x4.TRS(Vector3.one * .5f, Quaternion.Inverse(cachedRotation), Vector3.one / sunSpan)
            * Matrix4x4.Translate(-bounds.center);
        effect.SetMatrix("_WorldToSun", worldToSun);
        effect.SetFloat("_Span", sunSpan);
        Graphics.ExecuteCommandBuffer(commands);
        effect.SetTexture("_SunDepth", lightDepth);
    }

    [ImageEffectOpaque]
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!sun || !shader || !shader.isSupported || view.orthographic ||
            !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat))
        {
            RestoreWeaponPaint();
            Graphics.Blit(source, destination);
            return;
        }
        if (!effect || effect.shader != shader)
        {
            Release(effect);
            effect = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            nextRefresh = 0;
        }
        if (!lightDepth || !lightDepth.IsCreated() || cachedRotation != sun.transform.rotation ||
            nextRefresh == 0 || (!Application.isPlaying && Time.realtimeSinceStartupAsDouble >= nextRefresh))
            CacheSunDepth();

        var projection = view.projectionMatrix;
        effect.SetVector("_Frustum", new Vector4(1 / projection.m00, 1 / projection.m11, 0, 0));
        effect.SetMatrix("_EyeToWorld", view.transform.localToWorldMatrix);
        Vector3 direction = -sun.transform.forward;
        Color tint = sun.isActiveAndEnabled ? sun.color * sun.intensity : Color.black;
        effect.SetVector("_ToSun", direction);
        effect.SetColor("_SunTint", tint);
        LightWeapons(direction, tint);
        effect.SetVector("_Strength", new Vector4(contactShadows, moonbeams, haze, highlights));

        // Resolve only lighting at reduced resolution. Keep the original
        // point-sampled texture detail for the full-resolution composite.
        float scale = Mathf.Min(.65f, 640f / source.height);
        var lighting = RenderTexture.GetTemporary(Mathf.Max(1, Mathf.RoundToInt(source.width * scale)),
            Mathf.Max(1, Mathf.RoundToInt(source.height * scale)), 0, RenderTextureFormat.ARGBHalf);
        try
        {
            lighting.filterMode = FilterMode.Point;
            lighting.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(source, lighting, effect, 1);
            effect.SetTexture("_Lighting", lighting);
            Graphics.Blit(source, destination, effect, 2);
        }
        finally
        {
            RenderTexture.ReleaseTemporary(lighting);
        }
    }
}
