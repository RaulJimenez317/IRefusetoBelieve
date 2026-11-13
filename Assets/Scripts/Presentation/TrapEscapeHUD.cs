using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Radial view of the existing continuous five-second hold. No independent timer.</summary>
[DefaultExecutionOrder(250)]
public sealed class TrapEscapeHUD : MonoBehaviour
{
    private SurvivorRestraint restraint;private SurvivorInput input;
    private GameObject root;private Image fill;private TMP_Text percent;
    private Sprite ring;private Texture2D ringTexture;
    public float DisplayedFraction=>fill!=null?fill.fillAmount:0;
    public bool Visible=>root!=null&&root.activeSelf;
    private void Awake(){restraint=GetComponent<SurvivorRestraint>();input=GetComponent<SurvivorInput>();}
    private void Update()
    {
        var online=GetComponent<OnlineActor>();
        bool show=restraint!=null&&restraint.IsTrapped&&input!=null&&(input.enabled||online!=null&&online.Object!=null&&online.Object.IsValid&&online.HasInputAuthority);
        if(show&&root==null)Build();
        if(root==null)return;root.SetActive(show);if(!show)return;
        fill.fillAmount=Mathf.Clamp01(restraint.Progress/TrapEscapeState.Duration);
        percent.text=Mathf.RoundToInt(fill.fillAmount*100)+"%";
    }
    private void Build()
    {
        root=new GameObject("Trap escape Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=25;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        ringTexture=new Texture2D(128,128,TextureFormat.RGBA32,false);var pixels=new Color[128*128];
        for(int y=0;y<128;y++)for(int x=0;x<128;x++){float r=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(64,64));float a=Mathf.Clamp01((r-48)/2)*Mathf.Clamp01((62-r)/2);pixels[y*128+x]=new Color(1,1,1,a);}
        ringTexture.SetPixels(pixels);ringTexture.Apply();ring=Sprite.Create(ringTexture,new Rect(0,0,128,128),Vector2.one*.5f);
        var group=Node(root.transform,"Release medallion",Vector2.zero,new Vector2(310,175));group.anchorMin=group.anchorMax=new Vector2(.5f,0);group.anchoredPosition=new Vector2(0,240);
        var backing=Node(group,"Dark seal",Vector2.zero,new Vector2(108,108)).gameObject.AddComponent<Image>();backing.sprite=ring;backing.color=new Color(.06f,.045f,.045f,.88f);backing.raycastTarget=false;
        var background=Node(group,"Iron ring",Vector2.zero,new Vector2(102,102)).gameObject.AddComponent<Image>();background.sprite=ring;background.color=new Color32(75,62,54,255);background.raycastTarget=false;
        fill=Node(group,"Release progress",Vector2.zero,new Vector2(102,102)).gameObject.AddComponent<Image>();fill.sprite=ring;fill.color=new Color32(206,166,97,255);fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Radial360;fill.fillOrigin=2;fill.fillClockwise=true;fill.raycastTarget=false;
        percent=Text(group,"0%",22,Vector2.zero,new Vector2(80,36));
        Text(group,"ATRAPADO",18,new Vector2(0,70),new Vector2(280,30)).color=new Color32(221,133,133,255);
        Text(group,"Mantén clic izquierdo para liberarte",16,new Vector2(0,-72),new Vector2(305,42));
    }
    private TMP_Text Text(Transform parent,string value,int size,Vector2 position,Vector2 bounds)
    {
        var t=Node(parent,value,position,bounds).gameObject.AddComponent<TextMeshProUGUI>();t.text=value;t.font=MansionRoundUI.Instance!=null&&MansionRoundUI.Instance.theme!=null?MansionRoundUI.Instance.theme.body:TMP_Settings.defaultFontAsset;t.fontSize=size;t.color=Color.white;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;
        var shadow=t.gameObject.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(1,-1);return t;
    }
    private static RectTransform Node(Transform parent,string name,Vector2 position,Vector2 size){var node=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();node.SetParent(parent,false);node.anchorMin=node.anchorMax=new Vector2(.5f,.5f);node.anchoredPosition=position;node.sizeDelta=size;return node;}
    private void OnDestroy(){if(ring!=null)Destroy(ring);if(ringTexture!=null)Destroy(ringTexture);}
}
