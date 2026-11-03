using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(TextMesh))]
public sealed class MansionWorldLettering : MonoBehaviour
{
    [SerializeField] private Material lettering;
    private TextMesh text;
    private MeshRenderer surface;
    private MaterialPropertyBlock properties;

    public void Bind(Material material) { lettering = material; Refresh(); }
    private void OnEnable() { Font.textureRebuilt += OnFontRebuilt; Refresh(); }
    private void OnDisable() => Font.textureRebuilt -= OnFontRebuilt;
    private void OnFontRebuilt(Font font) { if (text != null && font == text.font) Refresh(); }

    private void Refresh()
    {
        if (lettering == null) return;
        text ??= GetComponent<TextMesh>();
        var atlas = text.font != null ? text.font.material.mainTexture : null;
        if (atlas == null) return;
        surface ??= GetComponent<MeshRenderer>();
        surface.sharedMaterial = lettering;
        properties ??= new MaterialPropertyBlock();
        properties.SetTexture("_MainTex", atlas);
        surface.SetPropertyBlock(properties);
    }
}
