using UnityEngine;
using System.Collections.Generic;

internal enum CampusRide { OnFoot, Bicycle, Scooter }

internal static class CampusTravelArt
{
    const int PixelsPerUnit=52;
    const int RiderWidth=72,RiderHeight=66,BicycleFrames=4,ScooterFrames=2;
    static readonly Texture2D[] RiderSheets=new Texture2D[2];
    static readonly Sprite[,,,] Riders=new Sprite[2,3,BicycleFrames,CampusSprites.LookCount];
    static readonly Vector3 ForecourtJoin=new(-.72f,.101f,-3.57f);
    internal static readonly Vector3 PromenadeJoin=new(-.72f,.101f,-5.30f);
    static readonly Vector3[] RackApproaches={
        ForecourtJoin,new(-3.80f,.101f,-3.53f),new(4.57f,.101f,-3.53f)
    };
    static readonly Vector3[] WalkIn={
        ForecourtJoin,new(-.72f,.106f,-.41f),new(-.72f,.24f,.24f),new(-.72f,.51f,1.93f)
    };
    static readonly Way[] Approaches=BuildApproaches();
    static readonly Way[] Dismount=BuildDismounts();

    internal static CampusRide RideFor(int look,int seed)
    {
        int route=(look+seed)%7;
        return route==0?CampusRide.Bicycle:route==1?CampusRide.Scooter:CampusRide.OnFoot;
    }

    internal static Sprite Rider(CampusRide mode,int poseRow,int frame,int look)
    {
        int kind=mode==CampusRide.Bicycle?0:1;
        int direction=poseRow==2?1:poseRow==1 || poseRow==3?2:0;
        int frames=kind==0?BicycleFrames:ScooterFrames;
        frame &= frames-1;
        var sprite=Riders[kind,direction,frame,look];
        if(sprite)return sprite;
        if(!RiderSheets[kind]){
            string asset=mode==CampusRide.Bicycle?"campus-rider-bicycle":"campus-rider-scooter";
            RiderSheets[kind]=Resources.Load<Texture2D>("CampusArt/"+asset);
        }
        var sheet=RiderSheets[kind];
        var rect=new Rect((direction*frames+frame)*RiderWidth,
            sheet.height-(look+1)*RiderHeight,RiderWidth,RiderHeight);
        sprite=Sprite.Create(sheet,rect,new Vector2(.5f,0),PixelsPerUnit,0,SpriteMeshType.FullRect);
        sprite.name=mode==CampusRide.Bicycle?"Велосипедист":"Самокатчик";
        return Riders[kind,direction,frame,look]=sprite;
    }

    sealed class Way
    {
        readonly Vector3[] points;
        readonly float[] distances;

        internal Way(Vector3[] points)
        {
            this.points=points;
            distances=new float[points.Length];
            for(int i=1;i<points.Length;i++)distances[i]=distances[i-1]+Vector3.Distance(points[i-1],points[i]);
        }

        internal Vector3 At(float progress,float lane)
        {
            float distance=Mathf.Clamp01(progress)*distances[^1];
            for(int i=1;i<points.Length;i++){
                if(distance>distances[i])continue;
                float t=Mathf.InverseLerp(distances[i-1],distances[i],distance);
                var location=Vector3.Lerp(points[i-1],points[i],t);
                if(Mathf.Approximately(lane,0))return location;
                var before=Normal(points[i]-points[i-1]);
                var after=i+1<points.Length?Normal(points[i+1]-points[i]):Vector3.zero;
                var ahead=i>1?Normal(points[i-1]-points[i-2]):before;
                return location+Vector3.Lerp((ahead+before)*.5f,(before+after)*.5f,t)*lane;
            }
            return points[^1];
        }

        static Vector3 Normal(Vector3 tangent)=>new Vector3(tangent.z,0,-tangent.x).normalized;
    }

    static Way[] BuildApproaches()
    {
        var ways=new Way[6];
        for(int side=0;side<2;side++){
            for(int mode=0;mode<RackApproaches.Length;mode++){
                var path=new List<Vector3>{
                    CampusTraffic.PathPoint(side==0?-96f:102f),
                    CampusTraffic.PathPoint(CampusTraffic.Crosswalk)
                };
                path.AddRange(CampusLakeside.WestGate);
                path.Add(ForecourtJoin);
                if(mode>0)path.Add(RackApproaches[mode]);
                ways[side*3+mode]=new Way(path.ToArray());
            }
        }
        return ways;
    }

    static Way[] BuildDismounts()
    {
        var ways=new Way[RackApproaches.Length];
        ways[0]=new Way(WalkIn);
        for(int mode=1;mode<ways.Length;mode++){
            var path=new Vector3[WalkIn.Length+1];
            path[0]=RackApproaches[mode];
            WalkIn.CopyTo(path,1);
            ways[mode]=new Way(path);
        }
        return ways;
    }

    internal static Vector3 CycleCommute(float progress,int line,CampusRide mode,int person,bool morning)
    {
        float lane=mode==CampusRide.OnFoot?CampusPathTraffic.WalkerLane(morning,person):
            (morning?1:-1)*CampusPathTraffic.RollingLane;
        return Approaches[(line<2?0:3)+(int)mode].At(progress,lane*Mathf.SmoothStep(0,1,(1-progress)*12));
    }

    internal static Vector3 WalkFromParking(float progress,CampusRide mode,int person,bool morning)
        =>Dismount[(int)mode].At(progress,CampusPathTraffic.WalkerLane(morning,person)*Mathf.Sin(progress*Mathf.PI));

    // The original bikes occupy this narrow grass verge in two baked materials.
    // Filter by all three coordinates and by the component's height and paint.
    internal static int[] RemoveBakedCycles(int texture,Vector3[] vertices,Color32[] colors,int[] indices)
    {
        if(texture!=-1 && texture!=7)return indices;
        bool IsOldRack(int vertex)
        {
            var p=vertices[vertex];
            var c=colors[vertex];
            float slot=Mathf.Round((p.x+4.70f)/.9f);
            if(slot<0 || slot>2 || Mathf.Abs(p.x-(-4.70f+slot*.9f))>.102f)return false;
            if(texture==-1)return p.y>=.033f && p.y<=.589f && p.z>=-4.76f && p.z<=-3.42f &&
                c.r==52 && c.g==76 && c.b==71;
            if(p.y>=.35f && p.y<=.49f && p.z>=-4.406f && p.z<=-3.753f)
                return c.r>=74 && c.r<=84 && c.g>=118 && c.g<=133;
            return p.y>=.584f && p.y<=.676f && p.z>=-4.222f && p.z<=-3.978f &&
                c.r>=80 && c.r<=90 && c.g>=70 && c.g<=79;
        }

        var result=new List<int>(indices.Length);
        for(int i=0;i<indices.Length;i+=3){
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(IsOldRack(a) && IsOldRack(b) && IsOldRack(c))continue;
            result.Add(a);result.Add(b);result.Add(c);
        }
        return result.Count==indices.Length?indices:result.ToArray();
    }

    internal static void BuildScooterStand(Transform parent)
        =>CampusCycleParking.Build(parent,Resources.Load<Shader>("Shaders/CampusSurface"));
}
