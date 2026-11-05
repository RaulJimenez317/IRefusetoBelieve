using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName="I Refuse to Believe/Round UI Theme")]
public sealed class RoundUITheme : ScriptableObject
{
    public TMP_FontAsset heading, body;
    public Sprite panel, smallPanel, button, seal, divider, slot;
    public Sprite[] items, abilities, days, outcomes;
    public bool Complete => heading!=null && body!=null && panel!=null && button!=null && slot!=null
        && smallPanel!=null && seal!=null && divider!=null
        && items!=null && items.Length==6 && System.Array.TrueForAll(items,x=>x!=null)
        && abilities!=null && abilities.Length==5 && System.Array.TrueForAll(abilities,x=>x!=null)
        && days!=null && days.Length==3 && System.Array.TrueForAll(days,x=>x!=null)
        && outcomes!=null && outcomes.Length==4 && System.Array.TrueForAll(outcomes,x=>x!=null);
}
