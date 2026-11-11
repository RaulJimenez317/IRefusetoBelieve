using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class DuelistEyeReview
{
    [MenuItem("Tools/Face Repair/12 Inspect Duelist Hair Eye")]
    public static void Preview()=>Render("Before");
    [MenuItem("Tools/Face Repair/13 Preview Reviewed Duelist Eye")]
    public static void After()=>Render("After");
    public static void Render(string label)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play first");
        Directory.CreateDirectory("Logs/DuelistEye");var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath("Duelista"));var rig=UnityEngine.Object.Instantiate(set.model);
        try
        {
            set.ApplyFace(rig.GetComponent<Animator>());rig.transform.localScale*=1.9f/CharacterPolishSetup.BoundsOf(rig).size.y;SurvivorCharacterSetup.Clip("Duelista","Idle").SampleAnimation(rig,.25f);
            var focus=rig.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.07f;
            if(label=="Before")Probe(rig,focus);
            foreach(var yaw in new[]{-35f,0f,35f})SurvivorFaceRepair.Render(rig,focus,"Logs/DuelistEye/"+label+"-"+yaw+".png",yaw);
        }
        finally{UnityEngine.Object.DestroyImmediate(rig);}
    }
    [MenuItem("Tools/Face Repair/14 Validate Duelist Eye Comparison")]
    public static void Validate()
    {
        var before=new Texture2D(2,2);var after=new Texture2D(2,2);var report=new StringBuilder();
        void Check(bool value,string label){report.AppendLine((value?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/DuelistEye/Checks.txt",report.ToString());if(!value)throw new InvalidOperationException(label);}
        try
        {
            before.LoadImage(File.ReadAllBytes("Logs/DuelistEye/Before-0.png"));after.LoadImage(File.ReadAllBytes("Logs/DuelistEye/After-0.png"));Check(before.width==700&&after.width==700&&before.height==700&&after.height==700,"equivalent native preview dimensions and framing");
            var a=before.GetPixels32();var b=after.GetPixels32();int max=0,changed=0;
            for(int y=365;y<455;y++)for(int x=375;x<475;x++){int i=(699-y)*700+x;max=Math.Max(max,Math.Max(Math.Abs(a[i].r-b[i].r),Math.Max(Math.Abs(a[i].g-b[i].g),Math.Abs(a[i].b-b[i].b))));}
            Check(max<=2,"previously corrected eye preserved within GPU quantization tolerance; max channel delta="+max);
            for(int y=350;y<450;y++)for(int x=245;x<310;x++){int i=(699-y)*700+x;if(Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b)>20)changed++;}
            Check(changed>100,"measured hair-eye region changes visibly; pixels="+changed);
            foreach(var yaw in new[]{-35,0,35})Check(File.Exists("Logs/DuelistEye/Before-"+yaw+".png")&&File.Exists("Logs/DuelistEye/After-"+yaw+".png"),"matching before/after view "+yaw);
            var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath("Duelista"));Check(!ShaderUtil.ShaderHasError(set.faceMaterial.shader),"shared face shader compiles with duelist correction");
        }
        finally{UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(after);}
    }
    static void Probe(GameObject root,Vector3 focus)
    {
        var renderer=root.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=renderer.sharedMesh;var vertices=mesh.vertices;var bind=mesh.bindposes;var bones=renderer.bones;var weights=mesh.boneWeights;var world=new Vector3[vertices.Length];
        for(int i=0;i<vertices.Length;i++){var w=weights[i];Vector3 Transform(int index)=>(bones[index].localToWorldMatrix*bind[index]).MultiplyPoint3x4(vertices[i]);world[i]=Transform(w.boneIndex0)*w.weight0+Transform(w.boneIndex1)*w.weight1+Transform(w.boneIndex2)*w.weight2+Transform(w.boneIndex3)*w.weight3;}
        var source=new List<Vector4>();mesh.GetUVs(2,source);var uv=mesh.uv;
        var screen=world.Select(v=>new Vector3(350-(v.x-focus.x)/.46f*700,350-(v.y-focus.y)/.46f*700,v.z)).ToArray();var indices=mesh.triangles;var report=new StringBuilder();
        foreach(var point in new[]{new Vector2(225,404),new Vector2(225,380),new Vector2(225,360),new Vector2(225,420),new Vector2(245,420),new Vector2(290,345),new Vector2(285,375),new Vector2(280,410),new Vector2(420,410),new Vector2(225,340),new Vector2(220,330),new Vector2(215,425),new Vector2(230,440),new Vector2(290,325)})
        {
            float depth=-100;Vector4 found=default;Vector2 originalUV=default;
            for(int i=0;i<indices.Length;i+=3){int ai=indices[i],bi=indices[i+1],ci=indices[i+2];Vector2 a=screen[ai],b=screen[bi],c=screen[ci],ab=b-a,ac=c-a,d=point-a;float det=ab.x*ac.y-ab.y*ac.x;if(Mathf.Abs(det)<1e-9f)continue;float v=(d.x*ac.y-d.y*ac.x)/det,w=(ab.x*d.y-ab.y*d.x)/det,u=1-v-w;if(u<0||v<0||w<0)continue;float z=u*screen[ai].z+v*screen[bi].z+w*screen[ci].z;if(z>depth){depth=z;found=source[ai]*u+source[bi]*v+source[ci]*w;originalUV=uv[ai]*u+uv[bi]*v+uv[ci]*w;}}
            report.AppendLine(point+" face="+found.ToString("F5")+" UV="+originalUV.ToString("F5"));
        }
        File.WriteAllText("Logs/DuelistEye/SurfaceLandmarks.txt",report.ToString());
    }

}
