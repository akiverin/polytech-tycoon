using System.Collections.Generic;
using UnityEngine;

// The promenade samples drive the paths, wheeled traffic and the gaps in the fence.
internal static class CampusLakeside
{
    internal const float SurfaceY=CampusSite.WalkY;
    internal static readonly Vector3 TerraceJoin=CampusSite.Terrace;
    static Vector3 P(float x,float z)=>new(x,SurfaceY,z);

    static readonly Vector3[] ShoreWest=CampusSite.Follow(CampusSite.WaterfrontDrive,CampusSite.RampEnd,TerraceJoin);
    static readonly Vector3[] ShoreEast=CampusSite.Follow(CampusSite.WaterfrontDrive,TerraceJoin,CampusSite.WaterfrontDrive[^1]);
    internal static readonly Vector3[] Shore=Join(ShoreWest,ShoreEast);
    static Vector3 ApronPoint(float z,float lane)
    {
        Vector3 position=CampusTraffic.Road(z,lane);
        position.y=CampusSite.DriveHeight(position);
        return position;
    }

    static readonly Vector3[] CrosswalkBranch=Curve(CampusTraffic.PathPoint(CampusTraffic.Crosswalk),
        CampusTraffic.Road(CampusSite.DriveZ-CampusSite.DriveMouth-.35f,5.85f,CampusStreet.SidewalkY+.016f),
        ApronPoint(CampusSite.DriveZ-CampusSite.DriveMouth+.87f,6.15f),
        ApronPoint(CampusSite.DriveZ-1.6f,7.7f),ShoreWest[0]);
    internal static readonly Vector3[] WestGate=Join(CrosswalkBranch,ShoreWest);

    internal static readonly Vector3[] SouthGate=Curve(TerraceJoin,P(-.72f,-6.04f),P(-.72f,-7.26f));
    static readonly Vector3[] NearBank=Curve(SouthGate[^1],P(2.07f,-7.33f),P(5.75f,-7.01f));
    static readonly Vector3[] DockWalk=Curve(CampusSite.CheckpointWalk);
    static readonly Vector3[] FishFork=Curve(P(21,-2.62f),P(22.46f,-4.31f),P(23.04f,-5.55f));

    const float ParkRadiusX=4.17f, ParkRadiusZ=3.87f, ParkMouthZ=-4.8f;
    static readonly Vector3[] EastPark=AlongEastDrive(CampusSite.ParkWalk[0],CampusSite.ParkWalk);
    static readonly Vector3[] Engineering=AlongEastDrive(CampusSite.CircuitWalk[0],CampusSite.CircuitWalk);
    static readonly Vector3[] Court=AlongEastDrive(CampusSite.CourtWalk[0],CampusSite.CourtWalk);

    // Each waterfront outing starts where its route actually leaves the promenade.
    internal static readonly Vector3[] ToPark=EastPark, ToCourt=Court, ToCircuit=Engineering, ToFishing=FishFork;
    internal static readonly Vector3[] ToMarina=Join(SouthGate,NearBank);

    internal static Vector3[] FromUniversity(CampusVenue venue)
    {
        if(venue==CampusVenue.Marina || venue==CampusVenue.Fishing)
            return FromUniversityToBank(venue==CampusVenue.Marina?ToMarina:FishFork);
        var branch=venue==CampusVenue.Court?CampusSite.CourtWalk:venue==CampusVenue.Circuit?CampusSite.CircuitWalk:CampusSite.ParkWalk;
        return Join(FromDoorToForecourt(),CampusSite.Follow(CampusSite.ForecourtDrive,CampusSite.ForecourtTurn,CampusSite.OuterJunction),
            CampusSite.Follow(CampusSite.OuterDrive,CampusSite.OuterJunction,branch[0]),branch);
    }

    static Vector3[] FromDoorToForecourt()=>Reverse(Join(CampusSite.EntranceDrive,CampusSite.EntrySteps));
    static Vector3[] FromUniversityToBank(Vector3[] destination)
        =>Join(FromDoorToForecourt(),CampusSite.Follow(CampusSite.ForecourtDrive,CampusSite.ForecourtTurn,CampusSite.EastJunction),
            CampusSite.Follow(CampusSite.WaterfrontDrive,CampusSite.EastJunction,destination[0]),destination);

    // Keep resting faculty landward of both the walking lanes and the traffic refuge.
    static Vector3[][] facultyBays;
    internal static Vector3[][] FacultyBays=>facultyBays??=BuildFacultyBays();
    static Vector3[][] BuildFacultyBays()
    {
        var road=CampusOutdoorRoutes.Shore;
        var bays=new List<Vector3[]>();
        for(float x=4;x<34;x+=1.3f){
            float at=road.Nearest(P(x,-3));
            var turnout=road.At(at);
            var rest=road.At(at,-4.55f);
            if(!CampusSite.FurnitureClear(rest,Quaternion.identity,.42f,.42f) ||
               !CampusBenches.IsPlantClear(rest,.53f) || !CampusBenches.IsPlantClear(road.At(at,-3.1f),.48f))continue;
            if(bays.Count>0 && CampusSite.GroundDistanceSquared(rest,bays[^1][1])<3.8f*3.8f)continue;
            bays.Add(new[]{turnout,rest});
        }
        return bays.ToArray();
    }

    internal static Vector3[] FacultyWalkToBank(int slot,bool returning)
    {
        var route=FromUniversityToBank(FacultyBays[slot]);
        var path=new CampusFootpath(route);
        float lane=CampusPathTraffic.WalkerLane(!returning,slot);
        var result=(Vector3[])route.Clone();
        var foot=path.Nearest(CampusSite.EntryFoot);
        var junction=path.Nearest(CampusSite.ForecourtTurn);
        float metres=0;
        for(int i=0;i<route.Length-1;i++){
            if(i>0)metres+=Vector3.Distance(route[i-1],route[i]);
            // Carry the stair lane around the bend until both directions reach the wider forecourt.
            float atFoot=Mathf.SmoothStep(0,1,Mathf.InverseLerp(foot,foot+1.6f,metres));
            float onRoad=Mathf.SmoothStep(0,1,Mathf.InverseLerp(junction,junction+3.1f,metres));
            float forecourtLane=returning?CampusEntranceFlow.Lane:-CampusEntranceFlow.Lane;
            var onPath=path.At(metres,Mathf.Lerp(forecourtLane,lane*path.LaneTaper(metres),onRoad));
            result[i]=Vector3.Lerp(CampusEntranceFlow.LanePoint(route[i],returning),onPath,atFoot);
        }
        return result;
    }

    internal static readonly Vector3[] CampusStroll=Join(
        CampusSite.Follow(CampusSite.WaterfrontDrive,TerraceJoin,CampusSite.WestWalk[0]),
        CampusSite.WestWalk,CampusSite.OuterDrive,
        Reverse(CampusSite.Follow(CampusSite.ForecourtDrive,CampusSite.EastJunction,CampusSite.OuterJunction)),
        Reverse(Part(ShoreEast,CampusSite.EastJunction)));

    static readonly Vector3[][] WalkRoutes={Shore,CrosswalkBranch,CampusSite.Approach,SouthGate,NearBank,
        EastPark,Engineering,FishFork,CampusSite.WestWalk,DockWalk,Court};

    static Vector3[] AlongEastDrive(Vector3 branch,params Vector3[] destination)
        =>Join(CampusSite.Follow(CampusSite.ForecourtDrive,CampusSite.EastJunction,CampusSite.OuterJunction),
            CampusSite.Follow(CampusSite.OuterDrive,CampusSite.OuterJunction,branch),destination);

    static Vector3[] Curve(params Vector3[] points)=>CampusSite.Curve(points);

    static Vector3[] Part(Vector3[] source,Vector3 last)
    {
        int near=0;
        for(int i=1;i<source.Length;i++)
            if((source[i]-last).sqrMagnitude<(source[near]-last).sqrMagnitude)near=i;
        var path=new Vector3[near+2];
        System.Array.Copy(source,path,near+1);
        path[^1]=last;
        return path;
    }

    static Vector3[] Reverse(Vector3[] source)
    {
        var result=(Vector3[])source.Clone();
        System.Array.Reverse(result);
        return result;
    }

    static Vector3[] Join(params Vector3[][] paths)
    {
        var result=new List<Vector3>();
        foreach(var path in paths)
            foreach(var point in path)
                if(result.Count==0 || (point-result[^1]).sqrMagnitude>.000025f)result.Add(point);
        return result.ToArray();
    }

    static float HalfWidth(int route)=>route<2?1.1f:.81f;
    static Vector2 Flat(Vector3 p)=>new(p.x,p.z);
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;

    internal static List<Vector2> Openings(Vector3 start,Vector3 end)
    {
        Vector2 a=Flat(start),fence=Flat(end)-a;
        float length=fence.magnitude;
        var gaps=new List<Vector2>();
        void Allow(Vector3[] path,float width)
        {
            for(int i=1;i<path.Length;i++){
                Vector2 c=Flat(path[i-1]),trail=Flat(path[i])-c;
                float cross=Cross(fence,trail);
                if(Mathf.Abs(cross)<.001f)continue;
                float along=Cross(c-a,trail)/cross;
                float across=Cross(c-a,fence)/cross;
                if(along<0 || along>1 || across<0 || across>=1)continue;
                float half=Mathf.Min(width+.95f,(width+.24f)*length*trail.magnitude/Mathf.Abs(cross));
                float center=along*length;
                gaps.Add(new Vector2(Mathf.Max(0,center-half),Mathf.Min(length,center+half)));
            }
        }
        for(int route=0;route<WalkRoutes.Length;route++)Allow(WalkRoutes[route],HalfWidth(route));
        foreach(var drive in CampusSite.Drives)Allow(drive,CampusSite.DriveHalfWidth);
        foreach(var link in CampusSite.AccessRoads)Allow(link,CampusSite.AccessHalfWidth);
        foreach(var verge in CampusSite.Verges)Allow(verge,.82f);
        gaps.Sort((left,right)=>left.x.CompareTo(right.x));
        for(int i=1;i<gaps.Count;){
            if(gaps[i].x>gaps[i-1].y+.38f){i++;continue;}
            gaps[i-1]=new(gaps[i-1].x,Mathf.Max(gaps[i-1].y,gaps[i].y));
            gaps.RemoveAt(i);
        }
        return gaps;
    }

    internal static bool IsVegetationClear(Vector3 point,float margin)
    {
        // Leave the cycle lanes and the Yacht Club terrace clear of trunks and shrubs.
        if(point.x>4.5f && point.x<9.0f && point.z< -5.7f && point.z> -9.0f)return false;
        // Keep the new mouths clear even where they flare beyond the ordinary path width.
        float roadside=point.x-CampusStreet.SidewalkEdgeX(point.z);
        if(roadside> -2.35f-margin && roadside<margin)return false;
        if(CampusGroundPaths.NearWestPond(point,margin))return false;
        var park=point-CampusProjects.Park;
        // Leave the shrub crowns clear of the outside curve as well as their stems.
        float ellipseX=park.x/(ParkRadiusX+margin+.35f),ellipseZ=park.z/(ParkRadiusZ+margin+.35f);
        if(ellipseX*ellipseX+ellipseZ*ellipseZ<=1)return false;
        if(Mathf.Abs(park.x)<2.16f+margin && park.z<0 && park.z>ParkMouthZ-margin)return false;
        Vector2 at=Flat(point);
        for(int route=0;route<WalkRoutes.Length;route++){
            var path=WalkRoutes[route];
            float span=HalfWidth(route)+margin;
            for(int i=1;i<path.Length;i++){
                var a=Flat(path[i-1]);var b=Flat(path[i]);
                if(at.x<Mathf.Min(a.x,b.x)-span || at.x>Mathf.Max(a.x,b.x)+span ||
                    at.y<Mathf.Min(a.y,b.y)-span || at.y>Mathf.Max(a.y,b.y)+span)continue;
                var travel=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(at-a,travel)/Mathf.Max(.0001f,travel.sqrMagnitude));
                if((at-(a+travel*t)).sqrMagnitude<span*span)return false;
            }
        }
        return true;
    }

    internal static int[] RemoveBakedPaths(int texture,Vector3[] vertices,int[] triangles)
    {
        if(texture!=14)return triangles;
        var remaining=new List<int>(triangles.Length);
        // Retire the exported paths, the park ring and only the west end of the bank paving.
        bool PathVertex(int i)=>Mathf.Abs(Mathf.Abs(vertices[i].y)-.0375f)<.001f;
        for(int i=0;i<triangles.Length;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if(PathVertex(a) && PathVertex(b) && PathVertex(c))continue;
            if(Mathf.Abs(vertices[a].y-.066f)<.0001f)continue;
            if(Mathf.Abs(vertices[a].y+.07f)<.0001f && Mathf.Max(vertices[a].x,Mathf.Max(vertices[b].x,vertices[c].x))<=BankSeamX)continue;
            remaining.Add(a);remaining.Add(b);remaining.Add(c);
        }
        return remaining.ToArray();
    }

    const float BankSeamX=-11f;
    internal static void Build(Transform parent,Shader shader)
    {
        CampusGroundPaths.BuildWestPond(parent);
        CampusPondScenery.Build(parent,shader);
    }
}
