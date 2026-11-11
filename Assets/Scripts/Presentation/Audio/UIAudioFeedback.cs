using UnityEngine;
using UnityEngine.UI;
/// <summary>Quiet click feedback, exclusively for the main menu and role ceremony.</summary>
[RequireComponent(typeof(Button))]
public sealed class UIAudioFeedback : MonoBehaviour
{
    private double next;
    public static bool SupportsScene(string scene)=>scene=="MainMenuScene"||scene=="RoleAssignmentScene";
    void Awake()=>GetComponent<Button>().onClick.AddListener(Sound);
    void Sound()
    {
        if(!SupportsScene(gameObject.scene.name)||Time.unscaledTimeAsDouble<next)return;
        next=Time.unscaledTimeAsDouble+.09;GameAudio.Play(GameSound.UI,Vector3.zero);
    }
}
