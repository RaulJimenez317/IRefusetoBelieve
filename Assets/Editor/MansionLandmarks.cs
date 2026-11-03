using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MansionLandmarks
{
    private static Material wood, metal, cloth, brass, paper;
    private static Mesh cube;

    [MenuItem("Tools/Quality Review/9 Build Room Landmarks")]
    public static void Build() => Build(false);
    [MenuItem("Tools/Quality Review/11 Add Distinct Furniture")]
    public static void AddFurniture() => Build(true);
    private static void Build(bool furniture)
    {
        ProjectQualityReview.Guard();
        var scene = EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);
        var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        var template = world.transform.root;
        string name = furniture ? "Distinct furniture collection" : "Room landmarks - focal furniture";
        bool initial = template.Find(name) == null;
        Material Load(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/ModelsHome/Decoration/" + n + ".mat");
        wood = Load("Carved walnut"); metal = Load("Charcoal"); cloth = Load("Faded wine fabric");
        brass = Load("Tarnished brass"); paper = Load("Old ivory");
        cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        if (new[] { wood, metal, cloth, brass, paper }.Any(m => m == null) || cube == null)
            throw new InvalidOperationException("Missing existing art assets.");
        if (initial && !furniture) ProjectQualityReview.RenderRoomsTo("Logs/QualityLandmarksBeforeThird", true);
        scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        template = world.transform.root;
        var root = template.Find(name);
        if (root == null) root = new GameObject(name).transform;
        root.SetParent(template, false);
        var report = !initial && File.Exists("Logs/MansionLandmarks.txt") ? File.ReadAllLines("Logs/MansionLandmarks.txt").Where(l => !l.StartsWith("Skipped")).ToList() : new List<string>();
        var layouts = new (string room, string prop, float width, float height, float depth)[]
        {
            ("Basement / East storage","Repair bench",2.6f,2.15f,.8f),
            ("Wing / West upper gallery","Portrait display",2.05f,2.25f,.65f),
            ("Wing / East upper gallery","Reliquary display",1.9f,1.85f,.75f),
            ("Ground / Library","Reading archive",2.55f,2.4f,.62f),
            ("Ground / Chapel","Throne altar",2.05f,2.35f,.7f),
            ("Ground / Study","Writing bureau",2.1f,1.85f,.7f),
            ("Upper / Private Study","Map bureau",2.1f,1.85f,.7f),
            ("Ground / Kitchen","Pantry rack",2.05f,2.05f,.65f),
            ("Upper / Store Room","Supply rack",1.85f,2.05f,.65f),
            ("Upper / Guest Bedroom","Linen wardrobe",1.65f,2.15f,.65f),
            ("Wing / Front upper chamber","Linen wardrobe",1.65f,2.15f,.65f)
        };
        if (furniture)
        {
            if (!initial) throw new InvalidOperationException("Furniture collection already exists.");
            layouts = new[]
            {
                ("Ground / Lounge", "Chaise", 2.05f, 1.05f, .78f),
                ("Upper / Private Lounge", "Screen", 1.75f, 1.8f, .38f),
                ("Ground / Dining Room", "Trolley", 1.24f, 1.0f, .65f),
                ("Ground / Greenhouse", "Planter", 1.65f, .98f, .66f),
                ("Basement / West storage", "Chest", 1.38f, .84f, .76f),
                ("Ground / Rear Hall", "Umbrella rack", .66f, 1.24f, .56f)
            };
        }
        bool saved = false;
        try
        {
            template.gameObject.SetActive(true);
            Physics.SyncTransforms();
            foreach (var layout in layouts)
            {
                if (report.Any(l => l.StartsWith(layout.room + ":"))) continue;
                var points = world.points.Where(p => p.room.StartsWith(layout.room, StringComparison.Ordinal)).ToArray();
                if (points.Length < 2) continue;
                Vector3 size = new(layout.width, layout.height, layout.depth);
                bool placed = false;
                for (int attempt = 0; attempt < 30; attempt++)
                {
                var prop = Fit(root, world, points[0], points[1], size, layout.prop, attempt);
                if (prop == null) break;
                Make(prop, layout.prop, size);
                var walk = new MansionWalkability(world.player.GetComponent<Rigidbody>().position - Vector3.up, world.navigationBounds);
                if (world.points.Any(p => !p.IsValid() || !walk.CanReach(p.approach.position))
                    || world.mechanisms.Any(t => !walk.CanReach(t.approach.position)))
                {
                    UnityEngine.Object.DestroyImmediate(prop.gameObject);
                    Physics.SyncTransforms();

                    continue;
                }
                report.Add(layout.room + ": " + layout.prop + " at " + prop.position);
                placed = true; break;
                }
                if (!placed) report.Add("Skipped, no reachable footprint: " + layout.room);
            }
            saved = root.childCount > 0;
        }
        finally
        {
            template.gameObject.SetActive(false);
            if (!saved) UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
        if (!saved) throw new InvalidOperationException("No valid locations.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        File.WriteAllLines(furniture ? "Logs/MansionDistinctFurniture.txt" : "Logs/MansionLandmarks.txt", report);
        ProjectQualityReview.RenderRoomsTo(furniture ? "Logs/QualityDistinctFurniture" : "Logs/QualityLandmarks");
        ProjectQualityReview.RenderRoomsTo(furniture ? "Logs/QualityDistinctFurnitureThird" : "Logs/QualityLandmarksThird", true);
        ProjectQualityReview.Audit();
        EditorApplication.ExecuteMenuItem("Tools/Mansion Escape/2 Run Puzzle And Round Checks");
    }

    [MenuItem("Tools/Quality Review/10 Finish Chapel and Private Study")]
    public static void Finish()
    {
        ProjectQualityReview.Guard();
        var scene = EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);
        var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        var altar = nodes.Single(t => t.name == "White throne devotional table");
        var throne = nodes.Single(t => t.name == "Empty white throne - fictional cult");
        var study = nodes.Single(t => t.name == "Private study - study").Find("Sideboard");
        if (throne.Find("Velvet retable") != null) return;
        var fabric = AssetDatabase.LoadAssetAtPath<Material>("Assets/ModelsHome/Decoration/Faded wine fabric.mat");
        var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/ModelsHome/Decoration/Tarnished brass.mat");
        var ivory = AssetDatabase.LoadAssetAtPath<Material>("Assets/ModelsHome/Decoration/Old ivory.mat");
        var mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        if (study == null || fabric == null || gold == null || ivory == null || mesh == null)
            throw new InvalidOperationException("Missing art anchor or material.");
        Panel(throne,"Velvet retable",new Vector3(0,1.54f,.30f),new Vector3(1.22f,2.42f,.06f),fabric);
        Panel(throne,"Gilded cornice",new Vector3(0,2.75f,.26f),new Vector3(1.25f,.08f,.10f),gold);
        Panel(altar,"Ceremonial runner",new Vector3(0,1.047f,0),new Vector3(.75f,.015f,.85f),fabric);
        Panel(altar,"Hanging runner end",new Vector3(0,.89f,-.429f),new Vector3(.75f,.32f,.012f),fabric);
        Panel(altar,"Runner brass trim",new Vector3(0,.75f,-.437f),new Vector3(.75f,.035f,.01f),gold);
        Panel(study,"Private study plan board",new Vector3(0,1.44f,.29f),new Vector3(1.34f,.68f,.055f),fabric);
        for (int i = 0; i < 3; i++)
            Panel(study,"Pinned survey sheet",new Vector3((i-1)*.36f,1.45f+(i%2)*.09f,.255f),new Vector3(.26f,.39f,.012f),ivory);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        File.AppendAllLines("Logs/MansionLandmarks.txt",new[] { "Chapel: velvet retable and altar runner on existing furniture.", "Private Study: survey board and pinned sheets above existing sideboard." });
        ProjectQualityReview.RenderRoomsTo("Logs/QualityLandmarks");
        ProjectQualityReview.RenderRoomsTo("Logs/QualityLandmarksThird", true);
        ProjectQualityReview.Audit();
        EditorApplication.ExecuteMenuItem("Tools/Mansion Escape/2 Run Puzzle And Round Checks");

        void Panel(Transform parent, string label, Vector3 pos, Vector3 size, Material material)
        {
            var part = new GameObject(label).transform;
            part.SetParent(parent,false);
            part.localPosition = pos;
            part.localScale = size;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static Transform Fit(Transform parent, MansionPuzzleWorld world, MansionSpawnPoint first, MansionSpawnPoint second, Vector3 size, string name, int skip)
    {
        var origin = first.approach.position;
        var forward = Vector3.ProjectOnPlane(second.transform.position - origin, Vector3.up).normalized;
        var right = Vector3.Cross(Vector3.up, forward);
        var rotation = Quaternion.LookRotation(forward);
        foreach (float distance in new[] { 5f, 6.4f, 4f, 7.7f, 3.3f })
        foreach (float side in new[] { 1.5f, -1.5f, 2.3f, -2.3f, .65f, -.65f })
        {
            var p = origin + forward * distance + right * side;
            if (!Physics.Raycast(p + Vector3.up * .24f, Vector3.down, out var hit, .5f) || hit.normal.y < .95f) continue;
            if (world.points.Any(s => Vector3.Distance(s.transform.position, hit.point + Vector3.up) < 1.65f)) continue;
            if (world.mechanisms.Any(t => Vector3.Distance(t.approach.position, hit.point) < 2.2f)) continue;
            if (Physics.Linecast(origin + Vector3.up * 1.65f, hit.point + Vector3.up * 1.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            var center = hit.point + Vector3.up * (size.y * .5f + .035f);
            if (Physics.CheckBox(center, size * .5f + new Vector3(.18f, -.025f, .18f), rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (skip-- > 0) continue;
            var prop = new GameObject(name).transform;
            prop.SetParent(parent, false);
            prop.SetPositionAndRotation(hit.point, rotation);
            var collider = prop.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * size.y * .5f;
            collider.size = size;
            return prop;
        }
        return null;
    }

    private static void Make(Transform p, string name, Vector3 s)
    {
        float w = s.x, h = s.y, d = s.z;
        void Part(string n,float x,float y,float z,float a,float b,float c,Material m)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p,false);
            t.localPosition = new Vector3(x,y,z);
            t.localScale = new Vector3(a,b,c);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = cube;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        switch (name)
        {
            case "Chaise":
                Part("Long upholstered cushion",0,.48f,0,w,.24f,d,cloth);
                Part("Raised upholstered headrest",-w*.39f,.73f,0,.43f,.54f,d,cloth);
                Part("Carved side rail",0,.30f,0,w,.16f,d,wood);
                foreach(float x in new[]{-.8f,.8f}) foreach(float z in new[]{-.26f,.26f})
                    Part("Short carved leg",x,.15f,z,.12f,.30f,.12f,wood);
                return;
            case "Screen":
                for (int i=-1;i<=1;i++)
                {
                    float z=i==0?.09f:-.06f;
                    Part("Fabric leaf",i*.55f,.94f,z,.51f,1.55f,.055f,cloth);
                    foreach(float edge in new[]{-.265f,.265f})
                        Part("Leaf stile",i*.55f+edge,.9f,z,.055f,1.8f,.095f,wood);
                    Part("Brass cap",i*.55f,1.74f,z,.55f,.045f,.085f,brass);
                }
                return;
            case "Trolley":
                foreach(float y in new[]{.34f,.79f})
                    Part("Serving tray",0,y,0,w,.085f,d,wood);
                foreach(float x in new[]{-.49f,.49f}) foreach(float z in new[]{-.24f,.24f})
                {
                    Part("Frame upright",x,.52f,z,.055f,.85f,.055f,brass);
                    Part("Caster housing",x,.105f,z,.13f,.18f,.13f,metal);
                }
                Part("Handle",.56f,.96f,0,.055f,.05f,.56f,brass);
                Part("Folded linen",-.17f,.85f,0,.41f,.034f,.31f,paper);
                return;
            case "Planter":
                Part("Long zinc trough",0,.78f,0,w,.36f,d,metal);
                Part("Timber rim",0,.975f,0,w,.045f,d,wood);
                Part("Dark planting bed",0,.998f,0,w-.11f,.02f,d-.1f,metal);
                foreach(float x in new[]{-.65f,.65f}) foreach(float z in new[]{-.23f,.23f})
                    Part("Trestle leg",x,.31f,z,.095f,.62f,.095f,wood);
                return;
            case "Chest":
                Part("Chest body",0,.32f,0,w,.64f,d,wood);
                for (int i=-2;i<=2;i++)
                    Part("Stepped curved lid stave",0,.64f+(2-Mathf.Abs(i))*.056f,i*.133f,w,.13f,.137f,wood);
                foreach(float x in new[]{-.47f,.47f})
                    Part("Strap",x,.38f,-.386f,.064f,.72f,.014f,metal);
                Part("Latch",0,.62f,-.392f,.14f,.11f,.023f,brass);
                return;
            case "Umbrella rack":
                Part("Drip tray",0,.07f,0,w,.14f,d,metal);
                foreach(float x in new[]{-.28f,.28f}) foreach(float z in new[]{-.23f,.23f})
                    Part("Frame post",x,.51f,z,.045f,1.02f,.045f,brass);
                foreach(float x in new[]{-.28f,.28f}) Part("Side rail",x,.89f,0,.045f,.055f,.5f,brass);
                foreach(float z in new[]{-.23f,.23f}) Part("End rail",0,.89f,z,.58f,.055f,.045f,brass);
                foreach(float x in new[]{-.17f,.11f})
                {
                    Part("Closed umbrella",x,.49f,0,.11f,.78f,.11f,cloth);
                    Part("Walking handle",x,1.12f,0,.14f,.07f,.045f,wood);
                }
                return;
        }
        Part("Plinth",0,.09f,0,w,.18f,d,wood);
        bool altar = name == "Throne altar";
        bool portrait = name == "Portrait display";
        bool relic = name == "Reliquary display";
        bool bench = name.Contains("bench") || name.Contains("bureau");
        Part("Inset back",0,(h+.18f)*.5f,d*.43f,w-.15f,h-.18f,.07f,altar||portrait?cloth:wood);
        foreach (float side in new[]{-1f,1f})
            Part("Carved stile",side*(w*.5f-.075f),h*.5f,0,.15f,h,d*.86f,wood);
        Part("Crown moulding",0,h-.07f,0,w,.14f,d,wood);
        if (altar || portrait || relic)
        {
            Part("Display ledge",0,.83f,0,w,.13f,d,wood);
            Part("Velvet field",0,h*.68f,-.03f,w*.65f,h*.44f,.06f,cloth);
            if (portrait)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ModelsHome/Decoration/Framed silhouette.prefab");
                if (asset != null)
                {
                    var portraitObject = (GameObject)PrefabUtility.InstantiatePrefab(asset,p);
                    portraitObject.transform.localPosition = new Vector3(0,1.45f,-.13f);
                    portraitObject.transform.localScale = Vector3.one * .72f;
                }
            }
            else
            {
                Part("Throne seat",0,1.18f,-.13f,w*.37f,.12f,.28f,brass);
                Part("Throne back",0,1.48f,-.04f,w*.28f,.56f,.12f,altar?paper:brass);
                foreach(float side in new[]{-1f,1f})
                {
                    Part("Throne upright",side*w*.19f,1.34f,-.14f,.065f,.7f,.12f,brass);
                    if(altar) Part("Ivory candle",side*w*.36f,.99f,-.21f,.06f,.19f,.06f,paper);
                    if(relic) Part("Display rail",side*w*.35f,1.22f,-.29f,.035f,.65f,.035f,brass);
                }
                if(relic) Part("Display canopy",0,1.57f,-.17f,w*.74f,.055f,.37f,brass);
            }
        }
        else if (bench)
        {
            Part("Work surface",0,.93f,0,w,.13f,d,wood);
            Part("Drawer bank",-.48f,.52f,.02f,.68f,.66f,d*.73f,wood);
            foreach (float y in new[]{.34f,.54f,.74f}) Part("Drawer pull",-.48f,y,-d*.4f,.2f,.036f,.04f,brass);
            Part("Upper shelf",0,1.6f,.12f,w-.27f,.09f,d*.58f,wood);
            for(int i=0;i<5;i++)
            {
                float x=.1f+i*.22f;
                Part("Stored tool or ledger",x,1.23f,d*.31f,.08f,.3f+i%2*.13f,.09f,name=="Repair bench"?brass:paper);
            }
            Part("Worktop notes",.38f,1.005f,-.15f,.44f,.022f,.26f,paper);
        }
        else
        {
            for(int level=0;level<3;level++)
            {
                float y=.23f+level*.55f;
                Part("Shelf",0,y,0,w-.26f,.08f,d*.9f,wood);
                int count = name == "Reading archive" ? 10 : 5;
                for(int i=0;i<count;i++)
                {
                    float x=(i-(count-1)*.5f)*(w-.32f)/count;
                    float itemHeight=.24f+(i+level)%3*.061f;
                    Part("Volume or supply",x,y+.04f+itemHeight*.5f,-.08f,(w-.35f)/count*.78f,itemHeight,.28f,i%3==0?cloth:i%3==1?paper:metal);
                }
            }
        }
        if (name == "Repair bench" || altar)
        {
            var light = new GameObject("Local work light").AddComponent<Light>();
            light.transform.SetParent(p,false);
            light.transform.localPosition = new Vector3(0,h-.05f,-d*.5f-.45f);
            light.type = LightType.Point;
            light.range = 3.8f;
            light.intensity = 4.2f;
            light.color = new Color(1f,.75f,.49f);
            light.shadows = LightShadows.None;
        }
    }
}
