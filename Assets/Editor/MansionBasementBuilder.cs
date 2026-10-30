using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MansionSceneBuilder
{
    [MenuItem("Tools/I Refuse to Believe/Add Basement And Atrium Fascia")]
    public static void AddBasement()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath || GameObject.Find("Basement and atrium fascia") != null)
            throw new InvalidOperationException("Open MansionScene in Edit Mode; basement must not already exist.");
        PreserveOpenScene();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stone = Load<Material>(Shared + "Threshold_PavingStones111.mat");
        stoneWall = Load<Material>(Output + "/StoneWall.mat");
        var root = new GameObject("Basement and atrium fascia").transform;
        var fascia = Group("Atrium fascia - preserve open sightline above", root);
        foreach (float sign in new[] { -1f, 1f })
        {
            StructuralBand(new Vector3(sign * 5, 3.6f, 0), sign > 0 ? 270 : 90, 10, fascia);
            StructuralBand(new Vector3(0, 3.6f, sign * 5), sign > 0 ? 180 : 0, 10, fascia);
        }
        var rooms = GameObject.Find("Rooms - provisional layout").transform;
        CutFace(rooms.Find("Chapel"), new Vector3(-16, 0, 22), 0, 12, null, true);
        CutFace(rooms.Find("Greenhouse"), new Vector3(16, 0, 21), 0, 10, null, true);
        foreach (float x in new[] { -16f, 16f })
        {
            float startZ = x < 0 ? 22 : 21;
            var passage = Group(x < 0 ? "Chapel basement access" : "Greenhouse basement access", root);
            RampStair(x < 0 ? "Basement west descent" : "Basement east descent", new Vector3(x, 0, startZ), new Vector3(x, -5.6f, startZ + 16), passage);
            // Sloping side walls and a thin sloping ceiling follow the staircase and preserve headroom.
            foreach (float side in new[] { -1f, 1f })
            {
                var wall = Primitive("Stairwell side", PrimitiveType.Cube, new Vector3(x + side * 1.95f, -1.1f, startZ + 8),
                    new Vector3(0.25f, 3.4f, 16.96f), stoneWall, passage);
                wall.transform.rotation = Quaternion.Euler(19.29005f, 0, 0);
            }
            var lid = Primitive("Sloping stairwell ceiling", PrimitiveType.Cube, new Vector3(x, 0.6f, startZ + 8), new Vector3(4.15f, 0.2f, 16.96f), wood, passage);
            lid.transform.rotation = Quaternion.Euler(19.29005f, 0, 0);
            LightAt("Stair light", new Vector3(x, 1, startZ + 3), passage, 5, 8);
            LightAt("Lower stair light", new Vector3(x, -2.5f, startZ + 13), passage, 5, 8);
        }
        var basement = Group("Basement hall - empty circulation loop", root);
        UpperDeck("Basement floor", new Vector3(0, -5.6f, 45), new Vector2(44, 16), basement, stone);
        Roof(new Vector3(0, -5.6f, 45), new Vector2(44, 16), basement, "Basement ceiling");
        // Two doors on south wall match the separated stair heads, with a small landing for the west stair.
        SegmentedFace(new Vector3(0, -5.6f, 37), 180, 44, new[] { (-16f, 3.5f, 3.2f), (16f, 3.5f, 3.2f) }, basement);
        // West stair ends one metre inside the hall; no wall crosses its last metre.
        LongFacade(new Vector3(-22, -5.6f, 45), 270, 16, basement);
        LongFacade(new Vector3(22, -5.6f, 45), 90, 16, basement);
        SegmentedFace(new Vector3(0, -5.6f, 53), 0, 44, new[] { (0f, 3.2f, 3.2f) }, basement);
        var door = Place(Kit + "Doors and Gates/dfk_door_01.prefab", new Vector3(0, -5.6f, 53), 0, new Vector3(3.2f, 3.2f, 0), basement);
        door.name = "Second exterior exit - closed provisional door";
        SolidBounds(door, "Closed second exit collision");
        LongFacade(new Vector3(0, -5.6f, 45), 90, 8, basement);
        foreach (float x in new[] { -15f, -5f, 5f, 15f })
            LightAt("Basement warm light", new Vector3(x, -2.6f, 45), basement, 6, 10);
        ClearChapelLanding();
        Physics.SyncTransforms(); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        var report = new StringBuilder(ValidateCurrent());
        report.AppendLine("\nBasement 44 x 16 m at Y=-5.6; Chapel and Greenhouse access. Closed second door, no victory logic. Central partition permits north/south detours.");
        File.WriteAllText(Output + "/BasementInspection.txt", report.ToString());
        Debug.Log("BASEMENT BUILT: runtime stair and doorway checks required.");
    }

    [MenuItem("Tools/I Refuse to Believe/Clear Chapel Basement Landing")]
    public static void ClearChapelLanding()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only.");
        var root = GameObject.Find("Basement and atrium fascia").transform;
        if (root.Find("Chapel landing cleared") != null) return;
        var table = GameObject.Find("Rooms - provisional layout").transform.Find("Chapel/Furniture - keep central routes clear/Chapel table - no religious iconography");
        table.position += new Vector3(-2.5f, 0, -2.4f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(table);
        Group("Chapel landing cleared", root);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }
}
