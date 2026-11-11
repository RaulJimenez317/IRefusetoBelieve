using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class PresentationUpgradeSetup
{
    [MenuItem("Tools/Presentation Upgrade/0 Audit Assets")]
    public static void Audit()
    {
        var log=new StringBuilder();
        foreach(var path in Directory.GetFiles("Assets/Music","*.mp3").OrderBy(x=>x))
        {
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);if(clip==null)continue;
            int frames=Mathf.Min(clip.samples,clip.frequency*120);var samples=new float[frames*clip.channels];bool readable=clip.loadType!=AudioClipLoadType.Streaming&&clip.GetData(samples,0);
            float peak=0;double square=0;foreach(float sample in samples){peak=Mathf.Max(peak,Mathf.Abs(sample));square+=sample*sample;}
            log.AppendLine(Path.GetFileName(path)+" seconds="+clip.length+" channels="+clip.channels+" peak="+peak+" rms="+Math.Sqrt(square/Math.Max(1,samples.Length))+" readable="+readable);
        }
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Prefab);var attack=prefab.GetComponent<MonsterAttack>();
        var serialized=new SerializedObject(attack);var clipRef=(AnimationClip)serialized.FindProperty("attackClip").objectReferenceValue;
        log.AppendLine("Monster swing reference="+clipRef+" duration="+clipRef.length);
        var animator=prefab.GetComponentInChildren<Animator>();foreach(var clip in animator.runtimeAnimatorController.animationClips.Distinct())log.AppendLine("Monster Animator clip="+clip.name+" duration="+clip.length);
        Directory.CreateDirectory("Logs/PresentationUpgrade");File.WriteAllText("Logs/PresentationUpgrade/Audit.txt",log.ToString());Debug.Log("Presentation asset audit ready");
    }
    [MenuItem("Tools/Presentation Upgrade/1 Prepare UI Art")]
    public static void Art()
    {
        const string directory="Assets/Images/UI/Pause";Directory.CreateDirectory(directory);
        var source=new Texture2D(2,2);source.LoadImage(File.ReadAllBytes("Assets/Images/Continuar.jpg"));var input=source.GetPixels();int w=source.width,h=source.height;
        for(int state=0;state<2;state++)
        {
            int top=h,bottom=0,left=w,right=0;for(int y=state*h/2;y<(state+1)*h/2;y++)for(int x=0;x<w;x++)
            {var c=input[(h-1-y)*w+x];if(c.r>.8f&&c.g>.8f&&c.b>.8f){top=Math.Min(top,y);bottom=Math.Max(bottom,y);left=Math.Min(left,x);right=Math.Max(right,x);}}
            if(top==h)throw new InvalidOperationException("Missing original CONTINUAR white glyphs");
            int start=top-150;const int height=540;var colors=new Color[w*height];var alpha=new float[w*height];
            for(int y=0;y<height;y++)for(int x=0;x<w;x++)
            {
                int sy=start+y;if(sy<0||sy>=h)continue;var c=input[(h-1-sy)*w+x];
                float v=Mathf.Max(c.r,c.g,c.b),difference=c.r-Mathf.Max(c.g,c.b);
                float white=Mathf.Abs(c.r-c.g)<.15f&&Mathf.Abs(c.r-c.b)<.15f?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.40f,.78f,v)):0;
                if(sy<top-8||sy>bottom+8||x<left-8||x>right+8)white=0;
                float red=state==1&&c.r>c.g*1.2f&&c.r>c.b*1.08f?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.08f,difference)):0;
                float a=Mathf.Max(white,red);if(a<.02f)a=0;int i=(height-1-y)*w+x;alpha[i]=a;
                if(a>.001f)colors[i]=new Color(Mathf.Clamp01((c.r-(1-a)*.26f)/a),Mathf.Clamp01((c.g-(1-a)*.26f)/a),Mathf.Clamp01((c.b-(1-a)*.26f)/a),a);
            }
            // Keep complete glyphs and true red droplets, discard isolated JPEG/checker specks.
            var visited=new bool[alpha.Length];var component=new System.Collections.Generic.List<int>();var queue=new System.Collections.Generic.Queue<int>();
            for(int seed=0;seed<alpha.Length;seed++)
            {
                if(visited[seed]||alpha[seed]<.02f)continue;component.Clear();queue.Enqueue(seed);visited[seed]=true;bool blood=false;
                while(queue.Count>0){int i=queue.Dequeue();component.Add(i);var c=colors[i];if(c.r>c.g*1.5f&&c.r>c.b*1.2f)blood=true;int xx=i%w,yy=i/w;
                    foreach(int d in new[]{-1,1,-w,w}){int j=i+d;if(j<0||j>=alpha.Length||visited[j]||alpha[j]<.02f||d==-1&&xx==0||d==1&&xx==w-1)continue;visited[j]=true;queue.Enqueue(j);}}
                if(component.Count<(blood?3:80))foreach(int i in component){alpha[i]=0;colors[i]=Color.clear;}
            }
            for(int y=0;y<height;y++)for(int x=0;x<w;x++)
            {
                float shadow=0;for(int dy=-3;dy<=3;dy++)for(int dx=-3;dx<=3;dx++){int xx=x+dx,yy=y+dy+3;if(xx>=0&&xx<w&&yy>=0&&yy<height)shadow+=alpha[yy*w+xx];}
                int i=y*w+x;float back=shadow/49*.40f*(1-colors[i].a);float a=colors[i].a+back;if(a>.001f){var c=colors[i];colors[i]=new Color(c.r*c.a/a,c.g*c.a/a,c.b*c.a/a,a);}
            }
            var image=new Texture2D(w,height,TextureFormat.RGBA32,false);image.SetPixels(colors);image.Apply();File.WriteAllBytes(directory+"/Continuar_"+(state==0?"Normal":"Hover")+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
        }
        UnityEngine.Object.DestroyImmediate(source);
        // Same editable plate and stroke language as the approved icon library.
        const string icon="Assets/Images/UI/Icons/IconoCuracion";
        File.WriteAllText(icon+".svg","<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"128\" height=\"128\" viewBox=\"0 0 128 128\"><path d=\"M64 4l48 22 12 38-12 38-48 22-48-22L4 64l12-38Z\" fill=\"#211D1C\" stroke=\"#A88A50\" stroke-width=\"2\"/><path d=\"M36 47h56v42H36ZM50 46V34h28v12\" fill=\"none\" stroke=\"#D8CCB0\" stroke-width=\"4\" stroke-linejoin=\"round\"/><path d=\"M59 55h10v9h9v10h-9v9H59v-9h-9V64h9Z\" fill=\"#D8CCB0\"/><path d=\"M43 96h42\" stroke=\"#7BB7A4\" stroke-width=\"3\"/></svg>");
        var plate=new Vector2[]{new(64,4),new(112,26),new(124,64),new(112,102),new(64,124),new(16,102),new(4,64),new(16,26)};
        bool Inside(Vector2 p){bool inside=false;for(int i=0,j=plate.Length-1;i<plate.Length;j=i++)if((plate[i].y>p.y)!=(plate[j].y>p.y)&&p.x<(plate[j].x-plate[i].x)*(p.y-plate[i].y)/(plate[j].y-plate[i].y)+plate[i].x)inside=!inside;return inside;}
        float Segment(Vector2 p,Vector2 a,Vector2 b)=>Vector2.Distance(p,a+(b-a)*Mathf.Clamp01(Vector2.Dot(p-a,b-a)/(b-a).sqrMagnitude));
        bool Line(Vector2 p,float x,float y,float xx,float yy,float thickness)=>Segment(p,new(x,y),new(xx,yy))<thickness/2;
        Color Paint(Vector2 p)
        {
            if(!Inside(p))return Color.clear;var c=new Color32(33,29,28,255);for(int i=0;i<plate.Length;i++)if(Segment(p,plate[i],plate[(i+1)%plate.Length])<1)c=new Color32(168,138,80,255);
            if(Line(p,36,47,92,47,4)||Line(p,92,47,92,89,4)||Line(p,92,89,36,89,4)||Line(p,36,89,36,47,4)||Line(p,50,46,50,34,4)||Line(p,50,34,78,34,4)||Line(p,78,34,78,46,4)||(p.x>=59&&p.x<=69&&p.y>=55&&p.y<=83)||(p.x>=50&&p.x<=78&&p.y>=64&&p.y<=74))c=new Color32(216,204,176,255);
            if(Line(p,43,96,85,96,3))c=new Color32(123,183,164,255);return c;
        }
        var output=new Texture2D(256,256,TextureFormat.RGBA32,false);var pixels=new Color[256*256];
        for(int y=0;y<256;y++)for(int x=0;x<256;x++){Color c=Color.clear;for(int a=0;a<4;a++)for(int b=0;b<4;b++)c+=Paint(new Vector2((x+(a+.5f)/4)*.5f,128-(y+(b+.5f)/4)*.5f))/16;pixels[y*256+x]=c;}
        output.SetPixels(pixels);output.Apply();File.WriteAllBytes(icon+".png",output.EncodeToPNG());UnityEngine.Object.DestroyImmediate(output);AssetDatabase.Refresh();
        foreach(var path in new[]{directory+"/Continuar_Normal.png",directory+"/Continuar_Hover.png",icon+".png"})
        {var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
        var medicine=AssetDatabase.LoadAssetAtPath<HealingPickupDefinition>("Assets/Resources/HealingPickup.asset");medicine.icon=AssetDatabase.LoadAssetAtPath<Sprite>(icon+".png");EditorUtility.SetDirty(medicine);
        var theme=ScriptableObject.CreateInstance<PauseMenuTheme>();theme.normal=new[]{AssetDatabase.LoadAssetAtPath<Sprite>(directory+"/Continuar_Normal.png"),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Processed/Opciones_Normal.png"),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Processed/Salir_Normal.png")};theme.hover=new[]{AssetDatabase.LoadAssetAtPath<Sprite>(directory+"/Continuar_Hover.png"),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Processed/Opciones_Hover.png"),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Processed/Salir_Hover.png")};
        var existing=AssetDatabase.LoadAssetAtPath<PauseMenuTheme>("Assets/Resources/PauseMenu.asset");if(existing==null)AssetDatabase.CreateAsset(theme,"Assets/Resources/PauseMenu.asset");else {existing.normal=theme.normal;existing.hover=theme.hover;EditorUtility.SetDirty(existing);UnityEngine.Object.DestroyImmediate(theme);}
        AssetDatabase.SaveAssets();
    }

}
