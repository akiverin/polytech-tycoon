using System.Collections.Generic;
using UnityEngine;

internal sealed partial class CohortJourney
{
    enum Phase { Entrance, Boarding, Ascent, ToClass, Leaving, Filling, Lunch, Ready }
    sealed class Walker
    {
        public CampusActor actor;
        public readonly List<Vector3> path = new List<Vector3>(10);
        public int next, finalPose;
        public float delay;
        public bool visible, carrying;
        public Vector3 seatFacing=Vector3.forward;
        public Vector3 Position => actor.transform.position;
        public void Route(Vector3 origin,float wait,bool show=true,int pose=4)
        {
            actor.transform.position=origin; visible=show;
            actor.gameObject.SetActive(show); path.Clear(); next=0; delay=wait; finalPose=pose;seatFacing=Vector3.forward;
        }
        public bool Step(float dt,Camera camera,float animation)
        {
            if(!visible)return true;
            if(delay>0){delay-=dt;actor.SetPose(4,(int)(animation*1.6f));return false;}
            Vector3 delta=Vector3.zero;
            float travel=dt*3.1f;
            while(next<path.Count)
            {
                var old=Position; var target=path[next];
                var remaining=target-old; float distance=remaining.magnitude;
                if(distance>travel)
                {
                    if(travel>0) delta=remaining;
                    actor.transform.position=Vector3.MoveTowards(old,target,travel);
                    break;
                }
                if(distance>.0001f)delta=remaining;
                actor.transform.position=target; travel-=distance; next++;
            }
            if(next>=path.Count)
            {
                if(finalPose<0){visible=false;actor.gameObject.SetActive(false);}
                else if(finalPose==5 || finalPose==6)actor.SetSeated(finalPose==6,(int)(animation*1.4f),seatFacing);
                else actor.SetPose(finalPose,(int)(animation*2f));
                return true;
            }
            float side=Vector3.Dot(camera.transform.right,delta),along=Vector3.Dot(camera.transform.forward,delta);
            int row=Mathf.Abs(side)>Mathf.Abs(along)?(side>=0?3:1):(along>=0?2:0);
            actor.SetPose(carrying?7:row,(int)(animation*8.2f),carrying && side<0);
            return false;
        }
    }

    const float Ground=.17f;
    readonly CampusWorld world;
    readonly Material material;
    readonly Transform root;
    readonly Walker[] students=new Walker[AcademicState.GroupSize];
    readonly FloorPlan plan;
    CampusRoom room;
    readonly CampusRoom[] lifts;
    readonly AcademicState state;
    int doorSide;
    readonly bool stem;
    readonly CohortLift[] cabs=new CohortLift[2];
    Phase phase;
    Vector3 focus;
    float elapsed, animation;
    int attended, seats;
    bool presented;
    public string RoomId => room.Key;
    public bool Settled => phase==Phase.Ready;
    public bool OnPlan(FloorPlan other) => other==plan;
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
                         RoomProgress progress,AcademicState state,bool firstArrival,bool follow,int scheduledGroup=-1)
    {
        this.world=world; this.material=material; this.plan=plan; this.room=room;
        this.state=state;group=scheduledGroup;this.attended=group<0?state.attended:0; seats=progress.Seats; presented=follow;
        lifts=System.Array.FindAll(plan.rooms,r=>r.kind=="lift");
        doorSide=CampusFloorMesh.DoorSide(room);
        stem=plan.building==2 && room.z < -4;
        root=new GameObject(GroupName+" · "+room.code).transform;
        for(int i=0;i<students.Length;i++)
            students[i]=new Walker{actor=CampusSprites.Student(root,group<0?i:group*8+(i+4*(state.timetableRound&1))%8,Vector3.zero,1.08f)};
        if(group>=0){Settle();return;}
        if((state.diningMask!=0 || state.legacyRestMask!=0) && BeginLunch(true))return;
        if(firstArrival)Entrance();
        else if(follow)WalkFromLift();
        else Settle();
    }

    void Change(Phase next){phase=next;elapsed=0;}
    void Shot(Vector3 target,float size,float yaw,float pitch)
    {
        focus=target;
        if(presented && group<0)world.Frame(target,size,yaw,pitch);
    }
    void Layers(int layer)
    {
        foreach(var student in students)student.actor.gameObject.layer=layer;
    }
    public void Show(bool value)
    {
        presented=value;
        root.gameObject.SetActive(value);
    }
    public void Dispose()
    {
        ReleaseCars();
        root.gameObject.SetActive(false);
        Object.Destroy(root.gameObject);
    }

    void ReleaseCars()
    {
        for(int i=0;i<cabs.Length;i++)if(cabs[i]!=null){cabs[i].Dispose();cabs[i]=null;}
    }

    void Entrance()
    {
        Change(Phase.Entrance); Layers(8);
        if(presented) world.ShowExterior(true);
        Shot(new Vector3(-1.5f,1.05f,-.2f),Mathf.Max(3.55f,4.4f/world.Cam.aspect),13,24);
        for(int i=0;i<students.Length;i++)
        {
            float lane=i%2==0?-.44f:.35f;
            var w=students[i]; w.actor.transform.localScale=Vector3.one*1.48f;
            int order=Mathf.Max(0,i-attended);
            w.Route(new Vector3(-2.2f+lane,.13f,-3.3f-(order/2)*.62f),order*.19f,i>=attended,-1);
            w.path.Add(new Vector3(-.72f+lane,.16f,-.1f));
            w.path.Add(new Vector3(-.72f+lane,.48f,.94f));
            w.path.Add(new Vector3(-.72f+lane,.54f,1.99f));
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
        if(presented)world.ShowExterior(false);
        for(int i=0;i<cabs.Length;i++){cabs[i]=new CohortLift(root,material,i);cabs[i].Pose(0,1);}
        Shot(CohortLift.Origin+new Vector3(-.5f,1.58f,0),Mathf.Max(2.8f,3.8f/world.Cam.aspect),5,14);
        CampusSound.Play("door");
        for(int i=0;i<students.Length;i++)
        {
            var w=students[i]; w.actor.transform.localScale=Vector3.one*1.04f;
            int order=Mathf.Max(0,i-attended);
            var place=CabPlace(order);
            w.Route(CohortLift.Origin+new Vector3(place.x-CohortLift.Origin.x,.08f,-2.20f-(order%4/2)*.60f),(order%4)*.26f,i>=attended);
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
        Shot(CohortLift.Origin+new Vector3(-.47f,1.5f+height*.86f,0),Mathf.Max(2.8f,3.8f/world.Cam.aspect),5,14);
    }

    Vector3 LiftDoor(int index)=>lifts[Mathf.Min(index/4,lifts.Length-1)].Local(0,Ground,.31f);
    Vector3 LiftHall(int index)=>new Vector3(LiftDoor(index).x,Ground,0);
    Vector3 AtDoor(float x,float distance,float y=Ground)
    {
        if(stem)return room.Local(doorSide*(room.width*.5f+distance),y,x);
        return room.Local(x,y,doorSide*(room.depth*.5f+distance));
    }
    Vector3 HallAtDoor=>stem?new Vector3(0,Ground,room.z):AtDoor(0,.63f);
    Vector3 Queue(int index)=>AtDoor((index+.55f)*.52f,.37f+(index%2)*.08f);
    Vector3 Seat(int i,float y)
    {
        var local=CampusFloorMesh.Seat(room,i);
        return room.Local(local.x,y,local.z);
    }
    Vector3 BehindChair(int i,bool atAisle)
    {
        var local=CampusFloorMesh.Seat(room,i);
        float lane=local.z-.22f*Mathf.Min(1,room.depth/3);
        return room.Local(atAisle?0:local.x,Ground,lane);
    }

    void ToDestination(Walker w,int i)
    {
        int position=i-attended;
        if(position<SeatCount)
        {
            w.path.Add(AtDoor(0,.13f)); w.path.Add(AtDoor(0,-.18f));
            if(stem)w.path.Add(room.Local(0,Ground,0));
            w.path.Add(BehindChair(position,true));w.path.Add(BehindChair(position,false));
            w.path.Add(Seat(position,Ground)); w.finalPose=5;
            w.seatFacing=room.Rotation*Vector3.forward;
        }
        else w.path.Add(Queue(position-SeatCount));
    }

    void WalkFromLift()
    {
        Change(Phase.ToClass); Layers(0);
        ReleaseCars();
        if(presented)world.ShowExterior(false);
        var bankCenter=(LiftDoor(0)+LiftDoor(7))*.5f;
        Shot(bankCenter+Vector3.up*.48f,Mathf.Max(3.1f,3.45f/world.Cam.aspect),0,49);
        for(int i=0;i<students.Length;i++)
        {
            var w=students[i];w.actor.transform.localScale=Vector3.one*1.08f;
            int order=Mathf.Max(0,i-attended);
            int nearBank=room.x<lifts[0].x || stem?0:1;
            float mergeWait=order/4==nearBank || students.Length-attended<=4 ? 0 : .58f;
            w.Route(LiftDoor(order),(order%4)*.24f+mergeWait,i>=attended);
            if(i<attended)continue;
            // Hide each sprite behind the lift threshold until their turn to step out.
            w.actor.gameObject.SetActive(i>=attended && order%4==0);
            w.path.Add(LiftHall(order));
            if(room.x<0||stem)w.path.Add(new Vector3(0,Ground,0));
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
                    0,position>=0,seated?5:4);
            if(seated)w.seatFacing=room.Rotation*Vector3.forward;
            w.Step(0,world.Cam,animation+i);
        }
    }
    public void Finish()
    {
        if(DiningActive){fastLunch=!fastLunch;return;}
        Settle();
        if(presented) { world.ShowExterior(false); ClassroomShot(); }
    }
    void ClassroomShot()
    {
        var center=Vector3.Lerp(room.Position,AtDoor(.6f,.37f),.30f)+Vector3.up*.45f;
        center+=new Vector3(world.Cam.aspect>1?-.82f:0,0,-.32f);
        Shot(center,Mathf.Max(3.65f,3.65f/world.Cam.aspect),0,51);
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
            w.path.Add(BehindChair(i-before,false));w.path.Add(BehindChair(i-before,true));
            if(stem)w.path.Add(room.Local(0,Ground,0));
            w.path.Add(AtDoor(0,-.13f));w.path.Add(HallAtDoor);
            if(room.x<0||stem)w.path.Add(new Vector3(0,Ground,0));
            w.path.Add(LiftHall(i));w.path.Add(LiftDoor(i));
        }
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
    public void ShowSightlines(Camera camera,CohortJourney second=null)
    {
        Vector3 towardCamera=-camera.transform.forward;
        for(int i=0;i<plan.rooms.Length && i<wallHeights.Length;i++){
            var r=plan.rooms[i];
            var inverse=Quaternion.Inverse(r.Rotation);
            var ray=inverse*towardCamera;
            bool blocked=false;
            if(Mathf.Abs(ray.z)>.02f){
                blocked=BlocksWall(r,inverse,ray) || second!=null && second.BlocksWall(r,inverse,ray);
            }
            if(wallHeights[i]==0)wallHeights[i]=1.7f;
            wallHeights[i]=Mathf.MoveTowards(wallHeights[i],blocked?.38f:1.7f,Time.unscaledDeltaTime*8);
        }
        Shader.SetGlobalFloatArray("_CampusWallHeights",wallHeights);
        Shader.SetGlobalInt("_CampusCutaways",1);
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

    public bool Tick(float dt)
    {
        animation+=dt; elapsed+=dt;
        if(DiningActive){TickLunch(Mathf.Min(dt*(fastLunch?3:1),.3f));return false;}
        string activity=phase==Phase.Ascent || phase==Phase.Boarding ? "Едет на лифте" : phase==Phase.Entrance ? "Идёт на первую пару" : "Идёт по коридору";
        foreach(var w in students)w.actor.Activity=phase==Phase.Ready && w.next>=w.path.Count ? (w.finalPose==5?"На занятии":"Ждёт у аудитории") : activity;
        if(phase==Phase.Ascent)
        {
            Ride();
            if(elapsed>=3.55f){CampusSound.Play("elevator");WalkFromLift();}
            return false;
        }
        bool done=true, readyToTeach=true;
        Vector3 groupCenter=Vector3.zero;int groupCount=0;
        for(int i=0;i<students.Length;i++)
        {
            var w=students[i];
            if(phase==Phase.ToClass && w.visible && w.delay<=0 && !w.actor.gameObject.activeSelf)
                w.actor.gameObject.SetActive(true);
            bool arrived=w.Step(dt,world.Cam,animation+i*.31f);
            done &= arrived;
            if(i>=attended)readyToTeach &= arrived;
            if(w.visible && w.actor.gameObject.activeSelf){groupCenter+=w.Position;groupCount++;}
        }
        if(phase==Phase.ToClass && presented && groupCount>0)
        {
            var target=groupCenter/groupCount+Vector3.up*.5f;
            Shot(Vector3.Lerp(focus,target,1-Mathf.Exp(-dt*5)),Mathf.Max(3.5f,3.8f/world.Cam.aspect),0,48);
        }
        // The next students can study while the previous students walk back to the lift.
        if(phase==Phase.Filling && readyToTeach)
        {
            Change(Phase.Ready);
            if(presented)ClassroomShot();
            return true;
        }
        if(!done)return false;
        switch(phase)
        {
            case Phase.Entrance:Board();break;
            case Phase.Boarding:Change(Phase.Ascent);CampusSound.Play("elevator");break;
            case Phase.Leaving:WalkFromLift();break;
            case Phase.ToClass:Finish();return true;
        }
        return false;
    }
}
