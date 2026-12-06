using System.Linq;
using UnityEngine;
using System.Collections.Generic;

internal enum CampusRide { OnFoot, Bicycle, Scooter }

internal static class CampusTravelArt
{
    const int PixelsPerUnit=52;
    const int RiderWidth=72,RiderHeight=66,BicycleFrames=4,ScooterFrames=2;
    const float BusBypass=CampusStreet.SidewalkOuter-.43f;
    static readonly Texture2D[] RiderSheets=new Texture2D[2];
    static readonly Sprite[,,,] Riders=new Sprite[2,3,BicycleFrames,CampusSprites.LookCount];
    static readonly Vector3 ForecourtJoin=CampusSite.AdmissionWalk[0];
    internal static readonly Vector3 PromenadeJoin=CampusLakeside.TerraceJoin;
    static readonly Vector3[] RackApproaches={
        ForecourtJoin,CampusSite.Point(-39.35f,-6.68f,CampusSite.WalkY),CampusSite.Point(-39.35f,-4.82f,CampusSite.WalkY)
    };

    static readonly CampusFootpath[] Approaches=BuildApproaches();
    static readonly CampusFootpath[] Dismount=BuildDismounts();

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

    static CampusFootpath[] BuildApproaches()
    {
        var ways=new CampusFootpath[6];
        for(int side=0;side<2;side++){
            var sidewalk=CampusTraffic.PathPoint(CampusSite.DriveZ+(side==0?-1.35f:1.35f));
            var ramp=CampusTraffic.PathPoint(CampusSite.DriveZ)+CampusSite.RoadRight*1.10f;
            ramp.y=CampusSite.DriveHeight(ramp);
            var street=new List<Vector3>{CampusTraffic.PathPoint(side==0?-96f:102f)};
            if(side==0){
                float stop=CampusTraffic.StopZ(0);
                street.Add(CampusTraffic.PathPoint(stop-8.6f));
                street.Add(CampusTraffic.Road(stop-5f,BusBypass,.18f));
                street.Add(CampusTraffic.Road(stop+5f,BusBypass,.18f));
                street.Add(CampusTraffic.PathPoint(stop+8.6f));
            }
            street.Add(sidewalk);street.Add(ramp);street.Add(ForecourtJoin);
            var approach=CampusSite.Curve(street.ToArray());
            for(int mode=0;mode<RackApproaches.Length;mode++){
                var path=new List<Vector3>(approach);
                if(mode!=0){
                    path.Add(CampusSite.CheckpointWalk[1]);
                    path.Add(RackApproaches[mode]);
                }
                ways[side*3+mode]=new CampusFootpath(path.ToArray());
            }
        }
        return ways;
    }

    static CampusFootpath[] BuildDismounts()
    {
        var ways=new CampusFootpath[RackApproaches.Length*2];
        for(int branch=0;branch<2;branch++){
            var admission=branch==0?CampusSite.AdmissionWalk.Take(CampusSite.AdmissionWalk.Length-CampusSite.EntrySteps.Length):
                CampusSite.Follow(CampusSite.WaterfrontDrive,ForecourtJoin,CampusSite.EastJunction)
                    .Concat(CampusSite.Follow(CampusSite.ForecourtDrive,CampusSite.EastJunction,CampusSite.ForecourtTurn).Skip(1))
                    .Concat(CampusSite.EntranceDrive.Skip(1));
            int start=branch*RackApproaches.Length;
            ways[start]=new CampusFootpath(admission.ToArray());
            for(int mode=1;mode<RackApproaches.Length;mode++)
                ways[start+mode]=new CampusFootpath(new[]{RackApproaches[mode],CampusSite.CheckpointWalk[1]}.Concat(admission).ToArray());
        }
        return ways;
    }

    static CampusFootpath CampusWalk(CampusRide mode,bool alongShore)=>Dismount[(alongShore?RackApproaches.Length:0)+(int)mode];
    internal static float ApproachMetres(int line,CampusRide mode)=>Approaches[(line<2?0:3)+(int)mode].Length;
    internal static float DismountMetres(CampusRide mode,bool alongShore)=>CampusWalk(mode,alongShore).Length;

    internal static Vector3 CycleCommute(float progress,int line,CampusRide mode,int person,bool morning)
    {
        var path=Approaches[(line<2?0:3)+(int)mode];
        float lane=mode==CampusRide.OnFoot?CampusPathTraffic.WalkerLane(morning,person):
            (morning?1:-1)*CampusPathTraffic.RollingLane;
        float metres=path.Length*progress;
        if(line<2){
            var eastStop=CampusTraffic.Road(CampusTraffic.StopZ(0),0);
            var axis=new Vector3(CampusTraffic.Slope,0,1).normalized;
            float fromStop=Mathf.Abs(Vector3.Dot(path.At(metres)-eastStop,axis));
            float spread=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.5f,8.1f,fromStop));
            lane=Mathf.Lerp(Mathf.Clamp(lane,-.19f,.19f),lane,spread);
        }
        return path.At(metres,lane*Mathf.Sin(progress*Mathf.PI));
    }

    internal static Vector3 WalkFromParking(float progress,CampusRide mode,int person,bool morning,bool alongShore)
    {
        var path=CampusWalk(mode,alongShore);
        return path.At(path.Length*progress,CampusPathTraffic.WalkerLane(morning,person)*Mathf.Sin(progress*Mathf.PI));
    }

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
