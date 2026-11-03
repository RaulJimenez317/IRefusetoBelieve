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
        if (text == null) text = GetComponent<TextMesh>();
        if (text == null) return;
        var atlas = text.font != null ? text.font.material.mainTexture : null;
        if (atlas == null) return;
        if (surface == null) surface = GetComponent<MeshRenderer>();
        if (surface == null) return;
        surface.sharedMaterial = lettering;
        properties ??= new MaterialPropertyBlock();
        properties.SetTexture("_MainTex", atlas);
        surface.SetPropertyBlock(properties);
    }
}
