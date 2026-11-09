using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class CombatRevisionBridge
{
    static CombatRevisionBridge(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string path="Logs/CombatRevisionCommand.txt";
        if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
        const string queue="Logs/CombatRevisionQueue.txt";
        if(!File.Exists(path) && !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(queue))
        {
            string last=SessionState.GetString("CombatRevision.LastReport","");
            if(last!="" && File.Exists(last) && (File.ReadAllText(last).Contains("FAIL ") || File.ReadAllText(last).Contains("EXCEPTION")))
            {File.Copy(queue,queue+".stopped",true);File.Delete(queue);Debug.LogError("COMBAT QUEUE STOPPED: inspect "+last);return;}
            var lines=File.ReadAllLines(queue);
            if(lines.Length==0){File.Delete(queue);return;}
            File.WriteAllText(path,lines[0]);File.WriteAllLines(queue,System.Linq.Enumerable.Skip(lines,1));
        }
        if(!File.Exists(path))return;
        string command=File.ReadAllText(path).Trim();File.Delete(path);
        string result=command.Contains("Focused Play Mode Checks")?"Logs/GameplayPolishChecks.txt":command=="monster"?"Logs/MonsterChecks.txt":command=="abilities"?"Logs/SurvivorAbilityChecks.txt":command=="hit"?"Logs/SurvivorHitChecks.txt":command.Contains("Final Pose")?"Logs/SurvivorFinalPoseChecks.txt":command.Contains("Round Lifecycle")?"Logs/LocalSeriesChecks.txt":command.Contains("Days Inventory")?"Logs/MansionRoundChecks.txt":command.Contains("Puzzle And Round")?"Logs/MansionEscapeChecks.txt":"";
        SessionState.SetString("CombatRevision.LastReport",result);
        try
        {
            switch(command)
            {
                case "audit":CombatRevisionSetup.Audit();break;
                case "abilities":SurvivorAbilityChecks.Run();break;
                case "monster":MonsterChecks.Run();break;
                case "hit":SurvivorHitChecks.Run();break;
                case "stop":EditorApplication.isPlaying=false;break;
                default:EditorApplication.ExecuteMenuItem(command);break;
            }
        }
        catch(System.Exception e){Debug.LogException(e);File.WriteAllText("Logs/CombatRevisionBridgeError.txt",e.ToString());}
    }
}
