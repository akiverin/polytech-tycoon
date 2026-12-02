using UnityEngine;

internal static class CampusFence
{
    const string Iron="3E5356", Cap="6B8180", Stone="A58D76", Mortar="C5AA88";
    static readonly Vector3[] Outline={
        new(-15.4f,0,-7.3f), new(-11.0f,0,-7.3f), new(-6.0f,0,-6.40f),
        new(12.85f,0,-6.40f), new(15.7f,0,-2.3f), new(15.7f,0,22.95f),
        new(12.3f,0,23.50f), new(-10.7f,0,23.50f),new(-13.2f,0,13.3f)
    };

    static float Gateway(int segment,float length,float dz)=>segment switch{
        2=>-.72f-Outline[segment].x,4=>length*.56f,6=>Outline[segment].x-6f,
        8=>(-3.1f-Outline[segment].z)/dz,_=>-1
    };

    static float GateWidth(int segment)=>segment==2?4.7f:segment==6?3.2f:2.55f;

    internal static Vector3 PlantFoot(float x,float y,float z,bool shrub)
    {
        var spot=new Vector3(x,y,z);
        float clearance=shrub?.79f:.52f;
        for(int i=0;i<Outline.Length;i++){
            Vector3 a=Outline[i],direction=Outline[(i+1)%Outline.Length]-a;
            float length=direction.magnitude;
            direction/=length;
            float along=Vector3.Dot(spot-a,direction);
            if(along<0 || along>length)continue;
            float gate=Gateway(i,length,direction.z);
            if(gate>0 && Mathf.Abs(along-gate)<GateWidth(i)*.5f+.18f)continue;
            var inward=Vector3.Cross(direction,Vector3.up);
            float distance=Vector3.Dot(spot-a,inward);
            if(Mathf.Abs(distance)>=clearance)continue;
            spot+=inward*(Mathf.Sign(distance)*clearance-distance);
        }
        return spot;
    }

    internal static Transform Build(Transform parent)
    {
        var mesh=new CampusPropMesh();
        for(int i=0;i<Outline.Length;i++){
            Vector3 a=Outline[i],b=Outline[(i+1)%Outline.Length];
            Vector3 forward=(b-a).normalized;
            float length=Vector3.Distance(a,b);
            mesh.Place(a,Quaternion.LookRotation(forward));
            Pillar(mesh,0,false);
            float center=Gateway(i,length,forward.z);
            float opening=GateWidth(i);
            if(center<=0){Rail(mesh,0,length);continue;}
            float left=center-opening*.5f,right=center+opening*.5f;
            Rail(mesh,0,left);Rail(mesh,right,length);
            Pillar(mesh,left,true);Pillar(mesh,right,true);
        }
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        Transform fence=mesh.Build(parent,"Кирпичные столбы и металлическая ограда",ink,Vector3.zero);
        fence.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
        return fence;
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
