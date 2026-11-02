using System;
using UnityEngine;

public sealed class MansionPuzzleHUD : MonoBehaviour
{
    private MansionPuzzleWorld world;
    private string digits="";
    private GUIStyle wrap;
    private void Awake()=>world=GetComponent<MansionPuzzleWorld>();
    private void OnGUI()
    {
        if(world==null || !world.Ready || !world.IsObservedSurvivor && world.CodeTarget==null)return;
        float width=Mathf.Min(500,Screen.width-20);
        wrap ??=new GUIStyle(GUI.skin.label){wordWrap=true};
        GUILayout.BeginArea(new Rect(10,Screen.height-345,width,210),GUI.skin.box);
        GUILayout.Label("EXPLORACIÓN · E recoger · clic izquierdo utilizar · rueda seleccionar");
        GUILayout.Label($"Día {world.combat.State.Day} · Capturas {world.combat.State.Captures}/3 · {(world.combat.State.Wounded?"Herido":"Sin heridas")}");
        string inventory="";
        foreach(MansionPuzzleState.Item item in Enum.GetValues(typeof(MansionPuzzleState.Item)))if(world.State.Has(item))
            inventory+=(item==world.Selected?"[":"")+MansionPuzzleWorld.Name(item)+(item==world.Selected?"]":"")+"  ";
        GUILayout.Label(inventory.Length==0?"Inventario vacío":inventory,wrap);
        if(world.State.Has(MansionPuzzleState.Item.CodeNote) && world.Selected==MansionPuzzleState.Item.CodeNote)
            GUILayout.Label("Nota del archivo: combinación "+world.State.Code);
        var pickup=world.Nearest(true); var mechanism=world.Nearest(false);
        GUILayout.Label(pickup!=null?"E: recoger "+pickup.label:mechanism!=null?"Clic izquierdo: "+mechanism.label:"");
        GUILayout.Label(world.Notice);
        GUILayout.Label($"Cajas: {(world.State.SafeOpened(0)?1:0)+(world.State.SafeOpened(1)?1:0)}/2 · Energía: {(world.State.Powered?"sí":"no")}");
        GUILayout.Label($"Teclados · Principal: {(world.State.CodeAccepted(0)?"aceptado":"pendiente")} · Sótano: {(world.State.CodeAccepted(1)?"aceptado":"pendiente")}",wrap);
        GUILayout.EndArea();
        if(world.CodeTarget==null)return;
        GUILayout.BeginArea(new Rect((Screen.width-270)/2,(Screen.height-310)/2,270,310),GUI.skin.box);
        GUILayout.Label((world.CodeTarget.index==0?"Salida principal":"Salida del sótano")+" · código de cuatro cifras"); GUILayout.Label(digits);
        for(int row=0;row<3;row++) { GUILayout.BeginHorizontal();for(int col=1;col<=3;col++) { string d=(row*3+col).ToString();if(GUILayout.Button(d,GUILayout.Height(35))&&digits.Length<4)digits+=d; }GUILayout.EndHorizontal(); }
        if(GUILayout.Button("0")&&digits.Length<4)digits+="0";
        if(GUILayout.Button("Borrar"))digits="";
        if(GUILayout.Button("Confirmar")) { if(world.SubmitCode(digits))digits=""; }
        if(GUILayout.Button("Cerrar")) { world.CloseCode();digits=""; }
        GUILayout.EndArea();
    }
}
