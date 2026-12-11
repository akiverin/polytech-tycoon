using System.Collections.Generic;
using UnityEngine;

// The room routes and footprint guards use the same anchors as the generated furniture.
internal static class CampusInteriorNavigation
{
    internal const float BodyRadius=.12f, Ground=.17f;
    static AcademicState state;
    static FloorPlan lastPlan;
    internal static void Use(AcademicState game){state=game;lastPlan=null;}

    static FloorPlan PlanFor(CampusActor actor)
    {
        if(lastPlan!=null && lastPlan.building==actor.Building && lastPlan.level==actor.Floor)return lastPlan;
        foreach(var floor in CampusPlans.Load().floors)
            if(floor.building==actor.Building && floor.level==actor.Floor)return lastPlan=floor;
        return null;
    }

    internal static float ClassRowAisle(CampusRoom room,int seat)
    {
        float depth=CampusFloorMesh.ClassroomFurnitureDepth(room);
        return CampusFloorMesh.Seat(room,seat).z-.162f*depth-Mathf.Lerp(.13f,.15f,(depth-.70f)/.30f);
    }

    internal static Vector3 ClassroomDoor(CampusRoom room,float outside)
    {
        int side=CampusFloorMesh.DoorSide(room);
        return CampusFloorMesh.SideDoor(room)
            ? room.Local(side*(room.width*.5f+outside),Ground,ClassRowAisle(room,4))
            : room.Local(0,Ground,side*(room.depth*.5f+outside));
    }

    internal static List<Vector3> ApproachChair(CampusRoom room,int index)
    {
        var path=new List<Vector3>(12);
        var seat=CampusFloorMesh.Seat(room,index);
        if(!room.IsHall){
            float aisle=ClassRowAisle(room,index);
            path.Add(ClassroomDoor(room,-.19f));
            if(CampusFloorMesh.SideDoor(room))
                path.Add(room.Local(0,Ground,ClassRowAisle(room,4)));
            path.Add(room.Local(0,Ground,aisle));
            path.Add(room.Local(seat.x,Ground,aisle));
        }else{
            int column=index%4;
            int side=column<2?-1:1;
            bool outer=column==0 || column==3;
            float outerSeat=Mathf.Abs(CampusFloorMesh.HallSeat(room,0).x);
            float aisle=outer?side*Mathf.Min(room.width*.5f-.38f,outerSeat+.65f):0;
            float seatEdge=outer?side:-side;
            var rotation=Quaternion.Euler(0,CampusFloorMesh.HallSeatYaw(room,seat),0);
            Vector3 stand=seat+rotation*new Vector3(seatEdge*.38f,0,-.037f);
            float threshold=-room.depth*.5f+.155f;
            path.Add(room.Local(0,Ground,threshold));
            if(outer)path.Add(room.Local(aisle,Ground,threshold));
            AddHallSteps(path,room,aisle,index/4);
            path.Add(room.Local(aisle,Ground+seat.y,stand.z));
            path.Add(room.Local(stand.x,Ground+seat.y,stand.z));
        }
        path.Add(room.Local(seat.x,Ground+seat.y,seat.z));
        return path;
    }

    internal static void AddHallSteps(List<Vector3> path,CampusRoom room,float aisle,int lastRow)
    {
        float spacing=CampusFloorMesh.HallRowSpacing(room);
        float first=-room.depth*.5f+CampusFloorMesh.HallRowStart+CampusFloorMesh.HallArc(room,aisle)-spacing*.5f;
        for(int row=0;row<=lastRow;row++){
            float edge=first+spacing*row;
            float before=row==0?0:CampusFloorMesh.HallRowRise(row-1);
            path.Add(room.Local(aisle,Ground+before,edge-.025f));
            path.Add(room.Local(aisle,Ground+CampusFloorMesh.HallRowRise(row),edge+.025f));
        }
    }

    internal static int OccupiedChair(CampusRoom room,Vector3 position,int seats)
    {
        for(int i=0;i<seats;i++){
            Vector3 local=CampusFloorMesh.Seat(room,i);
            if((room.Local(local.x,Ground+local.y,local.z)-position).sqrMagnitude<.045f)return i;
        }
        return -1;
    }

    internal static bool ClearMovement(CampusActor actor,Vector3 from,Vector3 to)
    {
        if(actor.Building<=0 || actor.Floor<=0 || state==null)return true;
        var plan=PlanFor(actor);
        if(plan==null)return true;
        bool onFloor=false;
        foreach(var slab in plan.slabs){
            var local=Quaternion.Inverse(slab.Rotation)*(to-slab.Position);
            if(Mathf.Abs(local.x)<=slab.width*.5f && Mathf.Abs(local.z)<=slab.depth*.5f){onFloor=true;break;}
        }
        if(!onFloor)return false;
        foreach(var room in plan.rooms){
            var inverse=Quaternion.Inverse(room.Rotation);
            Vector3 a=inverse*(from-room.Position), b=inverse*(to-room.Position);
            if(!Crosses(a,b,0,0,room.width+.20f,room.depth+.20f,0))continue;
            if(ClipsWall(room,a,b))return false;
            var record=state.Get(room.Key);
            if(record==null)continue;
            if(room.kind=="class" && ClipsClassroom(room,record,a,b))return false;
            if(room.kind=="canteen" && ClipsCanteen(record,a,b))return false;
        }
        if(plan.building==1 && plan.level==1){
            if(Crosses(from,to,4.19f,-3.10f,1.14f,.38f) || Crosses(from,to,5.83f,-3.52f,.40f,.40f))return false;
            if(CrossesProp(from,to,5.37f,-1.55f,.863f,.733f,-153))return false;
        }
        return true;
    }

    static bool ClipsClassroom(CampusRoom room,RoomProgress record,Vector3 a,Vector3 b)
    {
        if(room.IsHall){
            for(int index=0;index<record.Seats;index++){
                var seat=CampusFloorMesh.HallSeat(room,index);
                float yaw=CampusFloorMesh.HallSeatYaw(room,seat);
                if(CrossesProp(a,b,seat.x,seat.z,.38f,.34f,yaw))return true;
                var desk=seat+Quaternion.Euler(0,yaw,0)*Vector3.forward*CampusFloorMesh.HallDeskOffset;
                if(CrossesProp(a,b,desk.x,desk.z,CampusFloorMesh.HallDeskWidth,CampusFloorMesh.HallDeskDepth,yaw))return true;
            }
            return room.hall=="conference"
                ? Crosses(a,b,0,room.depth*.5f-.30f,2.77f,.40f)
                : Crosses(a,b,-room.width*.32f,room.depth*.5f-.26f,.49f,.32f);
        }

        bool workshop=CampusStudios.For(room.Key)!=null;
        float depth=CampusFloorMesh.ClassroomFurnitureDepth(room);
        for(int index=0;index<record.Seats;index++){
            var seat=CampusFloorMesh.Seat(room,index);
            if(Crosses(a,b,seat.x,seat.z,.30f,.325f*depth))return true;
            if(index%2!=0)continue;
            var bench=CampusFloorMesh.StudentBench(room,index,workshop);
            if(Crosses(a,b,bench.center.x,bench.center.y,bench.width,bench.height))return true;
        }
        // Tall tools and extra tables live away from the floor's center and side-door aisle.
        float back=room.depth*.5f;
        if(room.depth>=2.45f && Crosses(a,b,room.width*.5f-.47f,back-.32f,.78f,.59f))return true;
        float upgradeSide=CampusFloorMesh.SideDoor(room) && CampusFloorMesh.DoorSide(room)>0?-1:1;
        if(room.depth>=2.45f && record.equipment>=2 && !workshop && room.width>3.7f &&
            Crosses(a,b,upgradeSide*(room.width*.5f-.365f),back-1.10f,.55f,.40f))
            return true;
        return record.interior>=1 && Crosses(a,b,-room.width*.5f+.19f,back-.20f,.30f,.30f);
    }

    static bool ClipsCanteen(RoomProgress record,Vector3 a,Vector3 b)
    {
        // Imported counter is rotated 90 degrees, and scaled to this walkable footprint.
        if(Crosses(a,b,-1.49f,-1.64f,.625f,2.75f) || Crosses(a,b,CampusFloorMesh.TrayReturnX,.73f,.47f,.37f))return true;
        for(int side=-1;side<=1;side+=2)
            if(Crosses(a,b,side*1.98f,2.38f,.28f,2.47f))return true;
        for(int index=0;index<record.DiningSeats;index++){
            var chair=CampusFloorMesh.LunchSeat(index);
            if(Crosses(a,b,chair.x,chair.y,.30f,.325f))return true;
            if(index%2!=0)continue;
            var table=CampusFloorMesh.DiningTable(index);
            if(Crosses(a,b,table.center.x,table.center.y,table.width,table.height))return true;
        }
        return record.service>1 && Crosses(a,b,-1.73f,-3.29f,.59f,.43f);
    }

    static bool ClipsWall(CampusRoom room,Vector3 a,Vector3 b)
    {
        if(room.bend!=0 || room.kind=="lobby" || room.VerticalAccess)return false;
        float x=room.width*.5f,z=room.depth*.5f,side=CampusFloorMesh.DoorSide(room);
        bool lateral=CampusFloorMesh.SideDoor(room);
        float pass=(room.IsHall?1.39f:.91f)*.5f-BodyRadius;
        return Wall(a.x,b.x,a.z,b.z,x,z,lateral && side>0,pass) ||
            Wall(a.x,b.x,a.z,b.z,-x,z,lateral && side<0,pass) ||
            Wall(a.z,b.z,a.x,b.x,z,x,!lateral && side>0,pass) ||
            Wall(a.z,b.z,a.x,b.x,-z,x,!lateral && side<0,pass);
    }

    static bool Wall(float start,float end,float along0,float along1,float edge,float span,bool door,float gap)
    {
        if((start<edge)==(end<edge) || Mathf.Abs(end-start)<.00001f)return false;
        float along=Mathf.Abs(Mathf.Lerp(along0,along1,(edge-start)/(end-start)));
        return along<=span && (!door || along>gap);
    }

    static bool CrossesProp(Vector3 a,Vector3 b,float cx,float cz,float width,float depth,float yaw)
    {
        var rotation=Quaternion.Euler(0,-yaw,0);
        var center=new Vector3(cx,0,cz);
        return Crosses(rotation*(a-center),rotation*(b-center),0,0,width,depth);
    }

    static bool Crosses(Vector3 a,Vector3 b,float cx,float cz,float width,float depth,float clearance=BodyRadius)
    {
        float halfX=width*.5f+clearance,halfZ=depth*.5f+clearance;
        float start=0,end=1;
        return ClipAxis(a.x,b.x,cx-halfX,cx+halfX,ref start,ref end) &&
            ClipAxis(a.z,b.z,cz-halfZ,cz+halfZ,ref start,ref end);
    }

    static bool ClipAxis(float a,float b,float min,float max,ref float start,ref float end)
    {
        float delta=b-a;
        if(Mathf.Abs(delta)<.00001f)return a>=min && a<=max;
        float enter=(min-a)/delta,leave=(max-a)/delta;
        start=Mathf.Max(start,Mathf.Min(enter,leave));
        end=Mathf.Min(end,Mathf.Max(enter,leave));
        return start<=end;
    }
}
