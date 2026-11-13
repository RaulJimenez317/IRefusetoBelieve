using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Peer-local approved screens driven only by the Host's preparation snapshot.</summary>
public sealed class OnlinePreparationFlow : MonoBehaviour
{
    private OnlineSessionController session;
    private OnlineLobbyView lobby;
    private bool loading;
    private int shownEpoch = -1;
    private Camera background;
    private void Awake()
    {
        session=GetComponent<OnlineSessionController>(); lobby=GetComponent<OnlineLobbyView>();
        background=new GameObject("Online presentation camera").AddComponent<Camera>();background.transform.SetParent(transform,false);
        background.clearFlags=CameraClearFlags.SolidColor;background.backgroundColor=new Color32(16,14,14,255);background.cullingMask=0;background.depth=-100;
    }
    private void Update()
    {
        background.enabled=lobby.Visible || session.Runner!=null;
        var state=session.Snapshot;
        if (session.Closing || state==null) { shownEpoch=-1; return; }
        if(session.LoadingPreparation)return;
        if(session.GameplayRequested){lobby.Hide();background.enabled=false;return;}
        if(state.stage==OnlinePreparationState.Stage.Prepared){session.BeginGameplay();if(session.GameplayRequested){lobby.Hide();background.enabled=false;return;}}
        if (loading) return;
        if (state.stage==OnlinePreparationState.Stage.Lobby) return;
        if (state.stage is OnlinePreparationState.Stage.Countdown or OnlinePreparationState.Stage.Prepared)
        { lobby.ShowStatus(); return; }
        bool acknowledged=state.LocalAcknowledged;
        if (state.stage==OnlinePreparationState.Stage.Ceremony && acknowledged || state.stage==OnlinePreparationState.Stage.Choosing && state.LocalReady)
        { lobby.ShowStatus(); return; }
        if (shownEpoch==state.epoch) return;
        shownEpoch=state.epoch;
        string scene=state.stage==OnlinePreparationState.Stage.Ceremony?"RoleAssignmentScene":state.seat==state.survivor?"SurvivorSelectionScene":"MonsterBriefingScene";
        StartCoroutine(Show(scene,state));
    }
    private IEnumerator Show(string scene,OnlinePreparationSnapshot state)
    {
        loading=true;lobby.Hide();
        if(SceneManager.GetActiveScene().name!=scene)yield return SceneManager.LoadSceneAsync(scene);yield return null;
        if(session.Snapshot==null || session.Closing) {loading=false;yield break;}
        if(scene=="RoleAssignmentScene")
        {
            var view=FindAnyObjectByType<RoleAssignmentView>();view.SetPlayerNames(state.nameA,state.nameB);
            view.PrepareLocal(state.survivor,state.previousSurvivor,session.AcknowledgeCeremony);
        }
        else if(scene=="MonsterBriefingScene")FindAnyObjectByType<MonsterBriefingView>().PrepareOnline(state.LocalName,()=>session.ConfirmReady(),()=>{_ = session.Leave(true);});
        else FindAnyObjectByType<SurvivorSelectionView>().PrepareOnline(state.LocalName,i=>session.ConfirmReady(i));
        loading=false;
    }
}
