using UnityEngine;

// The HUD is drawn at display resolution after this built-in pipeline pass.
[RequireComponent(typeof(Camera))]
public sealed class RetroPrint : MonoBehaviour
{
    [Range(180,1080)] public int lines=400;
    public IMovementStatus Movement { get; set; }
    float bloodRush;
    Material effect;

    void OnEnable() => effect=new Material(Resources.Load<Shader>("Print"));

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        effect.SetFloat("_Lines",lines);
        // The screen edges redden briefly during a dash.
        bloodRush=Movement!=null && Movement.Motion.Dashing ? 1 : Mathf.MoveTowards(bloodRush,0,Time.deltaTime*5);
        effect.SetFloat("_BloodRush",bloodRush);
        int w=Mathf.Max(1,source.width/4), h=Mathf.Max(1,source.height/4);
        var a=RenderTexture.GetTemporary(w,h,0);
        var b=RenderTexture.GetTemporary(w,h,0);
        try
        {
            a.filterMode=b.filterMode=FilterMode.Bilinear;
            Graphics.Blit(source,a,effect,0);
            effect.SetVector("_Axis",new Vector4(1.65f,0,0,0));
            Graphics.Blit(a,b,effect,1);
            effect.SetVector("_Axis",new Vector4(0,1.65f,0,0));
            Graphics.Blit(b,a,effect,1);
            effect.SetTexture("_Glow",a);
            Graphics.Blit(source,destination,effect,2);
        }
        finally
        {
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
        }
    }

    void OnDisable() => Destroy(effect);
}
