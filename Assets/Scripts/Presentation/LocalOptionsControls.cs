using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The same volume/sensitivity controls and preferences in both menus.</summary>
public static class LocalOptionsControls
{
    static readonly Color Paper=new(.95f,.89f,.82f),Gold=new(.80f,.65f,.49f);
    public static Selectable[] Build(Transform parent,TMP_FontAsset font,Action back)
    {
        var volume=Setting(parent,font,"Volumen general",35,0,1,LocalGamePreferences.Volume,LocalGamePreferences.SetVolume);
        var look=Setting(parent,font,"Sensibilidad de cámara",-20,.5f,2,LocalGamePreferences.LookMultiplier,LocalGamePreferences.SetLookMultiplier);
        var modeImage=Image(parent,"Display mode",new Vector2(0,-89),new Vector2(360,36),new Color(.23f,.16f,.18f));
        string Mode()=>LocalGamePreferences.Fullscreen?"Modo: Pantalla completa":"Modo: Ventana";
        var modeText=Text(modeImage.transform,font,Mode(),18,Vector2.zero,new Vector2(350,34),Paper);
        var mode=modeImage.gameObject.AddComponent<Button>();mode.targetGraphic=modeImage;
        mode.onClick.AddListener(()=>{LocalGamePreferences.SetFullscreen(!LocalGamePreferences.Fullscreen);modeText.text=Mode();});
        var image=Image(parent,"Volver",new Vector2(0,-140),new Vector2(196,36),new Color(.33f,.22f,.24f));
        Text(image.transform,font,"Volver",19,Vector2.zero,new Vector2(190,34),Paper);
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>{PlayerPrefs.Save();back();});
        var colors=button.colors;colors.normalColor=new Color(.72f,.65f,.67f);colors.highlightedColor=colors.selectedColor=new Color(1,.8f,.62f);button.colors=colors;
        return new Selectable[]{volume,look,mode,button};
    }
    static Slider Setting(Transform parent,TMP_FontAsset font,string title,float y,float min,float max,float value,Action<float> save)
    {
        Text(parent,font,title,17,new Vector2(-55,y+14),new Vector2(250,25),Paper).alignment=TextAlignmentOptions.Left;
        var number=Text(parent,font,value.ToString("P0"),15,new Vector2(145,y+14),new Vector2(80,25),Gold);
        var track=Image(parent,title,new Vector2(0,y-14),new Vector2(360,21),new Color(.23f,.16f,.18f));
        var handle=Image(track.transform,"Handle",Vector2.zero,new Vector2(20,27),Gold);
        var slider=track.gameObject.AddComponent<Slider>();slider.targetGraphic=handle;slider.handleRect=handle.rectTransform;slider.minValue=min;slider.maxValue=max;slider.value=value;
        slider.onValueChanged.AddListener(v=>{save(v);number.text=v.ToString("P0");});return slider;
    }
    static RectTransform Node(Transform parent,string name,Vector2 position,Vector2 size)
    {var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(parent,false);t.anchorMin=t.anchorMax=Vector2.one*.5f;t.anchoredPosition=position;t.sizeDelta=size;return t;}
    static Image Image(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
    {var image=Node(parent,name,pos,size).gameObject.AddComponent<Image>();image.color=color;return image;}
    static TMP_Text Text(Transform parent,TMP_FontAsset font,string value,int size,Vector2 pos,Vector2 bounds,Color color)
    {var t=Node(parent,value,pos,bounds).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
}
