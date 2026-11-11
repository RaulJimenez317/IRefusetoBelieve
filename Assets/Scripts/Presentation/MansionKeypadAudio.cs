using UnityEngine;

/// <summary>Existing keypad feedback only. Does not decide puzzle outcomes or create detection rules.</summary>
[RequireComponent(typeof(AudioSource))]
public sealed class MansionKeypadAudio : MonoBehaviour
{
    public AudioClip click, accepted, denied;
    private AudioSource source;
    private float nextClick;
    private void Awake() => source = GetComponent<AudioSource>();
    public void Click()
    {
        if (Time.unscaledTime < nextClick) return;
        nextClick = Time.unscaledTime + .08f;
        if(GameAudio.Play(GameSound.Keypad,transform.position,transform))return;
        if (click != null) source.PlayOneShot(click);
    }
    public void Result(bool success)
    {
        if(GameAudio.Play(success?GameSound.CodeAccepted:GameSound.CodeDenied,transform.position,transform))return;
        var clip = success ? accepted : denied;
        if (clip != null) { source.Stop(); source.PlayOneShot(clip); }
    }
}
