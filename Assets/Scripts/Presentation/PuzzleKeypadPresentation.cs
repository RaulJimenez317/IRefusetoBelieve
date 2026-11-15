using TMPro;
using UnityEngine;

/// <summary>The imported keypad is visual only. All power/code decisions belong to the shared puzzle state.</summary>
public sealed class PuzzleKeypadPresentation : MonoBehaviour
{
    public MansionPuzzleWorld world;
    public MansionPuzzleTarget target;
    public TMP_Text display;
    private int shown=-1;
    private void LateUpdate()
    {
        if(display==null||world?.State==null||target==null)return;
        int state=!world.State.Powered?0:world.State.CodeAccepted(target.index)?2:1;
        if(state==shown)return;shown=state;
        display.text=state==2?"OK":"----";
        display.color=state==0?new Color(.38f,.12f,.15f):state==1?new Color(.85f,.73f,.49f):new Color(.48f,.82f,.61f);
    }
}
