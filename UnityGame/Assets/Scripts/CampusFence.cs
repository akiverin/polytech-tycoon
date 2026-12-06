using UnityEngine;

internal static class CampusFence
{
    const string Iron="3E5356", Cap="6B8180", Stone="A58D76", Mortar="C5AA88";
    static Vector3 Boundary(float z,float setback)=>CampusSite.Point(CampusStreet.SidewalkEdgeX(z)+setback,z,0);

    // Stay on the campus side of the sidewalk; the woodland drives run inside this boundary.
    static readonly Vector3[] Outline={
        new(CampusSite.GateX,0,CampusSite.GateZ+2.78f),Boundary(1.3f,4.45f),Boundary(9.7f,3.8f),
        Boundary(17.2f,3.1f),Boundary(33,2.65f),Boundary(54.5f,2.95f),Boundary(70.5f,2.9f),
        new(-23.3f,0,80.8f),new(-13.8f,0,84.8f),new(25.3f,0,85.6f),
        new(45.3f,0,88.6f),new(61.0f,0,82.4f),new(73.5f,0,67.1f),
        new(75.4f,0,51.4f),new(70.2f,0,33.6f),new(66.2f,0,22.0f),new(61.7f,0,17.1f)
    };
    static readonly Vector3[] ShoreReturn={
        new(CampusSite.GateX,0,CampusSite.GateZ-2.70f),new(-37.45f,0,CampusSite.GateZ-3.85f)
    };

    static readonly System.Collections.Generic.List<Vector2>[] GateGaps=BuildGateGaps(Outline);
    static readonly System.Collections.Generic.List<Vector2>[] ShoreGaps=BuildGateGaps(ShoreReturn);

    static System.Collections.Generic.List<Vector2>[] BuildGateGaps(Vector3[] trace)
    {
        var gaps=new System.Collections.Generic.List<Vector2>[trace.Length-1];
        for(int i=0;i<gaps.Length;i++)gaps[i]=CampusLakeside.Openings(trace[i],trace[i+1]);
        return gaps;
    }

    internal static Vector3 PlantFoot(float x,float y,float z,bool shrub)
    {
        var spot=new Vector3(x,y,z);
        float clearance=shrub?.79f:.52f;
        for(int i=0;i<Outline.Length-1;i++){
            Vector3 a=Outline[i],direction=Outline[i+1]-a;
            float length=direction.magnitude;
            direction/=length;
            float along=Vector3.Dot(spot-a,direction);
            if(along<0 || along>length)continue;
            bool opening=false;
            foreach(var gap in GateGaps[i]){
                if(along>=gap.x-.21f && along<=gap.y+.21f){opening=true;break;}
            }
            if(opening)continue;
            var inward=Vector3.Cross(direction,Vector3.up);
            float distance=Vector3.Dot(spot-a,inward);
            if(Mathf.Abs(distance)>=clearance)continue;
            spot+=inward*((distance>=0?1:-1)*clearance-distance);
        }
        return spot;
    }

    internal static Transform Build(Transform parent)
    {
        var mesh=new CampusPropMesh();
        Append(mesh,Outline,GateGaps);
        Append(mesh,ShoreReturn,ShoreGaps);
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        Transform fence=mesh.Build(parent,"Кирпичные столбы и металлическая ограда",ink,Vector3.zero);
        fence.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
        return fence;
    }

    static void Append(CampusPropMesh mesh,Vector3[] trace,System.Collections.Generic.List<Vector2>[] openings)
    {
        for(int i=0;i<trace.Length-1;i++){
            Vector3 a=trace[i],b=trace[i+1];
            Vector3 forward=(b-a).normalized;
            float length=Vector3.Distance(a,b);
            var rotation=Quaternion.LookRotation(forward);
            float next=0;
            foreach(var gap in openings[i]){
                mesh.Place(a,rotation);
                if(gap.x>next+.13f){
                    if(next==0)Pillar(mesh,0,false);
                    Rail(mesh,next,gap.x);
                }
                if(gap.x>.13f)Gate(mesh,a,forward,rotation,gap.x,1);
                if(gap.y<length-.13f)Gate(mesh,a,forward,rotation,gap.y,-1);
                next=gap.y;
            }
            mesh.Place(a,rotation);
            if(next==0)Pillar(mesh,0,false);
            if(next<length-.13f){
                Rail(mesh,next,length);
                if(i==trace.Length-2)Pillar(mesh,length,true);
            }
        }
    }

    static void Gate(CampusPropMesh mesh,Vector3 start,Vector3 forward,Quaternion rotation,float at,int hand)
    {
        mesh.Place(start,rotation);
        Pillar(mesh,at,true);
        Vector3 inward=Vector3.Cross(forward,Vector3.up);
        var pivot=start+forward*(at+hand*.14f)+inward*.165f;
        mesh.Place(pivot,Quaternion.LookRotation(inward));
        const float span=.78f;
        mesh.Box(0,.35f,span*.50f,.075f,.074f,span,"544D46");
        mesh.Box(0,1.055f,span*.50f,.081f,.075f,span,"455C58");
        mesh.Box(0,.71f,span-.02f,.068f,.78f,.066f,"5A7168");
        for(int bar=1;bar<=4;bar++)
            mesh.Box(0,.705f,bar*.145f,.037f,.68f,.038f,"536865");
        mesh.Box(0,.824f,span+.022f,.088f,.060f,.061f,"D5AD75");
        mesh.Box(0,.90f,.045f,.095f,.076f,.098f,"8F8F78");
    }

    static void Rail(CampusPropMesh mesh,float a,float b)
    {
        int panels=Mathf.Max(1,Mathf.CeilToInt((b-a)/2.35f));
        float pitch=(b-a)/panels;
        for(int i=0;i<panels;i++){
            float start=a+i*pitch, center=start+pitch*.5f;
            if(i>0)Pillar(mesh,start,false);
            mesh.Box(0,.00f,center,.15f,.29f,pitch-.17f,Stone);
            mesh.Box(0,.155f,center,.185f,.048f,pitch-.15f,Mortar);
            mesh.Box(0,.43f,center,.061f,.055f,pitch-.12f,Iron);
            mesh.Box(0,1.02f,center,.076f,.064f,pitch-.12f,Iron);
            mesh.Box(0,1.054f,center,.082f,.020f,pitch-.14f,Cap);
            int bars=Mathf.Max(2,Mathf.FloorToInt(pitch/.192f));
            for(int picket=1;picket<bars;picket++){
                float z=start+picket*pitch/bars;
                mesh.Box(0,.737f,z,.045f,.608f,.046f,Iron);
                mesh.Box(0,.832f,z,.060f,.061f,.060f,Cap);
            }
        }
    }

    static void Pillar(CampusPropMesh mesh,float z,bool gate)
    {
        float width=gate?.36f:.25f, height=gate?1.39f:1.13f;
        mesh.Box(0,.127f,z,width+.078f,.292f,width+.055f,"786C5D");
        mesh.Box(0,(height+.22f)*.5f,z,width,height-.22f,width,Stone);
        for(float y=.38f;y<height-.10f;y+=.19f)
            mesh.Box(0,y,z,width+.004f,.024f,width+.004f,"B09579");
        mesh.Box(0,height+.027f,z,width+.079f,.085f,width+.079f,Mortar);
        mesh.Box(0,height+.085f,z,width+.037f,.034f,width+.037f,Cap);
        if(gate)mesh.Box(-width*.55f,1.025f,z,.055f,.179f,.19f,"819998");
    }
}
