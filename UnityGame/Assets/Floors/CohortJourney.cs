using System.Collections.Generic;
using UnityEngine;

internal sealed partial class CohortJourney
{
    enum Phase { Entrance, Boarding, Ascent, ToClass, Leaving, Filling, Lunch, Ready }
    internal sealed class Walker
    {
        public CampusActor actor;
        public readonly List<Vector3> path = new List<Vector3>(10);
        public int next, finalPose, arrivalIndex, outingStart;
        public float delay,mealWait;
        Vector3 routeOrigin;
        public bool visible, carrying, commuting;
        public FloorTraffic traffic;
        public Walker aheadAtDoor;
        public int clearByWaypoint,waitFrom;
        public bool WaitingForGroup => aheadAtDoor!=null && next>=waitFrom && aheadAtDoor.visible &&
            aheadAtDoor.next<aheadAtDoor.clearByWaypoint && aheadAtDoor.next>=aheadAtDoor.waitFrom;
        internal bool seatedWhileWaiting;
        Vector3 waitingFacing;
        public Vector3 seatFacing=Vector3.forward;
        public Vector3 Position => actor.transform.position;
        public void Route(Vector3 origin,float wait,bool show=true,int pose=4)
        {
            seatedWhileWaiting=visible && next>=path.Count && (finalPose==5 || finalPose==6) &&
                (Position-origin).sqrMagnitude<.0005f;
            waitingFacing=seatFacing;
            bool stationary=actor.gameObject.activeSelf && (Position-origin).sqrMagnitude<.0005f;
            routeOrigin=origin;CampusPedestrians.Stop(actor);
            aheadAtDoor=null;clearByWaypoint=0;waitFrom=0;outingStart=-1;
            actor.transform.position=origin; visible=show;
            actor.gameObject.SetActive(show && (stationary || wait<=0 && CampusPedestrians.Admit(actor,origin,Gap))); path.Clear(); next=0; delay=wait; finalPose=pose;seatFacing=Vector3.forward;
        }
        bool CanRoundCorner(Vector3 feet,Vector3 corner,Vector3 onward,float travel)
        {
            if(Mathf.Abs(feet.y-corner.y)>.03f || Mathf.Abs(onward.y-corner.y)>.03f)return false;
            // The replacement leg must stay on the walkable side of furniture and walls.
            return CampusPedestrians.Clear(actor,feet,Vector3.MoveTowards(feet,onward,travel),Gap) &&
                CampusInteriorNavigation.ClearMovement(actor,feet,onward);
        }
        float Gap=>actor.gameObject.layer==8?CampusPedestrians.OutdoorGap:CampusPedestrians.IndoorGap;

        public bool Step(float dt,Camera camera,float animation)
        {
            if(!visible)return true;
            delay=Mathf.Max(0,delay-dt);
            if(aheadAtDoor!=null && (!aheadAtDoor.visible || aheadAtDoor.next>=aheadAtDoor.clearByWaypoint))aheadAtDoor=null;
            if(delay>0 || WaitingForGroup){
                CampusPedestrians.Stop(actor);
                if(seatedWhileWaiting)actor.SetSeated(false,(int)(animation*1.4f),waitingFacing);
                else actor.SetPose(4,(int)(animation*1.6f));
                return false;
            }
            if(!actor.gameObject.activeSelf){
                if(!CampusPedestrians.Admit(actor,Position,Gap))return false;
                actor.gameObject.SetActive(true);
            }
            seatedWhileWaiting=false;
            Vector3 start=Position;
            float remainingTime=Mathf.Min(dt,.18f);
            while(next<path.Count)
            {
                var old=Position; var target=path[next];
                var remaining=target-old; float distance=remaining.magnitude;
                Vector3 segmentStart=next==0?routeOrigin:path[next-1];
                float pace=actor.gameObject.layer==8?CampusCommute.EntranceSpeed(old):
                    Mathf.Abs(target.y-segmentStart.y)>.07f?1.12f:3.1f;
                float travel=remainingTime*pace;
                var lookAhead=target;
                if(next+1<path.Count && Vector3.Dot((path[next+1]-target).normalized,remaining.normalized)>.65f)
                    lookAhead=path[next+1];
                bool indoor=actor.gameObject.layer!=8;
                var reached=CampusPedestrians.Advance(actor,old,target,travel,Gap,lookAhead,
                    transit:indoor && (next+1<path.Count || CampusPedestrians.Admit(actor,target,Gap)));
                if((reached-target).sqrMagnitude>.00000001f){
                    if((reached-old).sqrMagnitude<.00003f && actor.gameObject.layer!=8 &&
                        CampusPedestrians.BlockedFor(actor)>.23f){
                        if(next+1<path.Count && distance<Gap*1.65f && CanRoundCorner(old,target,path[next+1],travel)){
                            next++;
                            continue;
                        }
                        if(CampusPedestrians.Sidestep(actor,old,segmentStart,target,travel,out var sidestep))reached=sidestep;
                    }
                    actor.transform.position=reached;
                    break;
                }
                actor.transform.position=target; remainingTime=Mathf.Max(0,remainingTime-distance/pace); next++;
            }
            if(next>=path.Count)
            {
                CampusPedestrians.Stop(actor);
                if(finalPose<0){visible=false;actor.gameObject.SetActive(false);}
                else if(finalPose==5 || finalPose==6)actor.SetSeated(finalPose==6,(int)(animation*1.4f),seatFacing);
                else actor.SetPose(finalPose,(int)(animation*2f));
                return true;
            }
            actor.TravelPose(Position-start,camera,carrying);
            return false;
        }
    }

    const float Ground=.17f;
    readonly CampusWorld world;
    readonly Material material;
    readonly Transform root;
    readonly Walker[] students;
    readonly FloorPlan plan;
    CampusRoom room;
    readonly CampusRoom[] lifts;
    readonly CampusRoom stairs;
    readonly AcademicState state;
    int doorSide;
    readonly bool stem;
    readonly CohortLift[] cabs=new CohortLift[2];
    Phase phase;
    float elapsed, animation;
    int attended, seats;
    public string RoomId => room.Key;
    public bool Settled => phase==Phase.Ready;
    public bool OnPlan(FloorPlan other) => other==plan;
    internal CampusRoom RoomOnPlan(string id)=>System.Array.Find(plan.rooms,candidate=>candidate.Key==id);
    public string Status
    {
        get
        {
            switch(phase)
            {
                case Phase.Entrance:return "Группа 01 входит в корпус";
                case Phase.Boarding:return "Посадка в лифт";
                case Phase.Ascent:return "Лифт · этаж "+(1+Mathf.RoundToInt(2*RideHeight()/(2*CohortLift.Storey)));
                case Phase.ToClass:return "Группа идёт в аудиторию "+room.code;
                case Phase.Lunch:return DiningStatus;
                case Phase.Leaving:return "Занятие окончено";
                case Phase.Filling:return "Студенты занимают места";
                default: return SeatCount+" за партами · "+(students.Length-attended-SeatCount)+" у двери";
            }
        }
    }
    int SeatCount => Mathf.Min(students.Length-attended,seats);

    public CohortJourney(CampusWorld world, Material material, FloorPlan plan, CampusRoom room,
                         RoomProgress progress,AcademicState state,bool firstArrival,bool walkFromLift,int scheduledGroup=-1)
    {
        this.world=world; this.material=material; this.plan=plan; this.room=room;
        this.state=state;group=scheduledGroup;
        GroupName="Группа "+(GroupLabelIndex+1).ToString("00");
        attended=group<0?state.attended:0;seats=progress.Seats;
        int groupSize=group<0?AcademicState.GroupSize:progress.Enrolment;
        students=new Walker[groupSize];
        lunchSteps=new LunchStep[groupSize];queueSlot=new int[groupSize];seatSlot=new int[groupSize];
        firstQueuePoint=new int[groupSize];lunchTimer=new float[groupSize];
        cohortDay=CampusClock.DayIndex;
        places=new BreakPlace[groupSize];
        loungeSlot=new int[groupSize];
        lifts=System.Array.FindAll(plan.rooms,r=>r.kind=="lift");
        stairs=CampusStairs.Room(plan);
        doorSide=CampusFloorMesh.DoorSide(room);
        stem=plan.building==2 && room.z < -4;
        root=new GameObject(GroupName+" · "+room.code).transform;
        for(int i=0;i<students.Length;i++){
            int arrival=group<0?i:(i+4*(state.timetableRound&1))%AcademicState.GroupSize;
            int person=group<0?i:group*AcademicState.GroupSize+arrival+(i>=AcademicState.GroupSize?1000:0);
            int look=person%CampusSprites.LookCount;
            var actor=CampusSprites.Student(root,look,Vector3.zero,1.08f);
            actor.Profile=person;actor.IsEnrolled=true;actor.Building=plan.building;actor.Floor=plan.level;
            students[i]=new Walker{actor=actor,arrivalIndex=arrival};
        }
        if(group>=0){Settle();return;}
        if(CampusCommute.Minute>=AcademicState.GroupEndMinute(0) && string.IsNullOrEmpty(state.manualRoom) && state.diningMask==0 && state.legacyRestMask==0){
            SetOffCampus();return;
        }
        if((state.diningMask!=0 || state.legacyRestMask!=0) && BeginLunch(true))return;
        if(firstArrival)Entrance();
        else if(walkFromLift)WalkFromLift();
        else Settle();
    }

    void Change(Phase next){phase=next;elapsed=0;}
    void Layers(int layer)
    {
        foreach(var student in students){
            student.actor.gameObject.layer=layer;
            student.actor.Building=layer==8?0:plan.building;
            student.actor.Floor=layer==8?0:plan.level;
        }
    }
    public void Show(bool value)
    {
        bool show=value && CampusCommute.StudentsOnCampus;
        if(root.gameObject.activeSelf==show)return;
        if(show){
            // Reinstate each moving actor through the same admission check as a lift exit.
            foreach(var walker in students)
                if(walker.next<walker.path.Count || walker.finalPose==4)walker.actor.gameObject.SetActive(false);
        }
        root.gameObject.SetActive(show);
    }

    internal void ArriveForDay()
    {
        if(DiningActive)return;
        if(group>=0){leavingCampus=false;FirstWalk(false);}
        else WalkFromLift();
    }

    internal void LeaveForStop()
    {
        if(DiningActive)return;
        for(int i=0;i<students.Length;i++){
            var rider=students[i];
            if(!rider.visible || !rider.actor.gameObject.activeSelf || rider.finalPose==-1)continue;
            bool seated=rider.finalPose==5 && (rider.Position-Seat(Mathf.Max(0,i-attended),Ground)).sqrMagnitude<.18f;
            rider.Route(rider.Position,ReleaseOrder(i)*.46f,true,-1);
            if(seated)LeaveDesk(rider,i-attended);
            if(plan.building==1 && plan.level==1){
                if(room.x<0)rider.path.Add(new Vector3(0,Ground,-.28f));
                rider.path.Add(LobbyHall(false));
                rider.path.Add(LobbyLane(CampusLobby.Door(plan),false));
            }else{
                if(stem)rider.path.Add(new Vector3(-.31f,Ground,-.31f));
                else if(room.x<0)rider.path.Add(new Vector3(0,Ground,-.35f));
                WalkDown(rider,i);
            }
        }
        StageRoomExits();
    }

    void StageRoomExits()
    {
        Walker ahead=null;
        for(int order=0;order<students.Length;order++){
            // Reverse the seat ordering so that the aisle pair is released before the window seats.
            int column=(order%4) switch { 0=>1,1=>2,2=>0,_=>3 };
            var walker=students[order/4*4+column];
            if(walker.clearByWaypoint==0)continue;
            walker.aheadAtDoor=ahead;
            ahead=walker;
        }
    }

    int ReleaseOrder(int index)
    {
        // The middle seats clear the aisle before the ones against the walls.
        int column=index%4;
        int order=column switch { 1=>0,2=>1,0=>2,_=>3 };
        return (index/4)*4+order;
    }

    public void Dispose()
    {
        ReleaseCars();
        ReleaseRestroom();
        if(!root)return;
        root.gameObject.SetActive(false);
        Object.Destroy(root.gameObject);
    }

    void ReleaseCars()
    {
        for(int i=0;i<cabs.Length;i++)if(cabs[i]!=null){cabs[i].Dispose();cabs[i]=null;}
    }

    void Entrance()
    {
        Change(Phase.Entrance);
        // The commuters on the map already represent these students; the lift takes over after the door.
        foreach(var student in students)student.Route(student.Position,0,false);
    }

    void WaitForFirstLift()
    {
        int ready=0;
        for(int i=attended;i<students.Length;i++){
            var student=students[i];
            student.commuting=CampusCommute.ArrivingOutside(student.actor.Profile);
            if(!student.commuting)ready++;
        }
        if(ready>=Mathf.Min(4,SeatCount)){
            if(stairs!=null)WalkFromLift();
            else Board();
        }
    }

    static Vector3 CabPlace(int i)
    {
        float bank=i/4==0?-1.03f:1.03f;
        bool back=i%4<2;
        float seat=(i%2==0?-.29f:.29f)+(back?.065f:-.065f);
        return CohortLift.Origin+new Vector3(bank+seat,.085f,back?.43f:-.42f);
    }

    void Board()
    {
        Change(Phase.Boarding); Layers(0);
        for(int i=0;i<cabs.Length;i++){cabs[i]=new CohortLift(root,material,i);cabs[i].Pose(0,1);}
        CampusSound.Play("door");
        for(int i=0;i<students.Length;i++)
        {
            var w=students[i]; w.actor.transform.localScale=Vector3.one*1.04f;
            int order=Mathf.Max(0,i-attended);
            var place=CabPlace(order);
            w.Route(CohortLift.Origin+new Vector3(place.x-CohortLift.Origin.x,.08f,-2.20f-(order%4/2)*.60f),(order%4)*.26f,i>=attended && !w.commuting);
            w.path.Add(new Vector3(place.x,place.y,CohortLift.Origin.z-.78f));
            w.path.Add(place);
        }
    }

    float RideHeight()=>Mathf.SmoothStep(0,2*CohortLift.Storey,Mathf.InverseLerp(.42f,2.95f,elapsed));
    void Ride()
    {
        float height=RideHeight();
        float open=elapsed<.5f?1-Mathf.Clamp01(elapsed/.42f):Mathf.Clamp01((elapsed-2.95f)/.42f);
        foreach(var cab in cabs)cab.Pose(height,open);
        for(int i=attended;i<students.Length;i++)
        {
            var w=students[i];w.actor.transform.position=CabPlace(i-attended)+Vector3.up*height;
            w.actor.SetPose(4,(int)(animation*1.7f+i));
        }
    }

    Vector3 LiftDoor(int index)=>stairs!=null?CampusStairs.Landing(stairs):lifts[index/4%lifts.Length].Local(0,Ground,.31f);
    void WalkDown(Walker walker,int index)
    {
        walker.path.Add(LiftHall(index,false)+Vector3.back*.22f);
        walker.path.Add(LiftLane(index,false));
        if(stairs!=null && plan.level>1){
            walker.path.Add(CampusStairs.Near(stairs,false));
            for(int step=0;step<CampusStairs.Steps;step++)walker.path.Add(CampusStairs.Step(stairs,false,step));
            walker.path.Add(CampusStairs.Far(stairs,false));
        }
    }

    void WalkOut(Walker walker,int index)
    {
        if(stairs!=null && plan.level>1){
            for(int step=CampusStairs.Steps-1;step>=0;step--)walker.path.Add(CampusStairs.Step(stairs,false,step));
            walker.path.Add(CampusStairs.Near(stairs,false));
            walker.path.Add(LiftDoor(index));
        }
        walker.path.Add(ArrivalHall(index));
    }
    Vector3 LiftLane(int index,bool leavingLift)=>stairs!=null?LiftDoor(index):
        LiftDoor(index)+Vector3.right*(leavingLift?.25f:-.25f);
    Vector3 LiftHall(int index,bool leavingLift)=>new Vector3(LiftLane(index,leavingLift).x,Ground,leavingLift?.22f:0);
    bool GroundLobby=>plan.building==1 && plan.level==1;
    static Vector3 LobbyLane(Vector3 point,bool entering)=>point+Vector3.right*(entering?.27f:-.27f);
    Vector3 LobbyHall(bool entering)=>LobbyLane(CampusLobby.Hall(plan),entering)+Vector3.forward*(entering?.29f:-.29f);
    Vector3 ArrivalDoor(int index)=>stairs!=null && plan.level>1?CampusStairs.Far(stairs,false):
        GroundLobby?LobbyLane(CampusLobby.Door(plan),true):LiftLane(index,true);
    Vector3 ArrivalHall(int index)=>GroundLobby?LobbyHall(true):LiftHall(index,true);
    Vector3 HallBend(bool entering=true)=>new Vector3(0,Ground,GroundLobby?(entering?.29f:-.29f):0);
    Vector3 AtDoor(float x,float distance,float y=Ground)
    {
        if(stem)return room.Local(doorSide*(room.width*.5f+distance),y,x);
        return room.Local(x,y,doorSide*(room.depth*.5f+distance));
    }
    Vector3 HallAtDoor=>stem?new Vector3(0,Ground,room.z):AtDoor(0,.63f);
    Vector3 HallLane(bool departing)
    {
        if(stem)return new Vector3(departing?-.31f:.31f,Ground,room.z);
        return room.Local(0,Ground,doorSide*(room.depth*.5f+(departing?.90f:.34f)));
    }
    Vector3 Queue(int index)
    {
        int perRow=Mathf.Max(2,Mathf.FloorToInt((room.width*.5f-.25f)/.48f));
        return AtDoor(.62f+(index%perRow)*.48f,.33f+(index/perRow)*.46f);
    }
    Vector3 Seat(int i,float y)
    {
        var local=CampusFloorMesh.Seat(room,i);
        return room.Local(local.x,y+local.y,local.z);
    }
    void ToDestination(Walker w,int i)
    {
        int position=i-attended;
        if(position<SeatCount)
        {
            var approach=CampusInteriorNavigation.ApproachChair(room,position);
            int occupied=w.path.Count==0?CampusInteriorNavigation.OccupiedChair(room,w.Position,seats):-1;
            if(occupied!=position){
                if(occupied>=0)AddChairExit(w,occupied);
                else{
                    w.path.Add(HallLane(false));
                    w.path.Add(CampusInteriorNavigation.ClassroomDoor(room,.13f));
                    w.path.Add(approach[0]);
                }
                if(w.clearByWaypoint==0)w.clearByWaypoint=w.path.Count;
                for(int point=1;point<approach.Count;point++)w.path.Add(approach[point]);
            }
            w.finalPose=5;
            w.seatFacing=CampusFloorMesh.SeatFacing(room,position);
        }
        else{
            w.path.Add(HallLane(false));
            w.path.Add(Queue(position-SeatCount));
        }
    }

    void AddChairExit(Walker walker,int index)
    {
        var path=CampusInteriorNavigation.ApproachChair(room,index);
        float shortest=float.PositiveInfinity;
        int previous=0;
        Vector3 join=path[0];
        for(int i=1;i<path.Count;i++){
            Vector3 segment=path[i]-path[i-1];
            float t=Mathf.Clamp01(Vector3.Dot(walker.Position-path[i-1],segment)/Mathf.Max(.0001f,segment.sqrMagnitude));
            var candidate=Vector3.Lerp(path[i-1],path[i],t);
            float distance=(candidate-walker.Position).sqrMagnitude;
            if(distance>=shortest)continue;
            shortest=distance;previous=i-1;join=candidate;
        }
        if(shortest>.00001f)walker.path.Add(join);
        for(int i=previous;i>=0;i--)
            if((join-path[i]).sqrMagnitude>.00001f)walker.path.Add(path[i]);
    }

    void WalkFromLift()
    {
        Change(Phase.ToClass); Layers(0);
        ReleaseCars();
        for(int i=0;i<students.Length;i++)
        {
            var w=students[i];w.actor.transform.localScale=Vector3.one*1.08f;
            int order=Mathf.Max(0,i-attended);
            int nearBank=stairs!=null || room.x<lifts[0].x || stem?0:1;
            float mergeWait=order/4==nearBank || students.Length-attended<=4 ? 0 : .58f;
            w.Route(ArrivalDoor(order),stairs!=null?order*.35f:(order%4)*.41f+mergeWait,i>=attended && !w.commuting);
            if(i<attended)continue;
            // Hide each sprite behind the lift threshold until their turn to step out.
            if(order%4!=0)w.actor.gameObject.SetActive(false);
            WalkOut(w,order);
            if(room.x<0||stem)w.path.Add(HallBend());
            if(i-attended<SeatCount)w.path.Add(HallAtDoor);
            ToDestination(w,i);
        }
    }

    void Settle()
    {
        Change(Phase.Ready); Layers(0);
        ReleaseCars();
        for(int i=0;i<students.Length;i++)
        {
            int position=i-attended;bool seated=position>=0 && position<SeatCount;
            var w=students[i]; w.actor.transform.localScale=Vector3.one*1.08f;
            w.Route(position<0?LiftDoor(i):seated?Seat(position,.17f):Queue(position-SeatCount),
                    0,position>=0 && !w.commuting,seated?5:4);
            if(seated)w.seatFacing=CampusFloorMesh.SeatFacing(room,position);
            w.Step(0,world.Cam,animation+i);
        }
    }
    public void Capacity(int newSeats)
    {
        if(newSeats==seats)return;
        int previous=SeatCount;seats=newSeats;
        if(phase!=Phase.Ready||previous==SeatCount)return;
        Change(Phase.Filling);
        for(int i=attended+previous;i<students.Length;i++)
        {
            var w=students[i];w.Route(w.Position,.12f*(i-attended-previous));
            ToDestination(w,i);
        }
    }

    public void Dismiss(int nextAttended)
    {
        if((state.diningMask!=0 || state.legacyRestMask!=0) && BeginLunch(false))return;
        int before=attended, leaving=SeatCount;
        Change(Phase.Leaving);
        for(int i=before;i<before+leaving;i++)
        {
            var w=students[i];w.Route(w.Position,(i-before)*.14f,true,-1);
            LeaveDesk(w,i-before);
            if(room.x<0||stem)w.path.Add(HallBend(false));
            WalkDown(w,i);
        }
        StageRoomExits();
        attended=nextAttended;
        if(attended>0)
        {
            Change(Phase.Filling);
            for(int i=attended;i<students.Length;i++)
            {
                var w=students[i];w.Route(w.Position,1.35f+(i-attended)*.22f);
                ToDestination(w,i);
            }
        }
    }

    // One threshold per room keeps the whole obstructing wall and its trim together.
    readonly float[] wallHeights=new float[64];
    readonly bool[] blockedWalls=new bool[64];
    Vector3 sightlineView;
    float nextSightline;

    public void ShowSightlines(Camera camera,IReadOnlyList<CohortJourney> peers=null)
    {
        Vector3 towardCamera=-camera.transform.forward;
        if(Time.unscaledTime>=nextSightline || (towardCamera-sightlineView).sqrMagnitude>.00015f){
            nextSightline=Time.unscaledTime+.085f;
            sightlineView=towardCamera;
            CheckSightlines(towardCamera,peers);
        }
        for(int i=0;i<plan.rooms.Length && i<wallHeights.Length;i++){
            if(wallHeights[i]==0)wallHeights[i]=1.7f;
            wallHeights[i]=Mathf.MoveTowards(wallHeights[i],blockedWalls[i]?.38f:1.7f,Time.unscaledDeltaTime*8);
        }
        CampusFloorMesh.ApplyCutaways(wallHeights);
    }

    void CheckSightlines(Vector3 towardCamera,IReadOnlyList<CohortJourney> peers)
    {
        for(int i=0;i<plan.rooms.Length && i<blockedWalls.Length;i++){
            var r=plan.rooms[i];
            var inverse=Quaternion.Inverse(r.Rotation);
            var ray=inverse*towardCamera;
            bool blocked=false;
            if(Mathf.Abs(ray.z)>.02f){
                blocked=BlocksWall(r,inverse,ray);
                if(peers!=null)foreach(var other in peers){
                    if(blocked)break;
                    if(other!=this && other.OnPlan(plan))blocked=other.BlocksWall(r,inverse,ray);
                }
            }
            blockedWalls[i]=blocked;
        }
    }

    internal static bool WallBetween(CampusRoom room,Quaternion inverse,Vector3 ray,Vector3 point)
    {
        if(Mathf.Abs(ray.z)<.02f)return false;
        var local=inverse*(point-room.Position);
        float distance=(room.depth*.5f-local.z)/ray.z;
        return distance>0 && local.y+ray.y*distance<1.58f &&
            Mathf.Abs(local.x+ray.x*distance)<room.width*.5f+.18f;
    }

    bool BlocksWall(CampusRoom r,Quaternion inverse,Vector3 ray)
    {
        foreach(var student in students){
            if(!student.visible || !student.actor.gameObject.activeInHierarchy || student.actor.gameObject.layer!=0)continue;
            if(WallBetween(r,inverse,ray,student.Position))return true;
        }
        return false;
    }

    bool WaitAtCampusGate(Walker w,int index,bool onFloor)
    {
        int person=w.arrivalIndex;
        float minute=CampusCommute.Minute;
        int tier=state.TransitToday;
        float entry=AcademicState.CampusEntryMinute(tier,GroupLabelIndex,person);
        bool stillOutside=onFloor && CampusCommute.ArrivingOutside(w.actor.Profile);
        if(index>=attended && (stillOutside || entry>AcademicState.TimetableStarts[0] && minute<entry+2f)){
            w.commuting=true;
            if(w.actor.gameObject.activeSelf)w.actor.gameObject.SetActive(false);
            return true;
        }
        if(!w.commuting || !onFloor)return false;
        w.commuting=false;
        if(index<attended)return false;
        w.actor.gameObject.layer=0;
        w.actor.transform.localScale=Vector3.one*1.08f;
        w.Route(ArrivalDoor(index),0);
        w.actor.gameObject.SetActive(false);
        WalkOut(w,index);
        if(room.x<0 || stem)w.path.Add(HallBend());
        w.path.Add(HallAtDoor);
        ToDestination(w,index);
        return false;
    }

    public bool Tick(float dt)
    {
        animation+=dt; elapsed+=dt;
        if(DiningActive){TickLunch(Mathf.Min(dt,.3f));return false;}
        if(phase==Phase.Entrance){WaitForFirstLift();return false;}
        string activity=phase==Phase.Ascent || phase==Phase.Boarding ? "Едет на лифте" : "Идёт по коридору";
        foreach(var w in students){
            bool settled=phase==Phase.Ready && w.visible && w.delay<=0 && w.next>=w.path.Count;
            w.actor.WaitingRoom=settled && w.finalPose==4?room.Key:null;
            w.actor.Activity=settled?(w.finalPose==5?"На занятии":"Ждёт у аудитории"):activity;
        }
        if(phase==Phase.Ascent)
        {
            Ride();
            if(elapsed>=3.55f){CampusSound.Play("elevator");WalkFromLift();}
            return false;
        }
        bool done=true, readyToTeach=true;
        for(int i=0;i<students.Length;i++)
        {
            var w=students[i];
            if(phase!=Phase.Leaving && WaitAtCampusGate(w,i,phase==Phase.ToClass || phase==Phase.Ready))continue;
            bool arrived=w.Step(dt,world.Cam,animation+i*.31f);
            if(!arrived && w.WaitingForGroup)w.actor.Activity="Пропускает группу";
            done &= arrived;
            if(i>=attended)readyToTeach &= arrived;
        }
        // The next students can study while the previous students walk back to the lift.
        if(phase==Phase.Filling && readyToTeach)
        {
            Change(Phase.Ready);
            return true;
        }
        if(!done)return false;
        switch(phase)
        {
            case Phase.Boarding:Change(Phase.Ascent);CampusSound.Play("elevator");break;
            case Phase.Leaving:WalkFromLift();break;
            case Phase.ToClass:Settle();return true;
        }
        return false;
    }
}
