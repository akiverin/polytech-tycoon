using UnityEngine;

// All passengers use the same two platforms, doors and crossing as the street simulation.
internal sealed class CampusCommute : MonoBehaviour
{
    const int EveningWalk=1182, MorningHandoff=525;
    const float BoardMinutes=2.05f, PlatformPace=1.35f, Stagger=.72f;
    internal static readonly Vector3 Entrance=new Vector3(-.72f,.24f,.24f);
    static readonly Vector3 Promenade=new Vector3(-.72f,.14f,-5.22f);
    static readonly Vector3 WestGate=new Vector3(-12.2f,.14f,-4.24f);
    static readonly Vector3 Threshold=new Vector3(-.72f,.51f,1.93f);
    CampusWorld world;
    AcademicState state;
    CampusActor[] students;
    internal static float Minute=>(float)(CampusClock.CampusMinutes%1440);
    internal static bool StudentsOnCampus=>Minute>=MorningHandoff && Minute<EveningWalk;

    internal void Init(CampusWorld view,AcademicState game)
    {
        world=view;state=game;
        students=new CampusActor[16];
        for(int i=0;i<students.Length;i++){
            students[i]=CampusSprites.Student(transform,i,Threshold,1.45f+(i%3)*.035f);
            students[i].Profile=i;
            students[i].gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if(students==null)return;
        float minute=Minute;
        int size=Mathf.Clamp(state.StudyGroups,1,2)*8;
        for(int i=0;i<students.Length;i++){
            var rider=students[i];
            bool visible=false;
            if(i<size && Sample(i/4,i%4,out var spot,out string activity,out bool waits,out bool onboard)){
                visible=!onboard;
                Step(rider,spot,activity,world.Cam,!waits);
                FitDoorway(rider,spot.y);
            }
            if(rider.gameObject.activeSelf!=visible)rider.gameObject.SetActive(visible);
        }
        for(int i=0;i<size;i++)LogPassenger(i,i/4,i%4,minute);
        foreach(var faculty in state.staff)
            if(faculty.faculty<8)LogPassenger(16+faculty.faculty,2+faculty.faculty%2,EmployeeQueue(CampusJob.Faculty,faculty.faculty/2),minute);
        for(int i=0;i<(state.cleaners?.Count??0);i++)LogPassenger(24+i,1+i%3,EmployeeQueue(CampusJob.Cleaner,3+i%2),minute);
    }

    void LogPassenger(int id,int cohort,int sequence,float minute)
    {
        if(minute<555 && minute>=new WalkToStop(true,cohort,sequence).doorTime+BoardMinutes)
            state.CreditTransit(1<<id,true);
        if(minute>=EveningWalk && minute<1290 && minute>=new WalkToStop(false,cohort,sequence).doorTime+BoardMinutes)
            state.CreditTransit(1<<id,false);
    }

    static int EmployeeQueue(CampusJob job,int sequence)=>sequence+(job==CampusJob.Cleaner?1:3);

    // Staff use the very same walkers that appear in the rectorate and on the teaching floors.
    internal static bool Staff(CampusActor actor,int cohort,int person,Camera cam,out bool aboard)
    {
        if(!Sample(cohort,EmployeeQueue(actor.Job,person),out var spot,out string detail,out bool waiting,out aboard))return false;
        actor.Building=actor.Floor=0;
        actor.gameObject.layer=8;
        if(aboard)spot=CampusTraffic.StopPoint(Minute<MorningHandoff,cohort);
        if(actor.Job==CampusJob.Cleaner){actor.transform.position=spot;actor.Activity=detail;}
        else Step(actor,spot,detail,cam,!waiting && !aboard);
        FitDoorway(actor,spot.y);
        return true;
    }

    static void FitDoorway(CampusActor actor,float feet)
    {
        // A little ducking under the door frame keeps heads below the vehicle roof.
        float standing=actor.Job==CampusJob.Student?1.45f+(actor.Look%3)*.035f:1.52f;
        if(feet>.23f && (actor.Activity.StartsWith("Садится") || actor.Activity.StartsWith("Выходит")))
            standing=Mathf.Lerp(standing,.97f,Mathf.InverseLerp(.23f,.48f,feet));
        actor.transform.localScale=Vector3.one*standing;
    }

    internal static void Step(CampusActor actor,Vector3 position,string detail,Camera camera,bool walking)
    {
        Vector3 movement=position-actor.transform.position;
        actor.transform.position=position;actor.Activity=detail;
        if(!walking){actor.SetPose(4,(int)(Time.time*1.65f));return;}
        float x=Vector3.Dot(camera.transform.right,movement),z=Vector3.Dot(camera.transform.forward,movement);
        actor.SetPose(Mathf.Abs(x)>Mathf.Abs(z)?x>0?3:1:z>0?2:0,(int)(Time.time*7.9f)+actor.Look);
    }

    readonly struct WalkToStop
    {
        internal readonly Vector3 curb, island, sidewalk, approach;
        internal readonly float leave, reachCrossing, enterCrossing, exitCrossing, platform, doorTime;

        internal WalkToStop(bool morning,int cohort,int person)
        {
            float shift=Mathf.Clamp(person,0,6)*Stagger;
            curb=CampusTraffic.StopPoint(morning,cohort);
            island=CampusTraffic.CrossingPoint(morning,cohort);
            sidewalk=CampusTraffic.PathPoint(CampusTraffic.Crosswalk);
            approach=CampusTraffic.WalkPoint(morning,cohort);
            float across=Vector3.Distance(island,sidewalk);
            float crossingMinutes=across/PlatformPace;
            float approachMinutes=Vector3.Distance(curb,island)/PlatformPace;
            float arrival=CampusTraffic.RideStart(morning,cohort);
            // After leaving the university, allow the full street to clear before boarding.
            leave=morning?arrival+1.42f+shift:EveningWalk+shift*.7f;
            reachCrossing=morning?leave+BoardMinutes+approachMinutes:1198.4f+shift*.7f;
            enterCrossing=across<1?reachCrossing:CampusTraffic.PedestrianRelease(reachCrossing,crossingMinutes);
            exitCrossing=enterCrossing+crossingMinutes;
            platform=morning?leave+BoardMinutes:exitCrossing+approachMinutes;
            doorTime=morning?leave:Mathf.Max(arrival+1.65f+shift,platform+.28f+shift*.26f);
        }
    }

    static bool Sample(int cohort,int person,out Vector3 sample,out string activity,out bool waiting,out bool aboard)
    {
        cohort%=4;
        float now=Minute;
        bool morning=now<MorningHandoff;
        sample=Entrance;activity="На кампусе";waiting=false;aboard=false;
        if(!morning && now<EveningWalk)return false;

        var walk=new WalkToStop(morning,cohort,person);
        CampusTraffic.TryRide(morning,cohort,out var door,out var openness);
        Vector3 inside=CampusTraffic.InteriorPoint(morning,cohort);
        Vector3 lineOffset=new Vector3(0,0,(person%5-2)*.24f);
        string vehicleName=(cohort%2==0)?"автобус":"трамвай";
        if(morning){
            if(now<walk.doorTime){
                aboard=true;sample=CampusTraffic.CarriedPoint(true,cohort,person);activity="Едет в университет";
            }else if(now<walk.platform && openness>.02f){
                sample=ThroughDoor((now-walk.doorTime)/BoardMinutes,inside,door,walk.curb);
                activity="Выходит на остановке";
            }else if(now<walk.reachCrossing){
                sample=Between(now,walk.platform,walk.reachCrossing,walk.curb,walk.island+lineOffset);
                activity="Идёт к переходу";
            }else if(now<walk.enterCrossing){
                sample=walk.island+lineOffset;waiting=true;activity="Ждёт зелёного сигнала";
            }else if(now<walk.exitCrossing){
                sample=Between(now,walk.enterCrossing,walk.exitCrossing,walk.island+lineOffset,walk.sidewalk+lineOffset);
                activity="Переходит улицу";
            }else{
                float t=Mathf.InverseLerp(walk.exitCrossing,MorningHandoff-2.2f+(person%5)*.49f,now);
                sample=Route(t,walk.sidewalk+lineOffset,walk.approach,WestGate,Promenade,Entrance,Threshold);
                sample.x+=Mathf.Sin(t*Mathf.PI)*(person%5-2)*.21f;
                activity="Идёт с остановки в университет";
            }
            return true;
        }

        if(now<walk.reachCrossing){
            float t=Mathf.InverseLerp(walk.leave,walk.reachCrossing,now);
            sample=Route(t,Threshold,Entrance,Promenade,WestGate,walk.approach,walk.sidewalk+lineOffset);
            sample.x+=Mathf.Sin(t*Mathf.PI)*(person%5-2)*.21f;
            waiting=now<walk.leave;activity="Идёт к остановке";
        }else if(now<walk.enterCrossing){
            sample=walk.sidewalk+lineOffset;waiting=true;activity="Ждёт зелёного сигнала";
        }else if(now<walk.exitCrossing){
            sample=Between(now,walk.enterCrossing,walk.exitCrossing,walk.sidewalk+lineOffset,walk.island+lineOffset);
            activity="Переходит улицу";
        }else if(now<walk.platform){
            sample=Between(now,walk.exitCrossing,walk.platform,walk.island+lineOffset,walk.curb+lineOffset);
            activity="Идёт на платформу";
        }else if(now<walk.doorTime){
            sample=walk.curb+lineOffset;waiting=true;activity="Ждёт на остановке";
        }else if(now<walk.doorTime+BoardMinutes && openness>.02f){
            sample=ThroughDoor((now-walk.doorTime)/BoardMinutes,walk.curb+lineOffset,door,inside);
            activity="Садится в "+vehicleName;
        }else{
            aboard=true;sample=CampusTraffic.CarriedPoint(false,cohort,person);activity="Уезжает из университета";
        }
        return true;
    }

    static Vector3 Between(float now,float start,float end,Vector3 from,Vector3 to)
        =>Vector3.Lerp(from,to,Mathf.InverseLerp(start,end,now));

    static Vector3 ThroughDoor(float t,Vector3 start,Vector3 sill,Vector3 end)
    {
        const float sillAt=.57f;
        return t<sillAt?Vector3.Lerp(start,sill,t/sillAt):Vector3.Lerp(sill,end,(t-sillAt)/(1-sillAt));
    }

    static Vector3 Route(float progress,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 e,Vector3 f)
    {
        float ab=Vector3.Distance(a,b),bc=Vector3.Distance(b,c),cd=Vector3.Distance(c,d),de=Vector3.Distance(d,e);
        float ef=Vector3.Distance(e,f),left=progress*(ab+bc+cd+de+ef);
        if(left<=ab)return Vector3.MoveTowards(a,b,left);left-=ab;
        if(left<=bc)return Vector3.MoveTowards(b,c,left);left-=bc;
        if(left<=cd)return Vector3.MoveTowards(c,d,left);left-=cd;
        if(left<=de)return Vector3.MoveTowards(d,e,left);left-=de;
        return Vector3.MoveTowards(e,f,left);
    }
}
