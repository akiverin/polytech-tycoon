using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Each platform is authored looking in its own direction of travel. The local
// negative-X edge faces the vehicle doors and stays open along the entire bay.
internal sealed class CampusStopModels
{
    const string Iron="344D54", Zinc="6F8C88", Teal="457F80", Honey="D5A36F";
    const float CanopyZ=-.80f, PlatformEnd=3.85f, Deck=.213f;
    readonly Material ink, enamel, glass, lamps;

    internal CampusStopModels(Material baseInk)
    {
        ink=baseInk;
        enamel=new Material(ink){mainTexture=Resources.Load<Texture2D>("CampusModel/street-stop")};
        glass=new Material(enamel){renderQueue=(int)RenderQueue.Transparent};
        glass.SetInt("_Src",(int)BlendMode.SrcAlpha);
        glass.SetInt("_Dst",(int)BlendMode.OneMinusSrcAlpha);
        glass.SetInt("_Write",0);
        lamps=new Material(ink);
        lamps.SetFloat("_CampusFacade",3);
    }

    internal Transform Build(Transform parent,Vector3 position,Quaternion orientation,bool tram)
    {
        var metal=new CampusPropMesh();
        var graphics=new AtlasFaces();
        var lenses=new CampusPropMesh(CampusFinish.Plain);
        BuildIsland(metal,tram);
        if(tram)BuildConnection(metal);
        BuildMarker(metal,graphics,lenses,tram);
        var panes=new AtlasFaces();
        if(!tram)BuildShelter(metal,graphics,panes,lenses);
        var stop=metal.Build(parent,tram?"Прянишникова · трамвай":"Прянишникова · автобус",ink,position);
        stop.localRotation=orientation;
        graphics.Build(stop,"Эмалированные указатели и карта",enamel);
        if(!tram)panes.Build(stop,"Стекло павильона",glass);
        lenses.Build(stop,"Свет остановки",lamps,Vector3.zero);
        return stop;
    }

    static Color32 Paint(string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        return color;
    }

    static void BuildIsland(CampusPropMesh frame,bool tram)
    {
        float half=tram?.53f:.775f;
        const float end=PlatformEnd,cut=.18f,deck=Deck;
        var rim=new[]{
            new Vector3(-half+cut,deck,-end),new Vector3(half-cut,deck,-end),
            new Vector3(half,deck,-end+cut),new Vector3(half,deck,end-cut),
            new Vector3(half-cut,deck,end),new Vector3(-half+cut,deck,end),
            new Vector3(-half,deck,end-cut),new Vector3(-half,deck,-end+cut)
        };
        frame.Face(Paint("D4C7AF"),rim);
        for(int i=0;i<rim.Length;i++){
            Vector3 a=rim[i],b=rim[(i+1)%rim.Length];
            frame.Face(Paint(i%3==0?"A2927E":"AFA38C"),a,b,b-Vector3.up*.184f,a-Vector3.up*.184f);
        }
        // Slabs are one solid deck. Only the expansion joints and tactile edge sit above it.
        for(int joint=-4;joint<=4;joint++)
            frame.Box(.07f,.215f,joint*.79f,half*2-.25f,.003f,.025f,"AEAA99");
        for(int tile=0;tile<20;tile++){
            float z=-3.52f+tile*.37f;
            frame.Box(-half+.124f,.223f,z,.141f,.017f,.326f,"D8AD67");
            frame.Box(-half+.141f,.234f,z-.013f,.023f,.009f,.221f,"ECD098");
        }
    }

    static void BuildConnection(CampusPropMesh frame)
    {
        // A narrow island joins the platform to the zebra, clear of the rails and bus lane.
        const float start=PlatformEnd-.05f,end=CampusTraffic.StopApproach-.71f;
        const float half=.415f,kerb=.180f;
        var a=new Vector3(-half,Deck-.004f,start);var b=new Vector3(half,Deck-.004f,start);
        var c=new Vector3(half,kerb,end);var d=new Vector3(-half,kerb,end);
        frame.Face(Paint("C1BAA4"),a,b,c,d);
        frame.Face(Paint("837F71"),a,d,d-Vector3.up*.067f,a-Vector3.up*.092f);
        frame.Face(Paint("837F71"),b,b-Vector3.up*.092f,c-Vector3.up*.067f,c);
        for(int i=1;i<=5;i++){
            float t=i/6f;
            frame.Box(0,Mathf.Lerp(a.y,d.y,t)+.0025f,Mathf.Lerp(start,end,t),half*2,.005f,.023f,"A6A28D");
        }
    }

    static void BuildMarker(CampusPropMesh frame,AtlasFaces art,CampusPropMesh lights,bool tram)
    {
        float x=tram?.31f:.54f;
        const float z=2.57f;
        string rim=tram?"466788":Teal;
        frame.Box(x,.276f,z,.200f,.126f,.240f,"8F9282");
        frame.Box(x,1.31f,z,.095f,1.99f,.116f,Iron);
        frame.Box(x-.048f,1.40f,z,.015f,1.80f,.049f,Zinc);
        frame.Box(x,2.185f,z,.131f,.60f,.48f,Iron);
        frame.Box(x,2.195f,z,.147f,.54f,.466f,rim);
        frame.Box(x,2.503f,z,.156f,.051f,.49f,Zinc);
        frame.Box(x,1.17f,z,.147f,.72f,.405f,Iron);
        for(int side=-1;side<=1;side+=2){
            art.Plate(x+side*.075f,2.198f,z,.43f,.50f,side,tram?26:0,18,24,28);
            art.Plate(x+side*.077f,1.17f,z,.367f,.605f,side,54,17,42,56);
        }
        lights.Box(x,1.86f,z,.150f,.042f,.35f,tram?"F7C17B":"D0E7C3");
    }

    static void BuildShelter(CampusPropMesh frame,AtlasFaces art,AtlasFaces panes,CampusPropMesh lamps)
    {
        const float rear=.55f;
        const float roofHalf=1.60f;
        const string Timber="B47F58",Pale="ADC5B8";
        CampusBenches.LitterBin(frame,.52f,.213f,1.43f);
        // Cantilevers put the posts behind the passenger bench and free the kerb.
        foreach(float end in new[]{-1.42f,1.42f}){
            float z=CanopyZ+end;
            frame.Box(rear,.266f,z,.21f,.106f,.20f,"929485");
            frame.Box(rear,1.28f,z,.120f,1.94f,.132f,Iron);
            frame.Box(rear-.059f,1.26f,z-.020f,.017f,1.79f,.049f,Zinc);
            Vector3 a=new(rear-.056f,1.78f,z),b=new(.036f,2.178f,z);
            var depth=Vector3.forward*.046f;var thickness=Vector3.up*.077f;
            frame.Face(Paint(Iron),a-depth,b-depth,b+thickness-depth,a+thickness-depth);
            frame.Face(Paint(Zinc),a+depth,a+thickness+depth,b+thickness+depth,b+depth);
            frame.Face(Paint("698279"),a-depth,b-depth,b+depth,a+depth);
        }
        frame.Box(rear,.75f,CanopyZ,.071f,.054f,2.81f,Zinc);
        frame.Box(rear,1.91f,CanopyZ,.066f,.052f,2.84f,Iron);
        for(int bay=0;bay<3;bay++){
            float z=CanopyZ+(bay-1)*.92f;
            panes.Plate(rear,1.33f,z,.88f,1.10f,-1,99,18,26,40);
            if(bay<2)frame.Box(rear,1.32f,z+.46f,.057f,1.17f,.039f,Zinc);
        }
        frame.Box(rear,1.36f,CanopyZ-.91f,.151f,.835f,.597f,Iron);
        for(int side=-1;side<=1;side+=2)
            art.Plate(rear+side*.077f,1.36f,CanopyZ-.91f,.545f,.749f,side,54,17,42,56);
        foreach(float z in new[]{CanopyZ-.82f,CanopyZ+.82f}){
            frame.Box(.44f,.421f,z,.09f,.40f,.089f,Iron);
            frame.Box(.31f,.583f,z,.33f,.068f,.085f,Zinc);
        }
        for(int slat=0;slat<3;slat++)
            frame.Box(.20f+slat*.098f,.642f,CanopyZ,.091f,.081f,2.12f,slat==1?Honey:Timber,finish:CampusFinish.Timber);
        frame.Box(.465f,.837f,CanopyZ,.067f,.135f,2.11f,Timber);

        // A folded zinc cap and the dark tapered underside read even in silhouette.
        float[] xs={-.735f,-.57f,-.25f,.19f,.46f,.68f};
        float[] ys={2.25f,2.50f,2.68f,2.70f,2.62f,2.42f};
        int[] atlasY={127,119,107,96,88,80};
        for(int j=0;j<xs.Length-1;j++){
            Vector3 a=new(xs[j],ys[j],CanopyZ-roofHalf),b=new(xs[j],ys[j],CanopyZ+roofHalf);
            Vector3 c=new(xs[j+1],ys[j+1],CanopyZ+roofHalf),d=new(xs[j+1],ys[j+1],CanopyZ-roofHalf);
            art.Roof(a,b,c,d,atlasY[j+1],atlasY[j]);
            frame.Face(Paint(Teal),a,d,d-Vector3.up*.075f,a-Vector3.up*.075f);
            frame.Face(Paint(Pale),c,b,b-Vector3.up*.075f,c-Vector3.up*.075f);
        }
        // A folded edge frame follows each end of the arched zinc shell.
        foreach(float z in new[]{CanopyZ-roofHalf-.012f,CanopyZ+roofHalf+.012f}){
            for(int j=0;j<xs.Length-1;j++){
                Vector3 a=new(xs[j],ys[j],z),b=new(xs[j+1],ys[j+1],z),lip=Vector3.up*.052f;
                frame.Face(Paint(Zinc),a,b,b-lip,a-lip);
            }
            Vector3 left=new(xs[0],ys[0]-.045f,z),right=new(xs[5],ys[5]-.045f,z),joint=new(.43f,2.175f,z);
            var flange=Vector3.up*.055f;
            frame.Face(Paint(Iron),left,joint,joint+flange,left+flange);
            frame.Face(Paint(Teal),joint,right,right+flange,joint+flange);
        }
        frame.Box(.0f,2.12f,CanopyZ,.12f,.045f,roofHalf*2,Iron);
        frame.Box(.653f,2.254f,CanopyZ,.044f,.236f,roofHalf*2,Teal);
        frame.Box(-.675f,2.167f,CanopyZ,.067f,.164f,roofHalf*2,Iron);
        frame.Box(-.691f,2.254f,CanopyZ,.071f,.038f,roofHalf*2,"C19A6A");
        frame.Box(-.678f,2.109f,CanopyZ,.074f,.224f,2.34f,Iron);
        art.Plate(-.717f,2.109f,CanopyZ,2.30f,.214f,-1,0,0,96,14);
        lamps.Box(-.436f,2.088f,CanopyZ,.089f,.036f,2.54f,"F5D798");
        foreach(float z in new[]{CanopyZ-roofHalf,CanopyZ+roofHalf})
            lamps.Box(-.54f,2.197f,z,.126f,.055f,.012f,"F0CE85");
    }

    // One point-filtered sheet for all printed and folded surfaces. Half-texel
    // insets keep the small enamel plates clean when viewed nearly edge-on.
    sealed class AtlasFaces
    {
        readonly List<Vector3> pos=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int x,int y,int w,int h)
        {
            int i=pos.Count;
            pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
            float l=(x+.5f)/128f,r=(x+w-.5f)/128f;
            float top=1-(y+.5f)/128f,bottom=1-(y+h-.5f)/128f;
            uv.Add(new(l,bottom));uv.Add(new(r,bottom));uv.Add(new(r,top));uv.Add(new(l,top));
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
        }

        internal void Plate(float x,float y,float z,float w,float h,int side,int u,int v,int tw,int th)
        {
            var half=Vector3.forward*(-side*w*.5f);
            var basePoint=new Vector3(x,y-h*.5f,z);
            var up=Vector3.up*h;
            // A viewer on -X sees -Z to their right.
            Quad(basePoint+half,basePoint-half,basePoint-half+up,basePoint+half+up,u,v,tw,th);
        }

        internal void Roof(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int top,int bottom)
            =>Quad(a,b,c,d,0,top,128,bottom-top+1);

        internal void Build(Transform parent,string title,Material material)
        {
            var mesh=new Mesh{name=title};
            mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            var colors=new Color32[pos.Count];
            for(int i=0;i<colors.Length;i++)colors[i]=new(255,255,255,255);
            mesh.colors32=colors;mesh.UploadMeshData(true);
            var obj=new GameObject(title){layer=8};
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
