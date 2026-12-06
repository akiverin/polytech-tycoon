using System.Collections.Generic;
using UnityEngine;

internal static class CampusSite
{
    internal const float ModelScale=56f/23.8f, ModelNorth=14f;
    internal const float DriveZ=6f, GateX=-33.3f, ParkingZ=1.6f;
    internal static readonly Vector3 ModelOffset=new(0,0,ModelNorth);
    internal static Vector3 Point(float x,float z,float y=.12f)=>new(x,y,z);

    // The entrance in the photo mesh is measured along the east half of the folded facade.
    static readonly Vector3 FacadeOrigin=Point(-.65f*ModelScale,2.65f*ModelScale+ModelNorth,0);
    static readonly Vector3 FacadeRight=new Vector3(11.95f,0,-.8f).normalized;
    static readonly Vector3 FacadeOut=Vector3.Cross(Vector3.up,FacadeRight);
    internal static Vector3 Entry(float offset,float depth,float height)
        =>FacadeOrigin+FacadeRight*(ModelScale*new Vector2(11.95f,.8f).magnitude*.535f+offset)+FacadeOut*depth+Vector3.up*height;

    internal static readonly Vector3 EntryFoot=Entry(0,5.46f,.12f);
    internal static readonly Vector3 EntryDoor=Entry(0,3.105f,.59f);
    internal static readonly Vector3[] EntrySteps={
        Entry(0,5.22f,.148f),Entry(0,4.84f,.295f),Entry(0,4.48f,.443f),Entry(0,4.1f,.59f),EntryDoor
    };
    internal static readonly Vector3[] Waterfront={
        Point(-36.9f,-2.68f),Point(-28.5f,-3.3f),Point(-23.5f,-4.65f),Point(-16,-3.3f),
        Point(-8,-5.00f),Point(-1,-5.35f),Point(8,-4.6f),Point(16,-3.95f),Point(23.8f,-4),
        Point(35,-2.3f),Point(46,-1.2f)
    };
    internal static readonly Vector3[] Approach={
        Waterfront[6],Point(8,1.3f),Point(10.3f,7.8f),EntryFoot
    };
    internal static readonly Vector3[] AdmissionWalk=System.Linq.Enumerable.ToArray(
        System.Linq.Enumerable.Concat(System.Linq.Enumerable.Concat(
            System.Linq.Enumerable.Take(Waterfront,6),Approach),EntrySteps));
    internal static readonly Vector3[] WestWalk={
        Waterfront[1],Point(-31.25f,1.9f),Point(-31.25f,9.3f),Point(-31.4f,23),Point(-31.5f,43),Point(-31.6f,70)
    };
    internal static readonly Vector3[] GardenWalk={
        WestWalk[5],Point(-14,69),Point(10,69),Point(30,67.5f),Point(36,59),Point(36,39),
        Point(34.5f,28),Point(34.5f,12),Point(29,6),Waterfront[8]
    };
    internal static readonly Vector3[] FrontWalk={
        WestWalk[2],Point(-28.5f,8.85f),Point(-21,9.0f),Point(-10,10.15f),Point(2,10.25f),
        Point(9,10.3f),EntryFoot,Point(24,11.3f),GardenWalk[7]
    };
    internal static readonly Vector3[] ParkingWalk={
        Point(-26,-.95f),Point(-7,-.95f),Point(5.2f,-.95f),Approach[1]
    };
    internal static readonly Vector3[] CheckpointWalk={ Waterfront[0],Point(-35.25f,-1.05f),Point(-35.25f,1.25f) };
    static readonly Vector3[] RampWalk={
        Entry(4.5f,8.47f,.012f),Entry(4.5f,9.2f,.012f),Point(17,8.1f),Approach[2]
    };
    internal static readonly Vector3[] CircuitWalk={GardenWalk[6],Point(39,29),Point(43,31)};
    internal static readonly Vector3[] ParkWalk={GardenWalk[3],Point(32,61.7f)};
    internal static IEnumerable<Vector3[]> Walks
    {
        get{
            yield return Waterfront;yield return Approach;yield return WestWalk;yield return GardenWalk;
            yield return FrontWalk;yield return ParkingWalk;yield return CheckpointWalk;
            yield return CircuitWalk;yield return ParkWalk;
        }
    }

    internal static float Distance(Vector3[] route)
    {
        float length=0;
        for(int i=1;i<route.Length;i++)length+=Vector3.Distance(route[i-1],route[i]);
        return length;
    }

    internal static Vector3 AtDistance(Vector3[] route,float distance,out Vector3 direction)
    {
        for(int i=1;i<route.Length;i++){
            direction=route[i]-route[i-1];
            float length=direction.magnitude;
            if(distance<=length || i==route.Length-1)
                return Vector3.MoveTowards(route[i-1],route[i],distance);
            distance-=length;
        }
        direction=Vector3.forward;
        return route[0];
    }

    internal static float EntryHeight(Vector3 position)
    {
        float depth=Vector3.Dot(position-EntryDoor,FacadeOut)+3.105f;
        if(depth>5.28f)return .12f;
        if(depth>4.91f)return .148f;
        if(depth>4.54f)return .295f;
        return depth>4.17f?.443f:.59f;
    }

    internal static float BayX(int bay)=>-24f+bay*3.1f;
    internal const int BayCount=6;

    internal static bool KeepTree(float x,float z)
    {
        float road=CampusTraffic.Road(z,0).x;
        if(Mathf.Abs(x-road)<7.3f)return false;
        // Front wings and historic T footprint have different courtyard clearances.
        float fold=ModelNorth+2.65f*ModelScale+(x+.65f*ModelScale)*(x<-.65f*ModelScale?4.65f/11.85f:-.80f/11.95f);
        if(x>-30.9f && x<28.0f && z>fold-1.6f && z<fold+13.3f)return false;
        if(x>-11f && x<2.6f && z>28 && z<57 || x>-30 && x<23 && z>54 && z<67.5f)return false;
        if(x>4 && x<24.5f && z>9 && z<20)return false;
        if(x>-42 && x<12 && z>2.9f && z<9.0f)return false;
        if(x>-29 && x<-5 && z>-.9f && z<5.4f)return false;
        if(x>-38.5f && x<-32.1f && z>-.7f && z<12.5f)return false;
        var point=Point(x,z);
        foreach(var path in Walks)
            for(int i=1;i<path.Length;i++){
                var a=path[i-1];var v=path[i]-a;
                float t=Mathf.Clamp01(Vector3.Dot(point-a,v)/v.sqrMagnitude);
                if((point-a-v*t).sqrMagnitude<2.25f)return false;
            }
        return true;
    }

    internal static IEnumerable<(float x,float z,float height,int kind,bool flip)> Woodland()
    {
        // Denser deciduous belts flank the gate and screen the parking. Firs punctuate the campus end.
        var random=new System.Random(1406);
        float Pick(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        var planted=new List<Vector2>();
        var belts=new[]{
            new Rect(-38,11,7,47),new Rect(-57,-6,8,66),new Rect(-31,-2.62f,35,3.75f),
            new Rect(-28,33,18,19),new Rect(1,34,21,19),
            new Rect(-26,65,56,11),new Rect(25,1,7,8)
        };
        foreach(var belt in belts)
            for(int i=0;i<Mathf.CeilToInt(belt.width*belt.height*.34f);i++){
                float x=Pick(belt.xMin,belt.xMax),z=Pick(belt.yMin,belt.yMax);
                var site=new Vector2(x,z);
                if(!KeepTree(x,z) || planted.Exists(other=>(site-other).sqrMagnitude<6.2f))continue;
                planted.Add(site);
                yield return (x,z,Pick(4.0f,9.1f),i%8==0?4:i%4,random.Next(2)==0);
                if(i%3==0)yield return (x+.8f,z+.75f,Pick(.75f,1.45f),8+i%3,false);
            }
    }

    internal static void Build(Transform parent,Shader shader)
    {
        var ink=new Material(shader);
        var hardscape=new CampusPropMesh();
        Strip(hardscape,EntryStepsGround(),2.55f,.015f,new Color32(169,162,147,255));
        Strip(hardscape,RampWalk,1.56f,.014f,new Color32(169,162,147,255));
        var street=CampusTraffic.Road(DriveZ,4.4f);
        var drive=new[]{street,Point(GateX,DriveZ),Point(-25,DriveZ),Point(-10,DriveZ),Point(4.7f,DriveZ)};
        Strip(hardscape,drive,5.15f,.114f,new Color32(113,113,105,255));
        hardscape.Box(-15.9f,-.04f,1.82f,20.8f,.301f,4.75f,"73746E");
        hardscape.Box(-15.9f,.115f,1.82f,20.8f,.012f,4.75f,"797A72");
        hardscape.Box(-15.9f,.10f,-.59f,21.0f,.26f,.18f,"AA9E89");
        for(int i=0;i<=BayCount;i++)hardscape.Box(BayX(i)-1.55f,.123f,1.83f,.07f,.007f,4.10f,"D5CBAB");
        hardscape.Box(-16.25f,.123f,-.23f,18.65f,.007f,.07f,"D5CBAB");
        for(int i=0;i<4;i++){
            float x=-22.9f+i*1.14f;
            hardscape.Box(x,2.23f,10.38f,.078f,4.46f,.078f,"CAC9BA");
            hardscape.Box(x,.16f,10.38f,.27f,.32f,.27f,"8B8879");
        }
        hardscape.Box(-25.08f,.127f,1.6f,.06f,.010f,.65f,"E0D4B4");
        hardscape.Box(-24.92f,.127f,1.89f,.32f,.010f,.062f,"E0D4B4");
        hardscape.Box(-24.92f,.127f,1.62f,.32f,.010f,.062f,"E0D4B4");
        hardscape.Box(-24.78f,.127f,1.76f,.06f,.010f,.27f,"E0D4B4");
        foreach(float z in new[]{3.95f,4.72f,5.49f,6.26f,7.03f,7.80f})
            hardscape.Box(-31.25f,.122f,z,1.65f,.012f,.28f,"CAC1A7");
        var roads=new Material(ink);
        roads.EnableKeyword("CAMPUS_PAVING");
        hardscape.Build(parent,"Внутренний проезд и парковка сотрудников",roads,Vector3.zero);
        Checkpoint(parent,ink);
    }

    static Vector3[] EntryStepsGround()=>new[]{Approach[2],Entry(0,5.26f,.02f)};
    static void Strip(CampusPropMesh mesh,Vector3[] path,float width,float height,Color32 paint)
    {
        Vector3 Edge(int i)
        {
            var a=(path[i]-path[Mathf.Max(0,i-1)]).normalized;
            var b=(path[Mathf.Min(path.Length-1,i+1)]-path[i]).normalized;
            var n=Vector3.Cross(Vector3.up,(a+b).normalized);
            return n*(width*.5f/Mathf.Max(.72f,Vector3.Dot(n,Vector3.Cross(Vector3.up,i==0?b:a))));
        }
        for(int i=1;i<path.Length;i++){
            var a=path[i-1];var b=path[i];a.y=b.y=height;
            var u=Edge(i-1);var v=Edge(i);
            mesh.Face(paint,a-u,b-v,b+v,a+u);
            mesh.Face((Color)paint*.81f,a-u+Vector3.down*.24f,b-v+Vector3.down*.24f,b-v,a-u);
            mesh.Face((Color)paint*.78f,a+u,b+v,b+v+Vector3.down*.24f,a+u+Vector3.down*.24f);
        }
    }

    static void Checkpoint(Transform parent,Material ink)
    {
        var post=new CampusPropMesh();
        post.Box(0,.12f,0,2.1f,.30f,2.04f,"8A8776");
        post.Box(0,1.29f,0,1.80f,2.40f,1.67f,"7D8989");
        post.Box(0,2.59f,0,2.07f,.26f,1.94f,"93A09D");
        post.Box(-.915f,1.71f,0,.035f,.97f,1.33f,"CAD0BF");
        post.Box(-.936f,1.71f,0,.028f,.83f,1.19f,"526971");
        post.Box(0,1.71f,-.852f,1.44f,.98f,.033f,"C6CEC3");
        post.Box(0,1.71f,-.872f,1.33f,.83f,.023f,"5A747B");
        post.Box(.19f,1.71f,-.89f,.045f,.84f,.023f,"C9D0C3");
        post.Box(.915f,1.14f,.02f,.045f,1.86f,.86f,"5E6D6D");
        post.Box(.945f,1.69f,.02f,.035f,.64f,.69f,"415961");
        post.Box(.947f,1.04f,-.29f,.061f,.042f,.08f,"B7BBB0");
        post.Box(-.39f,1.89f,-.894f,.31f,.235f,.025f,"DAD8C3");
        post.Box(-.38f,1.91f,-.911f,.20f,.032f,.012f,"7E8172");
        post.Box(-.31f,2.79f,-.60f,.075f,.33f,.072f,"495654");
        post.Box(-.31f,2.94f,-.66f,.193f,.15f,.20f,"555F5C");
        post.Box(-.31f,2.94f,-.77f,.126f,.098f,.022f,"D6CEAA");
        post.Build(parent,"Серая будка КПП",ink,Point(GateX,9.93f,0));

        var fittings=new CampusPropMesh();
        fittings.Box(GateX,.52f,8.59f,.38f,.94f,.38f,"DBA440");
        fittings.Box(GateX,.92f,8.59f,.40f,.13f,.40f,"636A61");
        fittings.Box(GateX,.54f,3.38f,.15f,.88f,.16f,"BB9C67");
        for(float z=-1.52f;z<=3.24f;z+=.241f){
            fittings.Box(GateX,.89f,z,.047f,1.66f,.052f,"4C5855");
        }
        foreach(float height in new[]{.29f,1.51f})
            fittings.Box(GateX,height,.85f,.066f,.055f,4.81f,"4C5855");
        foreach(float z in new[]{-1.55f,1.03f,3.28f,9.2f,11.52f})
            fittings.Box(GateX,.94f,z,.115f,1.79f,.115f,"58605A");
        fittings.Box(-35.34f,.09f,1.08f,2.97f,.11f,3.28f,"9F9886");
        fittings.Box(-35.4f,.153f,1.08f,.055f,.018f,3.02f,"CDC2A8");
        fittings.Build(parent,"Ограда и площадка для велопарковки у КПП",ink,Vector3.zero);
    }

}
