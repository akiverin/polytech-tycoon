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

    static readonly Vector3[] EastPark=Curve(EastGate[^1],P(17.85f,14.4f),P(17.91f,21.30f),P(18.86f,26.8f),
        P(20.20f,28.94f),P(23f,30.70f));
    static readonly Vector3[] Engineering=Curve(EastGate[^1],P(19.5f,11.87f),P(22.64f,12.42f),P(24.23f,13.43f));
    static readonly Vector3[] FishFork=Curve(P(20.6f,-3.59f),P(22.46f,-4.31f),P(23.04f,-5.55f));
    static readonly Vector3[] WestGarden=Curve(P(-13f,-4.70f),P(-13.65f,-1.65f),
        P(-13.4f,5.25f),P(-12.2f,11.1f),P(-12.6f,16.75f),P(-12.62f,22.54f),P(-10.7f,26.56f),P(-7.3f,28.8f),P(1.7f,29.21f));
    static readonly Vector3[] GardenBridge=Curve(P(-12.56f,9.47f),P(-9.8f,9.62f),P(-4.3f,9.72f),P(-.28f,9.63f),
        P(6.08f,8.94f),P(10.03f,8.58f),P(13.75f,9.25f));
    static readonly Vector3[] CourtLoop=Curve(NorthGate[^1],P(1.0f,24.6f),P(-5.38f,25.55f),P(-10.7f,26.56f));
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
        // Original paths were overlapping boxes. Their caps and sides share this height
        // interval; the stone shore, beach, and the circular park plaza stay in place.
        bool PathVertex(int i)=>Mathf.Abs(Mathf.Abs(vertices[i].y)-.0375f)<.001f;
        for(int i=0;i<triangles.Length;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if(PathVertex(a) && PathVertex(b) && PathVertex(c))continue;
            remaining.Add(a);remaining.Add(b);remaining.Add(c);
        }
        return remaining.ToArray();
    }

    internal static void Build(Transform parent,Shader shader)
    {
        var vertices=new List<Vector3>();
        var uvs=new List<Vector2>();
        var paint=new List<Color32>();
        var triangles=new List<int>();
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 hue){
            int first=vertices.Count;
            foreach(var point in new[]{a,b,c,d}){
                vertices.Add(point);uvs.Add(Flat(point)*.32f);paint.Add(hue);
            }
            triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
            triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
        }
        for(int route=0;route<GroundPaths.Length;route++){
            var path=GroundPaths[route];
            var left=new Vector3[path.Length];var right=new Vector3[path.Length];
            for(int i=0;i<path.Length;i++){
                Vector3 p=path[i];
                Vector3 direction=path[Mathf.Min(path.Length-1,i+1)]-path[Mathf.Max(0,i-1)];
                var normal=new Vector3(-direction.z,0,direction.x).normalized;
                float lift=route==1?0:route*.00075f;
                p.y+=lift;
                left[i]=p+normal*HalfWidth(route);right[i]=p-normal*HalfWidth(route);
            }
            var edge=new Color32(215,204,182,255);
            for(int i=1;i<path.Length;i++){
                var a=left[i-1];var b=left[i];var c=right[i];var d=right[i-1];
                Face(a,b,c,d,new Color32(255,255,255,255));
                const float skirt=.26f;
                Face(a,a-Vector3.up*skirt,b-Vector3.up*skirt,b,edge);
                Face(c,c-Vector3.up*skirt,d-Vector3.up*skirt,d,edge);
            }
        }
        var mesh=new Mesh{name="Плавные дорожки кампуса"};
        mesh.SetVertices(vertices);mesh.SetColors(paint);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0);
        mesh.UploadMeshData(true);
        var pavement=new GameObject(mesh.name){layer=8};
        pavement.transform.SetParent(parent,false);
        pavement.AddComponent<MeshFilter>().sharedMesh=mesh;
        var paving=new Material(shader){
            mainTexture=Resources.Load<Texture2D>("CampusModel/surface14")
        };
        paving.EnableKeyword("CAMPUS_PAVING");
        pavement.AddComponent<MeshRenderer>().sharedMaterial=paving;
        CampusPondScenery.Build(parent,shader);
    }
}
