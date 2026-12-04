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
        public readonly List<StaffStop> stops=new();
        public string teaching, preparing;
        public void Stop(float minute,StaffPoint p,string activity)=>stops.Add(new StaffStop(minute,p,activity));
        public void Walk(float from,float until,List<StaffPoint> path,bool reverse,string activity)
        {
            float total=0;
            for(int i=1;i<path.Count;i++)total+=Distance(path[i-1],path[i]);
            float at=0;
            for(int i=0;i<path.Count;i++){
                int k=reverse?path.Count-1-i:i;
                if(i>0)at+=Distance(path[k],path[k+(reverse?1:-1)]);
                Stop(Mathf.Lerp(from,until,at/Mathf.Max(.001f,total)),path[k],activity);
            }
        }
        // Walking to the lift and exiting it take place on different stages.
        static float Distance(StaffPoint a,StaffPoint b)=>a.SameFloor(b)?Vector3.Distance(a.feet,b.feet):1.6f;
    }

    readonly FacultyWalk[] facultyWalks=new FacultyWalk[AcademicState.Faculty.Length];
    readonly RoomProgress[] facultyRooms=new RoomProgress[AcademicState.Faculty.Length];
    readonly float[] staffWallHeights=new float[64];
    internal static int FacultyLook(int id)=>(6+id)%CampusSprites.LookCount;
    static Vector3 Feet(float x,float z)=>new Vector3(x,.17f,z);
    static StaffPoint Exterior(float x,float z)=>new StaffPoint(0,0,new Vector3(x,.11f,z));
    static StaffPoint FloorPoint(FloorPlan floor,Vector3 p)=>new StaffPoint(floor.building,floor.level,p);
    static Vector3 TeachingPoint(CampusRoom room,float shift=0)
    {
        float edge=room.width*.5f,back=room.depth*.5f;
        return room.IsHall?room.Local(shift,.244f,back-.60f):
            room.Local(-edge*.68f+shift,.17f,back-.40f);
    }

    static StaffPoint Lift(FloorPlan floor,int id){
        var cabin=System.Array.Find(floor.rooms,r=>r.id.EndsWith((id&1)==0?"-lift":"-lift2"));
        if(cabin==null)cabin=System.Array.Find(floor.rooms,r=>r.kind=="lift");
        return FloorPoint(floor,cabin!=null?cabin.Local(0,.17f,cabin.depth*.32f):Feet(1.3f,-.5f));
    }

    // Follow the aisle past the front row, the room door, and the bend of the V-shaped hall.
    static List<StaffPoint> ClassroomToLift(FloorPlan floor,CampusRoom room,int id)
    {
        var route=new List<StaffPoint>();
        var lift=Lift(floor,id);
        void Point(Vector3 p)=>route.Add(FloorPoint(floor,p));
        if(room!=null){
            float side=CampusFloorMesh.DoorSide(room);
            Point(TeachingPoint(room));
            if(room.IsHall){
                for(int row=3;row>=0;row--){
                    Vector3 seat=CampusFloorMesh.Seat(room,row*4+1);
                    Point(room.Local(0,.17f+seat.y,seat.z-.13f));
                }
                Point(room.Local(0,.17f,-room.depth*.5f-.38f));
            }else if(CampusFloorMesh.SideDoor(room)){
                Point(room.Local(room.width*side*.4f,.17f,room.depth*.35f));
                Point(room.Local(room.width*side*.4f,.17f,0));
                Point(room.Local(side*(room.width*.5f+.18f),.17f,0));
                Point(Feet(0,room.z));
            }else{
                Point(room.Local(-room.width*.40f,.17f,side*room.depth*.40f));
                Point(room.Local(0,.17f,side*room.depth*.40f));
                Point(room.Local(0,.17f,side*(room.depth*.5f+.38f)));
            }
        }else Point(Feet(4.3f+(id%8)*.66f,-.10f));
        Point(Feet(0,-.09f));Point(Feet(lift.feet.x,-.09f));route.Add(lift);
        return route;
    }

    void BuildFacultyDay(FacultyWalk walk,int id,RoomProgress assignment,bool canDine)
    {
        walk.stops.Clear();walk.assignment=assignment;walk.hasCanteen=canDine;walk.initialized=true;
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
        walk.preparing=room!=null?"Готовит материалы в "+code:"Работает в коридоре";
        var corridor=ClassroomToLift(floor,room,id);
        var desk=corridor[0];var promenade=new List<StaffPoint>(corridor);
        promenade.Add(Exterior(-.72f,.24f));promenade.Add(Exterior(-.72f,-4.95f));
        var tree=Exterior(-3.9f-(id%8)*.87f,-5.24f+(id%2)*.48f);
        promenade.Add(tree);
        walk.Walk(525,537,corridor,true,"Идёт к аудитории");

        var nearDoor=corridor.GetRange(0,Mathf.Min(corridor.Count,room==null?2:4));
        var lunch=new List<StaffPoint>();
        if(canDine){
            var kitchen=System.Array.Find(teachingFloor.rooms,r=>r.kind=="canteen");
            if(floor==teachingFloor && room!=null && room.x<0){
                lunch.AddRange(corridor.GetRange(0,corridor.Count-3));
            }else{
                lunch.AddRange(corridor);
                if(floor!=teachingFloor)lunch.Add(Lift(teachingFloor,id));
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
            if(room==null && i%2==0){
                walk.Walk(start,start+18,promenade,false,"Идёт к пруду");
                walk.Stop(start+18,tree,"Отдыхает на набережной");
                walk.Walk(end-18,end,promenade,true,"Возвращается в корпус");
            }else walk.Stop(start,desk,walk.preparing);
            if(i==starts.Length-1){
                walk.Walk(end,1182,corridor,false,"Идёт к выходу");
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
            if(!walk.initialized || owner!=walk.assignment || usesKitchen!=walk.hasCanteen)
                BuildFacultyDay(walk,id,owner,usesKitchen);
            if(CampusCommute.Staff(walk.actor,2+id%2,(id%8)/2,world.Cam,out bool aboard)){
                bool visible=!aboard && (id<AcademicState.BaseFacultyCount || CampusStudentCards.Observed==walk.actor);
                if(walk.actor.gameObject.activeSelf!=visible)walk.actor.gameObject.SetActive(visible);
            }else SampleFaculty(walk,minute);
        }
    }

    void SampleFaculty(FacultyWalk walk,float minute)
    {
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
        var actor=walk.actor;actor.Building=current.building;actor.Floor=current.floor;
        actor.gameObject.layer=current.building==0?8:0;
        bool visible=current.building==0 || plan!=null && plan.building==current.building && plan.level==current.floor;
        if(actor.gameObject.activeSelf!=visible)actor.gameObject.SetActive(visible);
        var direction=crossing?Vector3.zero:b.point.feet-a.point.feet;
        Vector3 position=crossing?current.feet:Vector3.Lerp(a.point.feet,b.point.feet,t);
        actor.transform.localScale=Vector3.one*(current.building==0?1.54f:.90f);
        actor.Activity=crossing?"Едет в лифте":a.activity;
        if(walk.classroom!=null && a.activity==walk.preparing && State.IsRoomTeaching(walk.assignment.id)){
            actor.Activity=walk.teaching;
            // A short trip to the centre of the board and back during an otherwise stationary lecture.
            float phase=Mathf.Repeat(minute+walk.actor.EmployeeId*4.7f,AcademicState.TimetableLessonMinutes);
            float stride=Mathf.Min(walk.classroom.width*.27f,walk.classroom.IsHall?1.64f:.83f);
            float shift=phase<39?0:phase<46?stride*Mathf.InverseLerp(39,46,phase):
                phase<62?stride:stride*(1-Mathf.InverseLerp(62,69,phase));
            position=TeachingPoint(walk.classroom,shift);
            if(phase is >=39 and <46 or >=62 and <69)
                direction=walk.classroom.Rotation*Vector3.right*(phase<46?1:-1);
        }
        if(current.building!=0){
            var space=new CampusFloorSpace(current.building,current.floor);
            actor.transform.position=space.WorldPoint(position);
            direction=space.WorldPoint(position+direction)-actor.transform.position;
        }else actor.transform.position=position;
        if(!visible)return;
        float x=Vector3.Dot(world.Cam.transform.right,direction),z=Vector3.Dot(world.Cam.transform.forward,direction);
        int row=direction.sqrMagnitude<.0004f?4:Mathf.Abs(x)>Mathf.Abs(z)?x>0?3:1:z>0?2:0;
        actor.SetPose(row,(int)(Time.time*(row==4?1.5f:7f))+actor.EmployeeId);
    }

    internal void FindEmployee(CampusActor actor)
    {
        if(!actor)return;
        Desk(DeskTab.Closed);
        chosen=null;menu=Flyout.None;loungeCard=false;
        RefreshRoomMarker();
        CampusStudentCards.Observe(actor);
        FollowEmployee(actor,true);
    }
    internal void FocusFaculty(int id)
    {
        if(id>=0 && id<facultyWalks.Length)FindEmployee(facultyWalks[id]?.actor);
    }
    internal void FollowEmployee(CampusActor actor,bool ease=false)
    {
        if(actor.Building==0){if(IsInside){Exit(false);ease=true;}}
        else if(plan==null || plan.building!=actor.Building || plan.level!=actor.Floor){
            PrepareFloorResources();
            SetFloor(actor.Building,actor.Floor);ease=true;
        }
        var target=actor.transform.position+Vector3.up*.62f;
        float size=actor.Building==0?4.6f:2.9f,angle=actor.Building==0?42:FloorYaw;
        if(ease)world.Frame(target,size,angle,52);
        else if(!world.CameraMoving)world.FrameImmediately(target,size,angle,52);
    }

    bool StaffSightlines(CampusActor person)
    {
        if(person.Building!=plan.building || person.Floor!=plan.level)return false;
        var local=FloorSpace.PlanPoint(person.transform.position);
        var view=FloorSpace.PlanDirection(person.transform.position,-world.Cam.transform.forward);
        for(int i=0;i<plan.rooms.Length && i<staffWallHeights.Length;i++){
            var room=plan.rooms[i];var inverse=Quaternion.Inverse(room.Rotation);
            bool blocks=CohortJourney.WallBetween(room,inverse,inverse*view,local);
            staffWallHeights[i]=blocks?.29f:1.7f;
        }
        CampusFloorMesh.ApplyCutaways(staffWallHeights);
        return true;
    }
}
