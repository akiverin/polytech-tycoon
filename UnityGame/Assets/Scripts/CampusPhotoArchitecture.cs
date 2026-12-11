using UnityEngine;

// Add the pressed-metal trims to the photograph-based building mesh in its own local space.
// All dimensions are measured from the inner facade and the existing vestibule slab.
internal static class CampusPhotoArchitecture
{
    const float Inner=.025f, Front=3.29f, Top=3.91f;
    const float Left=-4.06f, Right=3.82f;
    static Vector3 Origin=>CampusSite.Entry(0,0,0)-CampusSite.ModelOffset;
    static float CopingHeight(float depth)=>Top-.12f*Mathf.InverseLerp(Inner,Front,depth);

    internal static void FoldCoping(Vector3[] vertices,Color32[] colors,int count)
    {
        Vector3 origin=Origin,across=CampusSite.EntryAcross,outward=CampusSite.EntryOutward;
        for(int i=0;i<count;i++){
            Vector3 p=vertices[i];
            // The shallow cap overlaps the edge of the fascia by three centimetres.
            // Pitch both the cap and its supporting fascia together, preserving their thickness.
            if(p.y<3.829f || p.y>Top+.001f)continue;
            Vector3 delta=p-origin;
            float x=Vector3.Dot(delta,across),depth=Vector3.Dot(delta,outward);
            if(x<Left-.002f || x>Right+.002f || depth<Inner-.002f || depth>Front+.002f)continue;
            p.y+=CopingHeight(depth)-Top;
            vertices[i]=p;
            // Keep the enamel fascia red, weather the exposed zinc distinctly.
            if(colors[i].r==215 && colors[i].g==123)
                colors[i]=new Color32(175,153,132,255);
        }
    }

    internal static CampusPropMesh EntranceTrim()
    {
        var trim=new CampusPropMesh(CampusFinish.Plain);
        Vector3 p=Origin;
        var basis=Matrix4x4.identity;
        basis.SetColumn(0,CampusSite.EntryAcross);
        basis.SetColumn(2,CampusSite.EntryOutward);
        basis.SetColumn(3,new Vector4(p.x,p.y,p.z,1));
        trim.Place(basis);
        Color light=CampusPropMesh.Ink("CEB297"),shadow=CampusPropMesh.Ink("987E72");
        // Raised standing seams follow the actual folded deck and drain out to the front drip edge.
        foreach(float x in new[]{-3.23f,-1.66f,-.09f,1.48f,3.05f}){
            Vector3 a=new(x,CopingHeight(Front),Front),b=new(x,CopingHeight(Inner),Inner);
            Vector3 fold=new(.028f,.055f,0),lip=Vector3.right*.056f;
            trim.Face(light,a,b,b+fold,a+fold);
            trim.Face(shadow,a+fold,b+fold,b+lip,a+lip);
        }
        trim.Box((Left+Right)*.5f,CopingHeight(Front)+.009f,Front,Right-Left+.072f,.067f,.091f,"CF8D6D");
        trim.Box((Left+Right)*.5f,3.129f,Front+.023f,Right-Left-.01f,.041f,.058f,"8F5147");

        // Brackets hold a double-sided projecting enamel plaque above the outer jamb.
        const float side=3.52f,run=3.49f,h=2.72f;
        trim.Box(side,3.06f,3.28f,.081f,.073f,.67f,"526267");
        trim.Box(side,2.994f,run,.068f,.19f,.069f,"445761");
        trim.Box(side,h,run,.115f,.52f,.47f,"213D53");
        foreach(float sign in new[]{-1f,1f}){
            float x=side+sign*.063f;
            trim.Box(x,h,run,.014f,.445f,.405f,"307782");
            trim.Box(x+sign*.011f,h,run,.012f,.28f,.058f,"F5DA95");
            foreach(float y in new[]{h-.132f,h+.132f})
                trim.Box(x+sign*.011f,y,run,.012f,.035f,.138f,"F5DA95");
        }
        // Glazing remains on the existing light circuits; the gaskets sit just proud of the panes.
        foreach(float center in new[]{-.739f,.523f}){
            foreach(float jamb in new[]{-.548f,.548f})
                trim.Box(center+jamb,1.674f,3.125f,.032f,1.515f,.035f,"2B4D61");
            trim.Box(center,2.423f,3.124f,1.125f,.034f,.036f,"587389");
            trim.Box(center,1.011f,3.124f,1.125f,.075f,.036f,"67808D");
            trim.Box(center,1.504f,3.135f,.935f,.048f,.055f,"A5AFAA");
        }
        return trim;
    }
}
