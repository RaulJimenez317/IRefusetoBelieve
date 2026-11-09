using UnityEngine;
using UnityEngine.UI;

/// <summary>Small original vector silhouettes for the four existing portal zones. Presentation only.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PortalZoneGlyph : MaskableGraphic
{
    public MonsterDestination.Zone zone;
    public override Texture mainTexture => Texture2D.whiteTexture;
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var r=rectTransform.rect;
        void Line(float ax,float ay,float bx,float by,float weight=1.6f)
        {
            Vector2 a=new(r.xMin+ax*r.width,r.yMin+ay*r.height),b=new(r.xMin+bx*r.width,r.yMin+by*r.height);
            Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*weight*.5f;int i=mesh.currentVertCount;
            mesh.AddVert(a-n,color,Vector2.zero);mesh.AddVert(a+n,color,Vector2.zero);mesh.AddVert(b+n,color,Vector2.zero);mesh.AddVert(b-n,color,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
        if(zone==MonsterDestination.Zone.Garden)
        {
            Line(.5f,.13f,.5f,.8f);Line(.27f,.14f,.73f,.14f);
            Line(.5f,.85f,.2f,.57f);Line(.2f,.57f,.5f,.39f);Line(.5f,.39f,.8f,.57f);Line(.8f,.57f,.5f,.85f);
            Line(.5f,.5f,.3f,.3f);Line(.5f,.5f,.7f,.3f);
        }
        else if(zone==MonsterDestination.Zone.Basement)
        {
            Line(.15f,.83f,.85f,.83f);Line(.18f,.83f,.18f,.18f);Line(.18f,.18f,.85f,.18f);
            Line(.25f,.68f,.4f,.68f);Line(.4f,.68f,.4f,.52f);Line(.4f,.52f,.57f,.52f);Line(.57f,.52f,.57f,.36f);Line(.57f,.36f,.76f,.36f);Line(.76f,.36f,.76f,.2f);
        }
        else
        {
            Line(.16f,.65f,.5f,.9f);Line(.5f,.9f,.84f,.65f);Line(.24f,.65f,.24f,.15f);Line(.76f,.65f,.76f,.15f);Line(.24f,.15f,.76f,.15f);
            Line(.44f,.15f,.44f,.4f);Line(.56f,.15f,.56f,.4f);Line(.44f,.4f,.56f,.4f);
            if(zone==MonsterDestination.Zone.Floor2){Line(.24f,.56f,.76f,.56f);Line(.36f,.62f,.36f,.72f);Line(.64f,.62f,.64f,.72f);}
            else {Line(.24f,.56f,.76f,.56f);Line(.36f,.43f,.36f,.5f);Line(.64f,.43f,.64f,.5f);}
        }
    }
}
