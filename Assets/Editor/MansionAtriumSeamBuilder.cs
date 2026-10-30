using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MansionSceneBuilder
{
    [MenuItem("Tools/I Refuse to Believe/Seal Central Hall Upper Seam")]
    public static void SealCentralHallSeam()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath || GameObject.Find("Central hall upper seam closure") != null)
            throw new InvalidOperationException("Open MansionScene in Edit Mode; seam closure must not already exist.");
        PreserveOpenScene();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stoneWall = Load<Material>(Output + "/StoneWall.mat");
        var root = new GameObject("Central hall upper seam closure").transform;
        // Outer hall walls end at 3.6 m; gallery floor is at 5.6 m.
        // Inner fascia alone cannot close the visible strip over the outer door frames.
        foreach (float sign in new[] { -1f, 1f })
        {
            StructuralBand(new Vector3(sign * 8, 3.6f, 0), sign > 0 ? 270 : 90, 16, root);
            StructuralBand(new Vector3(0, 3.6f, sign * 8), sign > 0 ? 180 : 0, 16, root);
            Primitive("Gallery underside side return", PrimitiveType.Cube, new Vector3(sign * 6.5f, 3.66f, 0), new Vector3(3.04f, 0.12f, 16.04f), wood, root);
            Primitive("Gallery underside end return", PrimitiveType.Cube, new Vector3(0, 3.66f, sign * 6.5f), new Vector3(10.04f, 0.12f, 3.04f), wood, root);
        }
        Physics.SyncTransforms();
        string validation = ValidateCurrent();
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllText(Output + "/AtriumSeamInspection.txt", validation + "\nOuter band Y=3.6..5.6 at hall perimeter X/Z=8; underside returns between inner fascia and outer wall. Atrium 10 x 10 m remains open; original objects, railings and user edits retained. Runtime/visual follow-up required.\n");
        Debug.Log("ATRIUM SEAM SEALED: " + validation);
    }
}
