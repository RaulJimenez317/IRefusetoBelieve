using Fusion;
using UnityEngine;

/// <summary>References only; independent network copies preserve all local prefabs.</summary>
public sealed class OnlineActorCatalog : ScriptableObject
{
    public NetworkObject[] actors;
    public NetworkObject trap;
    public NetworkObject round;
    public string roundGuid;
    public string[] actorGuids;
    public string trapGuid;
    public void Register(NetworkRunner runner)
    {
        for(int i=0;i<actors.Length;i++)RegisterOne(runner,actors[i],actorGuids[i]);
        RegisterOne(runner,trap,trapGuid);
        if(round!=null)RegisterOne(runner,round,roundGuid);
    }
    private static void RegisterOne(NetworkRunner runner,NetworkObject prefab,string guid)
    {
        runner.Config.PrefabTable.TryAddSource(new NetworkPrefabSourceStatic { Object=prefab,AssetGuid=NetworkObjectGuid.Parse(guid) },out _);
    }
}
