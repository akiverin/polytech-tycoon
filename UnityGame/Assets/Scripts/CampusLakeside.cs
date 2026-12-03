using System.Collections.Generic;
using UnityEngine;

// The promenade samples drive the paths, wheeled traffic and the gaps in the fence.
internal static class CampusLakeside
{
    internal const float SurfaceY=.099f;
    const float Radius=1.28f;
    internal static readonly Vector3 TerraceJoin=new(-.72f,SurfaceY,-5.30f);
    static Vector3 P(float x,float z)=>new(x,SurfaceY,z);

    static readonly Vector3[] ShoreWest=Curve(P(-16.52f,-2.61f),P(-15.27f,-2.66f),P(-13f,-4.70f),
        P(-9f,-5.25f),P(-4f,-5.33f),TerraceJoin);
    static readonly Vector3[] ShoreEast=Curve(TerraceJoin,P(3.90f,-4.93f),P(8.30f,-4.43f),
        P(13f,-3.85f),P(19.65f,-3.66f),P(31.5f,-2.78f),P(41.8f,-1.7f),P(48.4f,-.89f));
    internal static readonly Vector3[] Shore=Join(ShoreWest,ShoreEast);

    static readonly Vector3[] CrosswalkBranch=Curve(new Vector3(-17.88f,.174f,-2.60f),ShoreWest[0]);
    internal static readonly Vector3[] WestGate=Join(CrosswalkBranch,ShoreWest);

    internal static readonly Vector3[] SouthGate=Curve(TerraceJoin,P(-.72f,-6.84f),P(-.72f,-7.26f));
    static readonly Vector3[] NearBank=Curve(SouthGate[^1],P(2.07f,-7.33f),P(5.75f,-7.01f));
    static readonly Vector3[] Entry=Curve(TerraceJoin,P(-.72f,-4.6f),P(-.72f,-3.62f));

    static readonly Vector3[] SharedEast=Curve(P(12.9f,-3.86f),P(13.68f,-2.55f),
        P(13.85f,1.52f),P(13.68f,6.65f),P(13.75f,9.25f),P(13.92f,11.86f));
    internal static readonly Vector3[] EastGate=Curve(SharedEast[^1],P(15.7f,11.86f),P(17.25f,11.86f));
    static readonly Vector3[] UpperEast=Curve(SharedEast[^1],P(13.82f,17.1f),P(13.62f,21.88f),P(12.30f,22.07f),P(6.1f,22.40f));
    internal static readonly Vector3[] NorthGate=Curve(UpperEast[^1],P(6.1f,23.5f),P(6.1f,24.40f));

    const float ParkHalfWidth=1.04f, ParkMouthZ=-4.8f;
    const float ParkRadiusX=4.17f, ParkRadiusZ=3.87f;
    static Vector3 ParkMouth=>P(CampusProjects.Park.x,CampusProjects.Park.z+ParkMouthZ);
    static readonly Vector3[] EastPark=Join(Curve(EastGate[^1],P(17.85f,14.4f),P(17.91f,21.30f)),
        Bezier(P(17.91f,21.30f),P(17.95f,25.4f),ParkMouth-Vector3.forward*3.1f,ParkMouth));
    static readonly Vector3[] Engineering=Curve(EastGate[^1],P(19.5f,11.87f),P(22.64f,12.42f),P(24.23f,13.43f));
    static readonly Vector3[] FishFork=Curve(P(20.6f,-3.59f),P(22.46f,-4.31f),P(23.04f,-5.55f));
    static readonly Vector3[] WestGarden=Curve(P(-13f,-4.70f),P(-13.65f,-1.65f),
        P(-13.4f,5.25f),P(-12.2f,11.1f),P(-13.08f,16.75f),P(-13.55f,20.80f));
    static readonly Vector3[] GardenBridge=Curve(P(-12.56f,9.47f),P(-9.8f,9.62f),P(-4.3f,9.72f),P(-.28f,9.63f),
        P(6.08f,8.94f),P(10.03f,8.58f),P(13.75f,9.25f));
    const float RearEntryZ=26.80f;
    static readonly Vector3[] CourtLoop=Bezier(P(CampusStreet.SidewalkEdgeX(RearEntryZ),RearEntryZ),
        P(-6.74f,26.02f),P(-.12f,24.4f),NorthGate[^1],denseStart:true);
    static readonly Vector3[] EastFromTerrace=Join(Part(ShoreEast,P(12.9f,-3.86f)),SharedEast);

    internal static readonly Vector3[] ToPark=Join(EastFromTerrace,EastGate,EastPark);
    internal static readonly Vector3[] ToCourt=Join(EastFromTerrace,UpperEast,NorthGate);
    internal static readonly Vector3[] ToCircuit=Join(EastFromTerrace,EastGate,Engineering);
    internal static readonly Vector3[] ToFishing=Join(Part(ShoreEast,FishFork[0]),FishFork);
    internal static readonly Vector3[] ToMarina=Join(SouthGate,NearBank);
    internal static readonly Vector3[] CampusStroll=Join(
        Part(Reverse(ShoreWest),WestGarden[0]),Part(WestGarden,GardenBridge[0]),GardenBridge,
        Reverse(Part(SharedEast,GardenBridge[^1])),Reverse(Part(ShoreEast,SharedEast[0])));

    static readonly Vector3[][] GroundPaths={Shore,CrosswalkBranch,Entry,SouthGate,NearBank,SharedEast,EastGate,
        UpperEast,NorthGate,EastPark,Engineering,FishFork,WestGarden,GardenBridge,CourtLoop};
    internal static readonly Vector3[] LampPositions={
        new(-18f,-.01f,-5.12f),new(-10f,-.01f,-3.72f),new(-3f,-.01f,-6.92f),new(6f,-.01f,-6.37f),new(14f,-.01f,-5.52f)
    };

    static Vector3 Cubic(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
    {
        float u=1-t;
        return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
    }

    static Vector3[] Bezier(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool denseStart=false)
    {
        var path=new Vector3[33];
        for(int i=0;i<path.Length;i++){
            float t=i/(float)(path.Length-1);
            path[i]=Cubic(a,b,c,d,denseStart?t*t:t);
        }
        return path;
    }

    static Vector3[] Curve(params Vector3[] points)
    {
        if(points.Length<3)return points;
        var path=new List<Vector3>{points[0]};
        for(int i=1;i<points.Length-1;i++){
            Vector3 from=points[i-1],center=points[i],to=points[i+1];
            float trim=Mathf.Min(.92f,Mathf.Min(Vector3.Distance(center,from),Vector3.Distance(center,to))*.32f);
            Vector3 a=Vector3.MoveTowards(center,from,trim),b=Vector3.MoveTowards(center,to,trim);
            for(int step=0;step<=5;step++){
                float t=step/5f;
                path.Add(Vector3.Lerp(Vector3.Lerp(a,center,t),Vector3.Lerp(center,b,t),t));
            }
        }
        path.Add(points[^1]);
        return path.ToArray();
    }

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

    static float HalfWidth(int route)=>route==0?Radius:route==1?1.17f:route==2?1.19f:route==4?.88f:1.04f;
    static Vector2 Flat(Vector3 p)=>new(p.x,p.z);
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;

    internal static List<Vector2> Openings(Vector3 start,Vector3 end)
    {
        Vector2 a=Flat(start),fence=Flat(end)-a;
        float length=fence.magnitude;
        var gaps=new List<Vector2>();
        for(int route=0;route<GroundPaths.Length;route++){
            var path=GroundPaths[route];
            for(int i=1;i<path.Length;i++){
                Vector2 c=Flat(path[i-1]),trail=Flat(path[i])-c;
                float cross=Cross(fence,trail);
                if(Mathf.Abs(cross)<.001f)continue;
                float along=Cross(c-a,trail)/cross;
                float across=Cross(c-a,fence)/cross;
                if(along<0 || along>1 || across<0 || across>=1)continue;
                float half=Mathf.Min(2.32f,(HalfWidth(route)+.22f)*length*trail.magnitude/Mathf.Abs(cross));
                float center=along*length;
                gaps.Add(new Vector2(Mathf.Max(0,center-half),Mathf.Min(length,center+half)));
            }
        }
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
        if(Mathf.Abs(point.z-RearEntryZ)<2.6f+margin && roadside>=0 && roadside<2f+margin)return false;
        if(point.x<BankSeamX && roadside>=0 && Mathf.Abs(point.z-BankWaterEdge(point.x)-.45f)<1f+margin)return false;
        var park=point-CampusProjects.Park;
        // Leave the shrub crowns clear of the outside curve as well as their stems.
        float ellipseX=park.x/(ParkRadiusX+margin+.35f),ellipseZ=park.z/(ParkRadiusZ+margin+.35f);
        if(ellipseX*ellipseX+ellipseZ*ellipseZ<=1)return false;
        if(Mathf.Abs(park.x)<2.16f+margin && park.z<0 && park.z>ParkMouthZ-margin)return false;
        Vector2 at=Flat(point);
        for(int route=0;route<GroundPaths.Length;route++){
            var path=GroundPaths[route];
            float span=HalfWidth(route)+margin;
            for(int i=1;i<path.Length;i++){
                var a=Flat(path[i-1]);var b=Flat(path[i]);
                if(at.x<Mathf.Min(a.x,b.x)-span || at.x>Mathf.Max(a.x,b.x)+span ||
                    at.y<Mathf.Min(a.y,b.y)-span || at.y>Mathf.Max(a.y,b.y)+span)continue;
                var travel=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(at-a,travel)/travel.sqrMagnitude);
                if((at-(a+travel*t)).sqrMagnitude<span*span)return false;
            }
        }
        return true;
    }

    internal static void ShiftPathPlanters(int texture,Vector3[] points)
    {
        if(texture!=7 && texture!=9)return;
        foreach(float x in new[]{-10.2f,-4.8f,7.0f,12.4f}){
            for(int i=0;i<points.Length;i++){
                var p=points[i];
                if(Mathf.Abs(p.x-x)<.89f && p.y>-.025f && p.y<.724f && Mathf.Abs(p.z+3.8f)<.406f)
                    points[i].z+=x>5?1.12f:.77f;
            }
        }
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
    static float BankWaterEdge(float x)=>-8.3f+.10f*x-.45f*Mathf.Sin(x*.13f)+.03f;

    static float Flare(float distance,float radius)
    {
        // The circular return meets the sidewalk tangentially and narrows into the trail.
        float t=Mathf.Clamp01(1-distance/radius);
        return radius*(1-Mathf.Sqrt(1-t*t));
    }

    sealed class Paving
    {
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uvs=new();
        readonly List<Color32> colors=new();
        readonly List<int> triangles=new();
        static readonly Color32 Stone=new(255,255,255,255),Edge=new(207,195,172,255);

        void Vertex(Vector3 p,Color32 color)
        {
            vertices.Add(p);uvs.Add(Flat(p)*.25f);colors.Add(color);
        }

        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool edge=false)
        {
            int first=vertices.Count;
            Color32 color=edge?Edge:Stone;
            Vertex(a,color);Vertex(b,color);Vertex(c,color);Vertex(d,color);
            triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
            triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
        }

        internal void Strip(Vector3 left,Vector3 right,Vector3 nextLeft,Vector3 nextRight)
        {
            Quad(left,nextLeft,nextRight,right);
            var down=Vector3.down*.26f;
            Quad(left,left+down,nextLeft+down,nextLeft,true);
            Quad(right,nextRight,nextRight+down,right+down,true);
        }

        internal void Install(Transform parent,string name,Material material)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0);
            mesh.UploadMeshData(true);
            var obj=new GameObject(name){layer=8};
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }

    static Material StoneMaterial(Shader shader)
    {
        var material=new Material(shader){mainTexture=Resources.Load<Texture2D>("CampusModel/surface14")};
        material.EnableKeyword("CAMPUS_PAVING");
        return material;
    }

    static Vector3 MeetSidewalk(Vector3 p)
    {
        float edge=CampusStreet.SidewalkEdgeX(p.z),distance=p.x-edge;
        // Collapse the concealed part of the strip exactly onto the landward edge.
        p.x=Mathf.Max(p.x,edge);
        p.y=Mathf.SmoothStep(CampusStreet.SidewalkY,p.y,Mathf.Clamp01(distance/1.35f));
        return p;
    }

    static void BankJunction(Paving paving)
    {
        Vector3 Point(float t,bool land){
            // Solve the intersection of each bank contour with the diagonal sidewalk.
            float start=-17f;
            float lip=land?.82f:0,rounding=land?1.42f:.38f;
            for(int i=0;i<4;i++)start=CampusStreet.SidewalkEdgeX(BankWaterEdge(start)+lip+(land?rounding:-rounding));
            float x=Mathf.Lerp(start,BankSeamX,t);
            float z=BankWaterEdge(x)+lip+(land?1:-1)*Flare(x-start,rounding);
            return new Vector3(x,Mathf.SmoothStep(CampusStreet.SidewalkY,-.07f,t),z);
        }
        Vector3 land=Point(0,true),water=Point(0,false);
        for(int i=1;i<=32;i++){
            // Denser samples at the fillet where its tangent is nearly vertical.
            float t=i/32f;t*=t;
            var a=Point(t,true);var b=Point(t,false);
            paving.Strip(land,water,a,b);land=a;water=b;
        }
    }

    internal static void Build(Transform parent,Shader shader)
    {
        var paving=new Paving();
        for(int route=0;route<GroundPaths.Length;route++){
            var path=GroundPaths[route];
            Vector3 left=default,right=default;
            for(int i=0;i<path.Length;i++){
                Vector3 p=path[i];
                Vector3 direction=path[Mathf.Min(path.Length-1,i+1)]-path[Mathf.Max(0,i-1)];
                var normal=new Vector3(-direction.z,0,direction.x).normalized;
                if(path==EastPark && i==path.Length-1)normal=Vector3.left;
                if(path==CourtLoop && i==0)normal=new Vector3(CampusTraffic.Slope,0,1).normalized;
                p.y+=route==1?0:route*.00075f;
                float width=HalfWidth(route);
                if(path==CourtLoop)width+=Flare(Vector2.Distance(Flat(p),Flat(path[0])),1.45f);
                var a=p+normal*width;var b=p-normal*width;
                if(path==CourtLoop || path==WestGarden || path==CrosswalkBranch || path==Shore){
                    a=MeetSidewalk(a);b=MeetSidewalk(b);
                }
                if(i>0)paving.Strip(left,right,a,b);
                left=a;right=b;
            }
        }
        BankJunction(paving);
        ParkJunction(paving);
        paving.Install(parent,"Плавные дорожки кампуса",StoneMaterial(shader));
        CampusPondScenery.Build(parent,shader);
    }

    static void ParkJunction(Paving loop)
    {
        Vector3 mouth=ParkMouth;
        mouth.y+=System.Array.IndexOf(GroundPaths,EastPark)*.00075f;
        Vector3 center=new(CampusProjects.Park.x,mouth.y,CampusProjects.Park.z);
        const int steps=96, throat=3, join=10;
        const float rx=ParkRadiusX,rz=ParkRadiusZ;
        Vector3 Outside(int i){
            float angle=i*2*Mathf.PI/steps;
            var oval=center+new Vector3(rx*Mathf.Sin(angle),0,-rz*Mathf.Cos(angle));
            int k=Mathf.Abs(i);
            if(k>=join)return oval;
            float side=Mathf.Sign(i);
            if(k<=throat)return mouth+Vector3.right*(i*ParkHalfWidth/throat);
            float a=join*2*Mathf.PI/steps;
            var target=center+new Vector3(side*rx*Mathf.Sin(a),0,-rz*Mathf.Cos(a));
            var tangent=new Vector3(side*rx*Mathf.Cos(a),0,rz*Mathf.Sin(a)).normalized;
            var start=mouth+Vector3.right*(side*ParkHalfWidth);
            return Cubic(start,start+Vector3.forward*.78f,target-tangent*.76f,target,(k-throat)/(float)(join-throat));
        }
        Vector3 Inner(int i){
            float a=i*2*Mathf.PI/steps;
            return center+new Vector3(2.93f*Mathf.Sin(a),0,-2.63f*Mathf.Cos(a));
        }
        for(int i=-steps/2;i<steps/2;i++){
            var a=Outside(i);var b=Outside(i+1);var c=Inner(i+1);var d=Inner(i);
            loop.Quad(a,b,c,d);
            if(i< -throat || i>=throat)loop.Quad(a,a+Vector3.down*.26f,b+Vector3.down*.26f,b,true);
            loop.Quad(c,c+Vector3.down*.26f,d+Vector3.down*.26f,d,true);
        }
    }
}
