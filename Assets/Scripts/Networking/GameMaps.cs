using System;
using UnityEngine.SceneManagement;

/// <summary>Room configuration only; never assigns roles or simulates series rules.</summary>
public static class GameMaps
{
    public enum Choice { Mansion, Cemetery, Random }
    public static bool Valid(int map) => map is 0 or 1;
    public static int Resolve(Choice choice, Func<int> draw)
    {
        if (choice == Choice.Random) { int map=draw(); if(!Valid(map))throw new ArgumentOutOfRangeException(nameof(draw));return map; }
        if (!Valid((int)choice)) throw new ArgumentOutOfRangeException(nameof(choice));
        return (int)choice;
    }
    public static string Name(int map) => map==1 ? "Cementerio" : "Mansión";
    public static string SceneName(int map) => map==1 ? "CemeteryScene" : "MansionEscapeScene";
    public static string Path(int map) => "Assets/Scenes/"+SceneName(map)+".unity";
    public static bool Cemetery => SceneManager.GetSceneByName("CemeteryScene").isLoaded;
    public static string ExitName(int index) => Cemetery ? (index==0?"Puerta sur":"Puerta norte") : (index==0?"Principal":"Sótano");
    public static string PortalName(int index) => Cemetery
        ? index switch {0=>"Atrio",1=>"Claustros",2=>"Jardín",3=>"Cripta",_=>"Sin destino"}
        : index switch {0=>"Piso I",1=>"Piso II",2=>"Jardín",3=>"Sótano",_=>"Sin destino"};
}
