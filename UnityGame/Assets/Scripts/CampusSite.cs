using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal static class CampusSite
{
    internal const float ModelScale=56f/23.8f, ModelNorth=19f;
    internal const float LawnY=-.14f, WalkY=LawnY+.03f;
    internal const float DriveZ=-7.25f, DriveMouth=3.85f, GateX=-36.8f, GateZ=-7.7f, DriveHalfWidth=2.38f;
    internal const float ParkingZ=7.6f, ParkingAisle=11.0f;
    internal static readonly Vector3 GatePivot=Point(GateX,GateZ+2.55f,.88f);
    internal static readonly Vector3 RoadRight=new Vector3(1,0,-CampusTraffic.Slope).normalized;
    internal static readonly Vector3 StreetMouth=CampusTraffic.Road(DriveZ,4.75f,.108f);
    internal static readonly Vector3 RampEnd=Point((StreetMouth+RoadRight*4.7f).x,(StreetMouth+RoadRight*4.7f).z,WalkY);

    internal static readonly Vector3 ModelOffset=new(0,0,ModelNorth);
    internal static Vector3 Point(float x,float z,float y=WalkY)=>new(x,y,z);

    // The entrance in the photo mesh is measured along the east half of the folded facade.
    static readonly Vector3 FacadeOrigin=Point(-.65f*ModelScale,2.65f*ModelScale+ModelNorth,0);
    static readonly Vector3 FacadeRight=new Vector3(11.95f,0,-.8f).normalized;
    static readonly Vector3 FacadeOut=Vector3.Cross(Vector3.up,FacadeRight);
    internal static Vector3 Entry(float offset,float depth,float height)
        =>FacadeOrigin+FacadeRight*(ModelScale*new Vector2(11.95f,.8f).magnitude*.535f+offset)+FacadeOut*depth+Vector3.up*height;

    internal static readonly Vector3 EntryFoot=Entry(0,5.55f,WalkY);
    internal static readonly Vector3 EntryDoor=Entry(0,3.105f,.59f);
    internal static readonly Vector3[] EntrySteps={
        Entry(0,5.22f,.148f),Entry(0,4.84f,.295f),Entry(0,4.48f,.443f),Entry(0,4.1f,.59f),EntryDoor
    };
    // The lower drive follows the bank. The diagonal leads into the parking loop.
    internal static readonly Vector3[] WaterfrontDrive=Curve(RampEnd,Point(GateX-1,GateZ-.15f),
        Point(GateX+2,GateZ+.50f),Point(-28,-4.95f),Point(-16,-3.50f),Point(-7,-3.75f),
        Point(8,-3.59f),Point(21,-2.62f),Point(29,-1.94f),Point(40,-.20f),Point(49,1.30f));
    internal static readonly Vector3 DriveFork=Point(-28,-4.95f);
    internal static readonly Vector3[] ParkingEntry=Curve(DriveFork,Point(-24,-.26f),Point(-22,3.8f),
        Point(-16,7.1f),Point(-11,9.5f),Point(-8.3f,ParkingAisle),Point(-3,ParkingAisle));
    internal static readonly Vector3[] ForecourtDrive=Curve(Point(-11,9.5f),Point(-5,ParkingAisle),
        Point(9,ParkingAisle),Point(17,9.4f),Point(23,5.5f),Point(29,-1.94f));
    internal static readonly Vector3[] OuterDrive=Curve(Point(-22,3.8f),Point(-25,7.2f),Point(-31,11.5f),
        Point(-35,20),Point(-35.5f,33),Point(-33.8f,50),Point(-31,64),Point(-30,71),
        Point(-22,75),Point(19,75),Point(29,71),Point(31,63),Point(33,50),Point(34,37),
        Point(35,25),Point(33,13),Point(25.5f,3.3f));
    internal static readonly Vector3[][] Drives={WaterfrontDrive,ParkingEntry,ForecourtDrive,OuterDrive};
    // This side of each drive is continuous with the forest tracks and the forecourt.
    internal static readonly Vector3[][] Verges={
        Offset(WaterfrontDrive,3.65f),Offset(ParkingEntry,3.40f),
        Offset(ForecourtDrive,-3.40f),Offset(OuterDrive,-3.40f)
    };
    internal static readonly Vector3 Terrace=Point(-.72f,-3.70f);
    internal static readonly Vector3 ForecourtTurn=Point(17,9.40f);
    internal static readonly Vector3 EastJunction=Point(29,-1.94f);
    internal static readonly Vector3 OuterJunction=OuterDrive[^1];
    internal static readonly Vector3[] EntranceDrive=Curve(ForecourtTurn,Point(17.1f,13.2f),
        Entry(2.6f,7.7f,WalkY),Entry(.4f,6.3f,WalkY),EntryFoot);
    internal static readonly Vector3[] Approach=Follow(ParkingEntry,DriveFork,ForecourtDrive[0])
        .Concat(Follow(ForecourtDrive,ForecourtDrive[0],ForecourtTurn).Skip(1))
        .Concat(EntranceDrive.Skip(1)).ToArray();
    internal static readonly Vector3[] AdmissionWalk=Follow(WaterfrontDrive,RampEnd,Approach[0])
        .Concat(Approach.Skip(1)).Concat(EntrySteps).ToArray();

    internal static readonly Vector3[] WestWalk=Follow(ParkingEntry,DriveFork,OuterDrive[0]);
    internal static readonly Vector3[] CheckpointWalk={RampEnd,Point(-40.55f,-6.85f),Point(-39.5f,-5.7f)};
    internal static readonly Vector3[] CourtWalk=Curve(Point(35,25),Point(38,25),Point(40,25.3f));
    internal static readonly Vector3[] CircuitWalk=Curve(Point(33,50),Point(41,47.5f),Point(46.4f,45.8f),Point(49,45.4f));
    internal static readonly Vector3[] ParkWalk=Curve(Point(31,63),Point(33.1f,65.8f),Point(36.7f,68f),Point(37,68.2f));
    internal static readonly Vector3[][] AccessRoads={EntranceDrive,CourtWalk,CircuitWalk,ParkWalk};
    internal const float AccessHalfWidth=1.27f;
    internal static Vector3[] Follow(Vector3[] road,Vector3 from,Vector3 to)
        =>new CampusFootpath(road).Between(from,to);

    internal static Vector3[] Curve(params Vector3[] points)
    {
        if(points.Length<3)return points;
        var path=new List<Vector3>{points[0]};
        for(int i=1;i<points.Length-1;i++){
            Vector3 center=points[i];
            float trim=Mathf.Min(3.1f,Mathf.Min(Vector3.Distance(center,points[i-1]),Vector3.Distance(center,points[i+1]))*.38f);
            Vector3 a=Vector3.MoveTowards(center,points[i-1],trim),b=Vector3.MoveTowards(center,points[i+1],trim);
            for(int step=0;step<=8;step++){
                float t=step/8f;
                path.Add(Vector3.Lerp(Vector3.Lerp(a,center,t),Vector3.Lerp(center,b,t),t));
            }
        }
        path.Add(points[^1]);return path.ToArray();
    }

    static Vector3[] Offset(Vector3[] road,float side)
    {
        var path=new Vector3[road.Length];
        for(int i=0;i<road.Length;i++){
            var travel=road[Mathf.Min(road.Length-1,i+1)]-road[Mathf.Max(0,i-1)];
            path[i]=road[i]+Vector3.Cross(Vector3.up,travel).normalized*side;
        }
        return path;
    }

    internal static float Project(Vector3 point,Vector3 start,Vector3 end,out Vector3 closest)
    {
        var span=end-start;span.y=0;
        var from=point-start;from.y=0;
        float t=Mathf.Clamp01(Vector3.Dot(from,span)/Mathf.Max(.0001f,span.sqrMagnitude));
        closest=Vector3.Lerp(start,end,t);
        return t;
    }

    internal static float GroundDistanceSquared(Vector3 a,Vector3 b)
    {
        Vector3 delta=a-b;return delta.x*delta.x+delta.z*delta.z;
    }

    static bool NearRoad(Vector3 point,Vector3[][] roads,float clearance)
    {
        float maximum=clearance*clearance;
        foreach(var drive in roads)
            for(int i=1;i<drive.Length;i++){
                Project(point,drive[i-1],drive[i],out var at);
                if(GroundDistanceSquared(point,at)<maximum)return true;
            }
        return false;
    }

    internal static bool NearRoad(Vector3 point,float clearance)=>NearRoad(point,Drives,clearance);

    internal static bool DryLand(Vector3 point,float margin)
        =>point.z>=-8.3f+.10f*point.x+margin && !CampusGroundPaths.NearWestPond(point,margin);

    internal static bool FurnitureClear(Vector3 point,Quaternion heading,float halfWidth,float halfDepth)
    {
        var right=heading*Vector3.right*halfWidth;
        var front=heading*Vector3.forward*halfDepth;
        return Available(point) && Available(point+right+front) && Available(point+right-front) &&
            Available(point-right+front) && Available(point-right-front);

        bool Available(Vector3 position)
        {
            Vector2 map=new(position.x,position.z);
            return DryLand(position,.45f) && !NearRoad(position,DriveHalfWidth+.33f) &&
                !NearRoad(position,AccessRoads,AccessHalfWidth+.27f) && !Parking.Contains(map) &&
                !ExtraParking.Contains(map);
        }
    }

    internal static float RampHeight(float distance)
        =>Mathf.SmoothStep(StreetMouth.y,LawnY+.006f,Mathf.Clamp01(distance/4.7f));

    internal static float DriveHeight(Vector3 position)
    {
        float distance=Vector3.Dot(position-StreetMouth,RoadRight);
        return RampHeight(distance)+.025f;
    }

    internal static float BayX(int bay)=>-7.75f+bay*3.1f;
    internal const int BayCount=6;
    internal static readonly Rect Parking=new(-10.05f,5.45f,19.65f,5.55f);
    internal static readonly Rect ExtraParking=new(-2.2f,12.30f,11.38f,5.1f);
    internal const int ExtraBayCount=3;
    internal const float ExtraParkingZ=15.0f;
    internal static float ExtraBayX(int bay)=>.37f+bay*3.1f;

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
        if(depth>5.28f)return WalkY;
        if(depth>4.91f)return .148f;
        if(depth>4.54f)return .295f;
        return depth>4.17f?.443f:.59f;
    }

    internal static bool KeepTree(float x,float z)
    {
        float road=CampusTraffic.Road(z,0).x;
        if(Mathf.Abs(x-road)<7.3f)return false;
        // Front wings and historic T footprint have different courtyard clearances.
        float fold=ModelNorth+2.65f*ModelScale+(x+.65f*ModelScale)*(x<-.65f*ModelScale?4.65f/11.85f:-.80f/11.95f);
        if(x>-30.9f && x<28f && z>fold-2.7f && z<fold+13.3f)return false;
        float localZ=z-(ModelNorth-14f);
        if(x>-11f && x<2.6f && localZ>28 && localZ<57 || x>-30 && x<23 && localZ>54 && localZ<67.5f)return false;
        var location=new Vector2(x,z);
        var extendedParking=Rect.MinMaxRect(Parking.xMin-1,Parking.yMin-1,Parking.xMax+1,Parking.yMax+1);
        var reservedParking=Rect.MinMaxRect(ExtraParking.xMin-.60f,ExtraParking.yMin-.70f,
            ExtraParking.xMax+.60f,ExtraParking.yMax+.60f);
        if(extendedParking.Contains(location) || reservedParking.Contains(location))return false;
        if(Mathf.Abs(x-EntryFoot.x)<4.4f && Mathf.Abs(z-EntryFoot.z)<2.1f)return false;
        if(x>GateX-4.3f && x<GateX+2.1f && z>GateZ-1.6f && z<GateZ+6.3f)return false;
        Vector3 position=Point(x,z);
        return !NearRoad(position,DriveHalfWidth+1.12f) && !NearRoad(position,AccessRoads,AccessHalfWidth+1.0f) &&
            !CampusGroundPaths.NearWestPond(position,.55f);
    }

    internal static IEnumerable<(float x,float z,float height,int kind,bool flip)> Woodland()
    {
        var random=new System.Random(1406);
        float Pick(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        var planted=new List<Vector2>();
        var belts=new[]{
            new Rect(-43,6,16,50),new Rect(-57,-4,9,71),
            new Rect(-43,1.3f,13,13),new Rect(-30,25,20,29),new Rect(-33,65,62,18),new Rect(25,1,22,19),new Rect(42,59,13,24)
        };
        // The small forecourt and shore copses leave the front door and both lots in view.
        (float x,float z,float h,int kind)[] copses={
            (-19.6f,12.2f,5.25f,1),(-16.5f,14.4f,4.35f,4),(-13.1f,15.8f,5.5f,2),(-10.3f,16.3f,4.2f,0),
            (-9.3f,3.8f,4.25f,3),(-4.15f,3.55f,3.75f,4),(.7f,3.35f,4.3f,1),(4.5f,3.6f,3.8f,3),
            (9.5f,3.15f,4.45f,2),(14.6f,1.35f,3.8f,4),(20.8f,16.2f,4.4f,0),
            (30.4f,20.1f,4.8f,2),(39.4f,32.8f,5.2f,0),(41.1f,36.4f,4.45f,1)
        };
        foreach(var tree in copses){
            if(!KeepTree(tree.x,tree.z))continue;
            planted.Add(new Vector2(tree.x,tree.z));
            yield return (tree.x,tree.z,tree.h,tree.kind,tree.kind%2==0);
        }
        foreach(var belt in belts)
            for(int i=0;i<Mathf.CeilToInt(belt.width*belt.height*(belt.xMin>20?.18f:.44f));i++){
                float x=Pick(belt.xMin,belt.xMax),z=Pick(belt.yMin,belt.yMax);
                var site=new Vector2(x,z);
                if(!KeepTree(x,z) || planted.Exists(other=>(site-other).sqrMagnitude<(belt.xMin>20?7.2f:4.65f)))continue;
                planted.Add(site);
                yield return (x,z,Pick(4.0f,9.1f),i%8==0?4:i%4,random.Next(2)==0);
                if(i%3==0)yield return (x+.8f,z+.75f,Pick(.75f,1.45f),8+i%3,false);
            }
    }

    internal static void Build(Transform parent,Shader shader)
    {
        CampusGroundPaths.BuildApron(parent,shader);
        var markings=new CampusPropMesh();
        PaintBays(markings,BayX(0),ParkingZ,BayCount,-1);
        markings.Box(-39.35f,LawnY-.024f,-4.82f,2.36f,.084f,2.56f,"858172");
        markings.Build(parent,"Разметка мест и велопарковка",new Material(shader),Vector3.zero);
    }

    internal static Transform BuildParkingExpansion(Transform parent,Material ink)
    {
        var markings=new CampusPropMesh();
        PaintBays(markings,ExtraBayX(0),ExtraParkingZ,ExtraBayCount,1);
        return markings.Build(parent,"Парковка у корпуса I",ink,Vector3.zero);
    }

    static void PaintBays(CampusPropMesh mesh,float first,float z,int count,int front)
    {
        const float y=LawnY+.011f;
        for(int i=0;i<=count;i++)mesh.Box(first+(i-.5f)*3.1f,y,z,.068f,.006f,4.12f,"C8BFA2");
        mesh.Box(first+(count-1)*1.55f,y,z+front*2.03f,3.1f*count,.006f,.065f,"C8BFA2");
        for(int i=0;i<count;i++)mesh.Box(first+3.1f*i,y+.017f,z+front*1.72f,1.15f,.034f,.17f,"929485");
    }

    internal static void BuildCheckpoint(Transform parent,Material ink)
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
        post.Box(0,2.44f,-.89f,1.50f,.20f,.052f,"3E5F5B");
        for(int i=0;i<5;i++)post.Box(-.43f+i*.205f,2.44f,-.92f,.104f,.048f,.012f,"EFDDAD");
        post.Build(parent,"Пост охраны у въезда",ink,Point(GateX+.68f,GateZ+3.86f,LawnY));

        var fittings=new CampusPropMesh();
        fittings.Box(GateX,.38f,GatePivot.z,.32f,1.02f,.36f,"C78E48");
        fittings.Box(GateX,.90f,GatePivot.z,.36f,.10f,.40f,"435652");
        fittings.Box(GateX,.32f,GateZ-2.51f,.20f,.92f,.21f,"C78E48");
        fittings.Box(GateX,.81f,GateZ-2.51f,.25f,.074f,.28f,"435652");
        fittings.Build(parent,"Стойки шлагбаума",ink,Vector3.zero);
    }
}
