using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class CombatBloodSetup
{
    [MenuItem("Tools/Combat Blood/4 Integrate Approved Textures")]
    public static void IntegrateTextures()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Exit Play Mode first");
        const string folder="Assets/Resources/VFX";
        Directory.CreateDirectory(folder+"/BloodSurfaces");AssetDatabase.Refresh();
        var source=AssetDatabase.LoadAssetAtPath<Material>(folder+"/CombatBloodURP.mat");
        string[] names={"Slash","Burst","Branches"};
        Material airborne=null,drops=null;
        foreach(var name in names)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/BloodImpactDemo/Textures/Blood"+name+".png");
            if(texture==null)throw new System.InvalidOperationException("Approved texture missing: "+name);
            string path=folder+"/BloodSurfaces/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(AssetDatabase.LoadAssetAtPath<Material>(folder+"/BloodGroundURP.mat"));AssetDatabase.CreateAsset(material,path);}
            material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(material);
            if(name=="Burst"||name=="Branches")
            {
                string particlePath=folder+"/Blood"+name+"Particles.mat";var particle=AssetDatabase.LoadAssetAtPath<Material>(particlePath);
                if(particle==null){particle=new Material(source);AssetDatabase.CreateAsset(particle,particlePath);}
                particle.SetTexture("_BaseMap",texture);particle.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(particle);
                if(name=="Burst")airborne=particle;else drops=particle;
            }
        }
        var prefab=PrefabUtility.LoadPrefabContents(folder+"/CombatBlood.prefab");
        try
        {
            prefab.GetComponent<ParticleSystemRenderer>().sharedMaterial=drops;
            var effect=new SerializedObject(prefab.GetComponent<CombatBloodEffect>());effect.FindProperty("splashMaterial").objectReferenceValue=airborne;effect.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,folder+"/CombatBlood.prefab");
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        AssetDatabase.SaveAssets();Debug.Log("Approved blood textures integrated into shared confirmed-impact prefab; pipeline and scenes unchanged.");
    }
    [MenuItem("Tools/Combat Blood/3 Prepare Stronger Spray And Ground Marks")]
    public static void PrepareGroundMarks()
    {
        Prepare();const string folder="Assets/Resources/VFX";
        var prefab=PrefabUtility.LoadPrefabContents(folder+"/CombatBlood.prefab");
        try
        {
            var main=prefab.GetComponent<ParticleSystem>().main;main.maxParticles=64;
            var renderer=prefab.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=1.25f;renderer.velocityScale=.015f;
            PrefabUtility.SaveAsPrefabAsset(prefab,folder+"/CombatBlood.prefab");
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        string texturePath=folder+"/BloodGroundMask.png";
        if(!File.Exists(texturePath))
        {
            var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);var colors=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {
                float px=(x-63.5f)/64,py=(y-63.5f)/64;float angle=Mathf.Atan2(py,px),r=Mathf.Sqrt(px*px+py*py);
                float edge=.52f+.07f*Mathf.Sin(angle*5)+.045f*Mathf.Sin(angle*9)+.025f*Mathf.Cos(angle*13);float alpha=Mathf.Clamp01((edge-r)*38);
                for(int i=0;i<9;i++)
                {
                    float a=i*2.39996f,c=Mathf.Cos(a),s=Mathf.Sin(a),along=px*c+py*s,across=-px*s+py*c;
                    float streak=Mathf.Sqrt(Mathf.Pow(across/(.025f+i%3*.008f),2)+Mathf.Pow((along-.52f)/(.23f+i%4*.025f),2));
                    alpha=Mathf.Max(alpha,Mathf.Clamp01((1-streak)*7));
                    float droplet=Mathf.Sqrt(Mathf.Pow((along-.86f)/(.045f+i%2*.02f),2)+Mathf.Pow(across/(.035f+i%3*.01f),2));alpha=Mathf.Max(alpha,Mathf.Clamp01((1-droplet)*6));
                }
                colors[y*128+x]=new Color(1,1,1,alpha);
            }
            texture.SetPixels(colors);texture.Apply();File.WriteAllBytes(texturePath,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(texturePath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.alphaIsTransparency=true;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        string materialPath=folder+"/BloodGroundURP.mat";
        if(AssetDatabase.LoadAssetAtPath<Material>(materialPath)==null)
        {
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));material.SetColor("_BaseColor",new Color(.42f,.012f,.032f,.82f));
            material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);material.SetFloat("_SrcBlendAlpha",1);material.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.renderQueue=3001;AssetDatabase.CreateAsset(material,materialPath);
        }
        string meshPath=folder+"/BloodGroundQuad.asset";
        if(AssetDatabase.LoadAssetAtPath<Mesh>(meshPath)==null)
        {
            var mesh=new Mesh{name="Blood ground quad",vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(.5f,0,.5f),new Vector3(-.5f,0,.5f)},uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)},triangles=new[]{0,2,1,0,3,2}};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,meshPath);
        }
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Tools/Combat Blood/1 Prepare URP Effect")]
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Exit Play Mode first");
        const string folder="Assets/Resources/VFX";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        string texturePath=folder+"/BloodDrop.png";
        if(!File.Exists(texturePath))
        {
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);var colors=new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {float dx=(x-31.5f)/27,dy=(y-31.5f)/30;float r=Mathf.Sqrt(dx*dx+dy*dy);colors[y*64+x]=new Color(1,1,1,Mathf.Clamp01((1-r)*10));}
            texture.SetPixels(colors);texture.Apply();File.WriteAllBytes(texturePath,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(texturePath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        string materialPath=folder+"/CombatBloodURP.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null)
        {
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(shader==null)throw new System.InvalidOperationException("URP particle shader unavailable");
            material=new Material(shader);material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));material.SetColor("_BaseColor",Color.white);
            material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);material.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.renderQueue=(int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material,materialPath);
        }
        string path=folder+"/CombatBlood.prefab";
        if(!File.Exists(path))
        {
            var go=new GameObject("Combat blood");
            try
            {
                var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=.1f;main.maxParticles=20;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.8f;main.useUnscaledTime=true;
                var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
                var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.85f,.5f),new GradientAlphaKey(0,1)});color.color=gradient;
                var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                go.AddComponent<CombatBloodEffect>();PrefabUtility.SaveAsPrefabAsset(go,path);
            }
            finally{Object.DestroyImmediate(go);}
        }
        AssetDatabase.SaveAssets();Debug.Log("Combat blood URP resource prepared; existing scenes and materials untouched.");
    }
}
