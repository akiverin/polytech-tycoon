using System.Collections.Generic;
using UnityEngine;

public sealed partial class CampusFloors
{
    // Floor drawings share their coordinate origin. Keep the floor address on every waypoint.
    readonly struct StaffPoint
    {
        public readonly int building, floor;
        public readonly Vector3 feet;
        public StaffPoint(int b,int f,Vector3 position){building=b;floor=f;feet=position;}
        public bool SameFloor(StaffPoint other)=>building==other.building && floor==other.floor;
    }
    readonly struct StaffStop
    {
        public readonly float minute;
        public readonly StaffPoint point;
        public readonly string activity;
        public StaffStop(float at,StaffPoint p,string action){minute=at;point=p;activity=action;}
    }
    sealed class FacultyWalk
    {
        public CampusActor actor;
        public RoomProgress assignment;
        public CampusRoom classroom;
        public bool hasCanteen, initialized;
        public int waypoint=-1,breakRank,breakGroups;
        public int entranceEdge=-1,entranceDay;
        public float afterEntrance;
        public readonly List<StaffStop> stops=new();
        public string teaching, preparing;
        public void Stop(float minute,StaffPoint p,string activity)=>stops.Add(new StaffStop(minute,p,activity));
        public void Walk(float from,float until,List<StaffPoint> path,bool reverse,string activity)
        {
            float total=Length(path);
            float at=0;
            for(int i=0;i<path.Count;i++){
                int k=reverse?path.Count-1-i:i;
                if(i>0)at+=Distance(path[k],path[k+(reverse?1:-1)]);
                Stop(Mathf.Lerp(from,until,at/Mathf.Max(.001f,total)),path[k],activity);
            }
        }
        internal static float Length(List<StaffPoint> path)
        {
            float total=0;
            for(int i=1;i<path.Count;i++)total+=Distance(path[i-1],path[i]);
            return total;
        }
        // Walking to the lift and exiting it take place on different stages.
        static float Distance(StaffPoint a,StaffPoint b)
        {
            if(!a.SameFloor(b))return 1.6f;
            float metres=Vector3.Distance(a.feet,b.feet);
            if(a.building==0)return metres*2.8f/CampusCommute.EntranceSpeed((a.feet+b.feet)*.5f);
            return Mathf.Abs(a.feet.y-b.feet.y)>.07f?metres*2.5f:metres;
        }
    }

    readonly FacultyWalk[] facultyWalks=new FacultyWalk[AcademicState.Faculty.Length];
    readonly RoomProgress[] facultyRooms=new RoomProgress[AcademicState.Faculty.Length];
    readonly float[] staffWallHeights=new float[64];
    internal static int FacultyLook(int id)=>(6+id)%CampusSprites.LookCount;
    static Vector3 Feet(float x,float z)=>new Vector3(x,.17f,z);
    static StaffPoint Exterior(Vector3 position)=>new StaffPoint(0,0,position);
    static StaffPoint FloorPoint(FloorPlan floor,Vector3 p)=>new StaffPoint(floor.building,floor.level,p);
    static Vector3 TeachingPoint(CampusRoom room,float shift=0)
    {
        float back=room.depth*.5f;
        if(room.IsHall)return room.Local(-.30f+shift*.30f,.17f,back-.69f);
        if(room.depth<2.65f)return room.Local(Mathf.Clamp(shift*.08f,-.04f,.04f),.17f,back-.205f);
        return room.Local(-.47f+Mathf.Min(.60f,shift),.17f,back-.24f);
    }

    static StaffPoint Access(FloorPlan floor,int id){
        var stairs=CampusStairs.Room(floor);
        if(stairs!=null)return FloorPoint(floor,CampusStairs.Landing(stairs));
        var lifts=System.Array.FindAll(floor.rooms,r=>r.kind=="lift");
        return FloorPoint(floor,lifts[id%lifts.Length].Local(0,.17f,lifts[id%lifts.Length].depth*.32f));
    }

    // Follow the aisle past the front row, the room door, and the bend of the V-shaped hall.
    static List<StaffPoint> ClassroomToAccess(FloorPlan floor,CampusRoom room,int id)
    {
        var route=new List<StaffPoint>();
        var access=Access(floor,id);
        void Point(Vector3 p)=>route.Add(FloorPoint(floor,p));
        if(room!=null){
            var teacher=TeachingPoint(room);
            Point(teacher);
            if(room.IsHall){
                Point(room.Local(0,.17f,room.depth*.5f-.69f));
                var steps=new List<Vector3>(8);
                CampusInteriorNavigation.AddHallSteps(steps,room,0,3);
                for(int i=steps.Count-1;i>=0;i--)Point(steps[i]);
            }else{
                float teachingZ=(Quaternion.Inverse(room.Rotation)*(teacher-room.Position)).z;
                Point(room.Local(0,.17f,teachingZ));
                if(CampusFloorMesh.SideDoor(room))
                    Point(room.Local(0,.17f,CampusInteriorNavigation.ClassRowAisle(room,4)));
            }
            Vector3 door=CampusInteriorNavigation.ClassroomDoor(room,.28f);
            Point(door);
            Point(CampusFloorMesh.SideDoor(room)?Feet(0,door.z):CampusFloorMesh.CorridorAt(floor,door.x,-.09f));
        }else Point(Feet(4.3f+(id%8)*.66f,-.10f));
        Point(Feet(0,-.09f));Point(Feet(access.feet.x,-.09f));route.Add(access);
        return route;
    }

    void ToTeachingBuilding(List<StaffPoint> route,FloorPlan from,FloorPlan front,int id)
    {
        if(from==front)return;
        if(from.building==2){
            while(from.level!=3){
                bool up=from.level<3;
                var leaving=CampusStairs.Room(from);
                route.Add(FloorPoint(from,CampusStairs.Near(leaving,up)));
                for(int step=0;step<CampusStairs.Steps;step++)
                    route.Add(FloorPoint(from,CampusStairs.Step(leaving,up,step)));
                route.Add(FloorPoint(from,CampusStairs.Far(leaving,up)));
                int next=from.level+(up?1:-1);
                from=System.Array.Find(catalog.floors,p=>p.building==2 && p.level==next);
                var arriving=CampusStairs.Room(from);
                route.Add(FloorPoint(from,CampusStairs.Far(arriving,!up)));
                for(int step=CampusStairs.Steps-1;step>=0;step--)
                    route.Add(FloorPoint(from,CampusStairs.Step(arriving,!up,step)));
                route.Add(FloorPoint(from,CampusStairs.Near(arriving,!up)));
                route.Add(FloorPoint(from,CampusStairs.Landing(arriving)));
            }
            route.Add(FloorPoint(from,Feet(CampusStairs.Room(from).x,-.09f)));
            route.Add(FloorPoint(from,Feet(0,-.09f)));
            route.Add(FloorPoint(from,Feet(0,-16.8f)));
            route.Add(FloorPoint(front,Feet(0,-.09f)));
        }
        route.Add(Access(front,id));
    }

    void BuildFacultyDay(FacultyWalk walk,int id,RoomProgress assignment,bool canDine,int breakRank,int breakGroups)
    {
        walk.stops.Clear();walk.waypoint=-1;walk.entranceEdge=-1;walk.assignment=assignment;walk.hasCanteen=canDine;walk.initialized=true;
        FloorPlan floor=null;CampusRoom room=null;
        foreach(var f in catalog.floors){
            if(assignment==null)break;
            room=System.Array.Find(f.rooms,r=>r.id==assignment.id);
            if(room!=null){floor=f;break;}
        }
        var teachingFloor=System.Array.Find(catalog.floors,p=>p.building==1 && p.level==3);
        floor??=teachingFloor;
        walk.classroom=room;
        string code=room?.code;
        walk.teaching="Ведёт пару в "+code;
        walk.preparing=room!=null?"Готовит материалы в "+code:(id%3) switch {
            0=>"Готовит консультацию",1=>"Проверяет студенческие работы",_=>"Составляет план занятия"
        };
        var corridor=ClassroomToAccess(floor,room,id);
        var buildingExit=new List<StaffPoint>(corridor);
        ToTeachingBuilding(buildingExit,floor,teachingFloor,id);
        var desk=corridor[0];
        walk.breakRank=breakRank;walk.breakGroups=breakGroups;
        int bays=CampusLakeside.FacultyBays.Length;
        List<StaffPoint> outward=null,homeward=null;
        float breakTravel=0;
        if(breakRank>=0 && bays>0){
            int slot=breakRank%bays;
            outward=new List<StaffPoint>(buildingExit);
            homeward=new List<StaffPoint>(buildingExit);
            foreach(var p in CampusLakeside.FacultyWalkToBank(slot,false))outward.Add(Exterior(p));
            foreach(var p in CampusLakeside.FacultyWalkToBank(slot,true))homeward.Add(Exterior(p));
            breakTravel=Mathf.Max(FacultyWalk.Length(outward),FacultyWalk.Length(homeward))*CampusClock.MinutesPerSecond/2.7f;
        }
        walk.Walk(525,537,buildingExit,true,"Идёт к аудитории");

        int doorway=room==null?1:corridor.FindIndex(p=>!CampusFloorMesh.Contains(room,p.feet));
        var nearDoor=corridor.GetRange(0,Mathf.Clamp(doorway+1,1,corridor.Count));
        // A conversation takes place to the side of the door so the class can pass.
        if(room!=null && CampusFloorMesh.SideDoor(room)){
            var door=nearDoor[^1].feet;
            nearDoor.Add(FloorPoint(floor,Feet(door.x,door.z+(id%2==0?1:-1)*.86f)));
        }else{
            float along=room==null?desk.feet.x-1.6f:nearDoor[^1].feet.x+(id%2==0?.93f:-.93f);
            if(room==null)nearDoor.RemoveRange(1,nearDoor.Count-1);
            nearDoor.Add(FloorPoint(floor,CampusFloorMesh.CorridorAt(floor,along,room==null?.39f:-CampusFloorMesh.DoorSide(room)*.39f)));
        }
        var lunch=new List<StaffPoint>();
        if(canDine){
            var kitchen=System.Array.Find(teachingFloor.rooms,r=>r.kind=="canteen");
            if(floor==teachingFloor && room!=null && room.x<0){
                lunch.AddRange(corridor.GetRange(0,corridor.Count-3));
            }else{
                lunch.AddRange(corridor);
                ToTeachingBuilding(lunch,floor,teachingFloor,id);
                lunch.Add(FloorPoint(teachingFloor,Feet(0,-.13f)));
            }
            lunch.Add(FloorPoint(teachingFloor,kitchen.Local(kitchen.width*.5f+.15f,.17f,0)));
            lunch.Add(FloorPoint(teachingFloor,kitchen.Local(kitchen.width*.5f-.27f,.17f,0)));
            // Staff take a standing lunch by the windows; student tables stay available to the queue.
            float aisle=id<4?1.62f:-1.62f;
            lunch.Add(FloorPoint(teachingFloor,kitchen.Local(aisle,.17f,0)));
            lunch.Add(FloorPoint(teachingFloor,kitchen.Local(aisle,.17f,1.42f+(id%4)*.61f)));
        }else lunch=nearDoor;
        var starts=AcademicState.TimetableStarts;
        for(int i=0;i<starts.Length;i++){
            int start=starts[i],end=start+AcademicState.TimetableLessonMinutes;
            if(outward!=null && (i+breakRank/bays)%breakGroups==0 && end-start-2*breakTravel>5){
                float stagger=Mathf.Min((breakRank%bays)*1.3f,end-start-2*breakTravel-5);
                walk.Stop(start,desk,walk.preparing);
                walk.Walk(start+stagger,start+stagger+breakTravel,outward,false,"Идёт к пруду");
                walk.Stop(start+stagger+breakTravel,outward[^1],"Отдыхает на набережной");
                walk.Walk(end-breakTravel,end,homeward,true,"Возвращается в корпус");
            }else walk.Stop(start,desk,walk.preparing);
            if(i==starts.Length-1){
                walk.Walk(end,1182,buildingExit,false,"Идёт к выходу");
                break;
            }
            int next=starts[i+1];
            if(next-end>20){
                float shift=(id%2)*6;
                walk.Stop(end,desk,"Завершает работу");
                walk.Walk(end+shift,end+11+shift,lunch,false,canDine?"Идёт в столовую":"Выходит на перемену");
                walk.Stop(end+11+shift,lunch[lunch.Count-1],canDine?"Обедает в столовой":"Отдыхает после пары");
                walk.Walk(next-12+shift,next-1,lunch,true,"Возвращается к занятиям");
            }else{
                walk.Walk(end,end+3,nearDoor,false,"Выходит на перемену");
                walk.Stop(end+3,nearDoor[nearDoor.Count-1],"Обсуждает занятие с коллегами");
                walk.Walk(next-3,next,nearDoor,true,"Возвращается к занятиям");
            }
        }
    }

    void TickFaculty()
    {
        PrepareFloorResources();
        float minute=(float)(CampusClock.CampusMinutes%1440);
        bool hasKitchen=State.Get("1-3-service")!=null;
        System.Array.Clear(facultyRooms,0,facultyRooms.Length);
        foreach(var room in State.rooms)
            if(room.kind=="class" && room.instructor>=0 && room.instructor<facultyRooms.Length)facultyRooms[room.instructor]=room;
        int offDuty=0;
        foreach(var contract in State.staff)
            if((uint)contract.faculty<(uint)facultyRooms.Length && facultyRooms[contract.faculty]==null)offDuty++;
        int rank=0,groups=Mathf.Max(2,Mathf.CeilToInt((float)offDuty/Mathf.Max(1,CampusLakeside.FacultyBays.Length)));
        foreach(var contract in State.staff){
            int id=contract.faculty;
            if(id<0 || id>=facultyWalks.Length)continue;
            var walk=facultyWalks[id];
            if(walk==null){
                var actor=CampusSprites.Student(transform,FacultyLook(id),Vector3.zero,1.1f);
                actor.Job=CampusJob.Faculty;actor.IsStudent=false;actor.EmployeeId=id;actor.name=AcademicState.Faculty[id];
                walk=facultyWalks[id]=new FacultyWalk{actor=actor};
            }
            RoomProgress owner=facultyRooms[id];
            bool usesKitchen=hasKitchen && id<AcademicState.BaseFacultyCount;
            int breakRank=owner==null?rank++:-1;
            if(!walk.initialized || owner!=walk.assignment || usesKitchen!=walk.hasCanteen ||
                walk.breakRank!=breakRank || walk.breakGroups!=groups)
                BuildFacultyDay(walk,id,owner,usesKitchen,breakRank,groups);
            var prior=walk.actor.transform.position;
            bool strolling=walk.actor.gameObject.activeSelf && walk.actor.gameObject.layer==8;
            if(world.FacultyParking.SampleFaculty(walk.actor,world.Cam,out bool parkedWalker)){
                bool visible=parkedWalker && !IsInside;
                if(visible && !CampusEntranceFlow.Controls(walk.actor)){
                    var destination=walk.actor.transform.position;
                    if(strolling)walk.actor.transform.position=CampusPedestrians.Advance(walk.actor,prior,destination,
                        CampusCommute.EntranceSpeed(prior)*Mathf.Min(.12f,Time.deltaTime),CampusPedestrians.OutdoorGap,destination);
                    else visible=CampusPedestrians.Admit(walk.actor,destination,CampusPedestrians.OutdoorGap);
                }
                if(walk.actor.gameObject.activeSelf!=visible)walk.actor.gameObject.SetActive(visible);
            }else if(!FacultyParking.Drives(id) && CampusCommute.Staff(walk.actor,2+id%2,(id%8)/2,world.Cam,out bool aboard)){
                bool visible=!aboard && !IsInside && (id<AcademicState.BaseFacultyCount || CampusStudentCards.Observed==walk.actor);
                if(walk.actor.gameObject.activeSelf!=visible)walk.actor.gameObject.SetActive(visible);
            }else SampleFaculty(walk,minute);
        }
    }

    static bool IsEntranceEdge(StaffStop a,StaffStop b)
        =>(a.point.building==0)!=(b.point.building==0);

    bool CrossFacultyEntrance(FacultyWalk walk,ref float minute)
    {
        var stops=walk.stops;
        int day=CampusClock.DayIndex;
        if(walk.entranceEdge<0 || walk.entranceDay!=day){
            walk.entranceDay=day;
            walk.entranceEdge=0;
            walk.afterEntrance=0;
            // Do not replay a round trip that finished before this game was opened.
            while(walk.entranceEdge+1<stops.Count && stops[walk.entranceEdge+1].minute<minute-3)
                walk.entranceEdge++;
        }
        minute=Mathf.Max(walk.afterEntrance,minute);
        while(walk.entranceEdge+1<stops.Count && !IsEntranceEdge(stops[walk.entranceEdge],stops[walk.entranceEdge+1]))
            walk.entranceEdge++;
        if(walk.entranceEdge+1>=stops.Count)return false;
        int edge=walk.entranceEdge;
        bool inbound=stops[edge].point.building==0;
        int foot=inbound?edge:edge+1;
        int direction=inbound?-1:1;
        for(int next=foot+direction;next>=0 && next<stops.Count;next+=direction){
            if(stops[next].point.building!=0 || !CampusEntranceFlow.StairTarget(stops[next].point.feet))break;
            foot=next;
        }
        float scheduled=inbound?stops[foot].minute:stops[edge].minute;
        if(minute<scheduled)return false;

        var actor=walk.actor;
        if(inbound && !CampusEntranceFlow.Active(actor,true) && actor.Building==0 &&
            (actor.transform.position-CampusSite.EntryFoot).sqrMagnitude>5.2f*5.2f){
            // Catch up along the actual approach before changing floors.
            minute=scheduled;
            return false;
        }
        int formerBuilding=actor.Building,formerFloor=actor.Floor;
        actor.Building=actor.Floor=0;
        actor.gameObject.layer=8;
        actor.transform.localScale=Vector3.one*1.54f;
        bool outdoors=CampusEntranceFlow.Cross(actor,inbound,Time.deltaTime,world.Cam,out bool finished);
        if(!outdoors && !inbound && formerBuilding!=0){
            actor.Building=formerBuilding;
            actor.Floor=formerFloor;
            actor.gameObject.layer=0;
            actor.transform.localScale=Vector3.one*1.10f;
        }else{
            bool visible=outdoors && plan==null;
            if(actor.gameObject.activeSelf!=visible)actor.gameObject.SetActive(visible);
        }
        if(finished){
            walk.entranceEdge++;
            walk.waypoint=-1;
            walk.afterEntrance=inbound?stops[edge+1].minute:stops[foot].minute;
        }
        return true;
    }

    static bool ContinueBankLeg(StaffPoint from,StaffPoint corner,StaffPoint onward)
    {
        if(corner.building!=0 || !from.SameFloor(corner) || !corner.SameFloor(onward) ||
            corner.feet.z>CampusSite.EastJunction.z+CampusSite.DriveHalfWidth*2f)return false;
        var incoming=corner.feet-from.feet;
        var outgoing=onward.feet-corner.feet;
        if(Mathf.Abs(incoming.y)>.07f || Mathf.Abs(outgoing.y)>.07f || outgoing.sqrMagnitude<.0025f ||
            Vector3.Dot(incoming.normalized,outgoing.normalized)<.52f)return false;
        var shore=CampusOutdoorRoutes.Shore;
        return CampusSite.GroundDistanceSquared(corner.feet,shore.At(shore.Nearest(corner.feet)))<
            CampusSite.DriveHalfWidth*CampusSite.DriveHalfWidth;
    }

    static bool ReachedStaffWaypoint(Vector3 feet,StaffPoint from,StaffPoint corner,StaffPoint onward)
    {
        var offset=feet-corner.feet;
        if(offset.sqrMagnitude<.0064f)return true;
        if(Mathf.Abs(offset.y)>.08f || offset.sqrMagnitude>1.3f*1.3f || !ContinueBankLeg(from,corner,onward))return false;
        // Bypass a waypoint along the same lane when a pedestrian made room to one side of it.
        var along=(corner.feet-from.feet).normalized;
        float forward=Vector3.Dot(offset,along);
        return forward>=-.08f && (offset-along*forward).sqrMagnitude<.78f*.78f;
    }

    void SampleFaculty(FacultyWalk walk,float minute)
    {
        if(CrossFacultyEntrance(walk,ref minute))return;
        var stops=walk.stops;
        int left=0,right=stops.Count-1;
        while(left<right){
            int middle=(left+right+1)/2;
            if(stops[middle].minute<=minute)left=middle;else right=middle-1;
        }
        var a=stops[left];var b=stops[Mathf.Min(stops.Count-1,left+1)];
        float t=Mathf.InverseLerp(a.minute,b.minute,minute);
        bool crossing=!a.point.SameFloor(b.point);
        var current=crossing && t>.5f?b.point:a.point;
        var actor=walk.actor;
        bool walkingHere=actor.gameObject.activeSelf && actor.Building==current.building && actor.Floor==current.floor;
        var prior=actor.transform.position;
        actor.Building=current.building;actor.Floor=current.floor;
        actor.gameObject.layer=current.building==0?8:0;
        bool visible=current.building==0?plan==null:plan!=null && plan.building==current.building && plan.level==current.floor;
        var direction=crossing?Vector3.zero:b.point.feet-a.point.feet;
        var desired=crossing?current.feet:Vector3.Lerp(a.point.feet,b.point.feet,t);
        actor.transform.localScale=Vector3.one*(current.building==0?1.54f:1.10f);
        actor.Activity=crossing?(a.point.building==2 && b.point.building==2?"Идёт по лестнице":
            a.point.building*b.point.building==2?"Идёт по переходу":a.point.building!=b.point.building?"Проходит через вход":"Едет на лифте"):a.activity;
        if(!crossing && current.building==2 && Mathf.Abs(direction.y)>.07f)actor.Activity="Идёт по лестнице";
        if(walk.classroom!=null && a.activity==walk.preparing && State.IsRoomTeaching(walk.assignment.id)){
            actor.Activity=walk.teaching;
            // A short trip to the centre of the board and back during an otherwise stationary lecture.
            float phase=Mathf.Repeat(minute+walk.actor.EmployeeId*4.7f,AcademicState.TimetableLessonMinutes);
            float stride=Mathf.Min(walk.classroom.width*.27f,walk.classroom.IsHall?1.64f:.83f);
            float shift=phase<39?0:phase<46?stride*Mathf.InverseLerp(39,46,phase):
                phase<62?stride:stride*(1-Mathf.InverseLerp(62,69,phase));
            desired=TeachingPoint(walk.classroom,shift);
            if(phase is >=39 and <46 or >=62 and <69)
                direction=walk.classroom.Rotation*Vector3.right*(phase<46?1:-1);
        }
        float gap=current.building==0?CampusPedestrians.OutdoorGap:CampusPedestrians.IndoorGap;
        if(!visible || !walkingHere || walk.waypoint<0 || walk.waypoint>left || !stops[walk.waypoint].point.SameFloor(current))
            walk.waypoint=left;
        if(visible && walkingHere){
            // Finish traversing the scheduled corner even if someone held up this walk.
            while(walk.waypoint<left && ReachedStaffWaypoint(prior,stops[walk.waypoint].point,
                stops[walk.waypoint+1].point,stops[Mathf.Min(stops.Count-1,walk.waypoint+2)].point))
                walk.waypoint++;
            int segment=left;
            var segmentStart=a.point.feet;var segmentEnd=b.point.feet;
            if(walk.waypoint<left && stops[walk.waypoint+1].point.SameFloor(current)){
                segment=walk.waypoint;
                segmentStart=stops[segment].point.feet;
                segmentEnd=stops[segment+1].point.feet;
                desired=segmentEnd;direction=segmentEnd-segmentStart;
                if(current.building==0)actor.Activity=stops[walk.waypoint].activity;
            }
            float pace=current.building==0?CampusCommute.EntranceSpeed(prior):Mathf.Abs(direction.y)>.07f?1.12f:2.9f;
            float step=pace*Mathf.Min(.12f,Time.deltaTime);
            var lookAhead=segmentEnd;
            if(segment+2<stops.Count && ContinueBankLeg(stops[segment].point,stops[segment+1].point,stops[segment+2].point))
                lookAhead=Vector3.MoveTowards(segmentEnd,stops[segment+2].point.feet,.95f);
            bool throughAisle=current.building!=0 && direction.sqrMagnitude>.0001f &&
                (segment<left || CampusPedestrians.Admit(actor,segmentEnd,gap));
            Vector3 next=CampusPedestrians.Advance(actor,prior,desired,step,gap,lookAhead,transit:throughAisle);
            if(current.building!=0 && (next-prior).sqrMagnitude<.00003f && (desired-prior).sqrMagnitude>.04f &&
                CampusPedestrians.Sidestep(actor,prior,segmentStart,segmentEnd,step,out var side))next=side;
            desired=next;direction=next-prior;
        }else if(visible)visible=CampusPedestrians.Admit(actor,desired,gap);
        actor.transform.position=desired;
        if(actor.gameObject.activeSelf!=visible)actor.gameObject.SetActive(visible);
        if(!visible)return;
        float x=Vector3.Dot(world.Cam.transform.right,direction),z=Vector3.Dot(world.Cam.transform.forward,direction);
        int row=direction.sqrMagnitude<.000001f?4:Mathf.Abs(x)>Mathf.Abs(z)?x>0?3:1:z>0?2:0;
        actor.SetPose(row,(int)(Time.time*(row==4?1.5f:7f))+actor.EmployeeId);
    }

    internal void FindEmployee(CampusActor actor)
    {
        if(!actor)return;
        Desk(DeskTab.Closed);
        chosen=null;menu=Flyout.None;loungeCard=false;
        RefreshRoomMarker();
        CampusStudentCards.Observe(actor);
        FollowEmployee(actor);
    }
    internal void FocusFaculty(int id)
    {
        if(id>=0 && id<facultyWalks.Length)FindEmployee(facultyWalks[id]?.actor);
    }
    internal void FollowEmployee(CampusActor actor)
    {
        if(actor.Building==0){if(IsInside)Exit();}
        else if(plan==null || plan.building!=actor.Building || plan.level!=actor.Floor){
            PrepareFloorResources();
            world.ShowExterior(false);SetFloor(actor.Building,actor.Floor);
            if(chosen!=null){chosen=null;RefreshRoomMarker();}
        }
        world.Frame(actor.transform.position+Vector3.up*.62f,actor.Building==0?4.6f:3.35f,
            actor.Building==0?42:-8,49);
    }

    bool StaffSightlines(CampusActor person)
    {
        for(int i=0;i<plan.rooms.Length && i<staffWallHeights.Length;i++){
            var room=plan.rooms[i];var inverse=Quaternion.Inverse(room.Rotation);
            bool blocks=CohortJourney.WallBetween(room,inverse,inverse*(-world.Cam.transform.forward),person.transform.position);
            staffWallHeights[i]=blocks?.29f:1.7f;
        }
        CampusFloorMesh.ApplyCutaways(staffWallHeights);
        return true;
    }
}
