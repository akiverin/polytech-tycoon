using UnityEngine;

// All passengers use the same two platforms, doors and crossing as the street simulation.
internal sealed class CampusCommute : MonoBehaviour
{
    const int EveningWalk=1182, MorningHandoff=525;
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
        int size=state.timetableEnabled?16:8;
        for(int i=0;i<students.Length;i++){
            var rider=students[i];
            bool visible=false;
            if(i<size && Sample(i/4,i%4,out var spot,out string activity,out bool waits,out bool onboard)){
                visible=!onboard;
                Step(rider,spot,activity,world.Cam,!waits);
            }
            if(rider.gameObject.activeSelf!=visible)rider.gameObject.SetActive(visible);
        }
        for(int i=0;i<size;i++)LogPassenger(i,i/4,i%4,minute);
        foreach(var faculty in state.staff)LogPassenger(16+faculty.faculty,2+faculty.faculty%2,faculty.faculty/2,minute);
        for(int i=0;i<(state.cleaners?.Count??0);i++)LogPassenger(24+i,1+i%3,3+i%2,minute);
    }

    void LogPassenger(int id,int cohort,int sequence,float minute)
    {
        if(minute>=CampusTraffic.RideStart(true,cohort)+3+sequence*1.12f && minute<555)
            state.CreditTransit(1<<id,true);
        if(minute>=CampusTraffic.RideStart(false,cohort)+4+sequence*1.12f && minute<1290)
            state.CreditTransit(1<<id,false);
    }

    // Staff use the very same walkers that appear in the rectorate and on the teaching floors.
    internal static bool Staff(CampusActor actor,int cohort,int person,Camera cam,out bool aboard)
    {
        if(!Sample(cohort,person,out var spot,out string detail,out bool waiting,out aboard))return false;
        actor.Building=actor.Floor=0;
        actor.gameObject.layer=8;
        if(actor.Job==CampusJob.Cleaner){actor.transform.position=spot;actor.Activity=detail;}
        else Step(actor,spot,detail,cam,!waiting && !aboard);
        actor.transform.localScale=Vector3.one*1.52f;
        return true;
    }

    internal static void Step(CampusActor actor,Vector3 position,string detail,Camera camera,bool walking)
    {
        Vector3 movement=position-actor.transform.position;
        actor.transform.position=position;actor.Activity=detail;
        if(!walking){actor.SetPose(4,(int)(Time.time*1.65f));return;}
        float x=Vector3.Dot(camera.transform.right,movement),z=Vector3.Dot(camera.transform.forward,movement);
        actor.SetPose(Mathf.Abs(x)>Mathf.Abs(z)?x>0?3:1:z>0?2:0,(int)(Time.time*7.9f)+actor.Look);
    }

    static bool Sample(int cohort,int person,out Vector3 sample,out string activity,out bool waiting,out bool aboard)
    {
        cohort%=4;
        float now=Minute,step=Mathf.Max(0,person)*1.12f;
        bool morning=now<MorningHandoff;
        float stop=CampusTraffic.RideStart(morning,cohort);
        sample=Entrance;activity="На кампусе";waiting=false;aboard=false;
        if(!morning && now<EveningWalk)return false;
        Vector3 curb=CampusTraffic.StopPoint(morning,cohort);
        Vector3 cross=CampusTraffic.CrossingPoint(morning,cohort);
        Vector3 path=CampusTraffic.PathPoint(CampusTraffic.Crosswalk);
        Vector3 approach=CampusTraffic.WalkPoint(morning,cohort);
        bool doorOpen=CampusTraffic.TryRide(morning,cohort,out var door,out var open) && open>.03f;
        string vehicleName=(cohort%2==0)?"автобус":"трамвай";
        float leave=stop+1.35f+step;
        if(morning){
            aboard=now<leave || !doorOpen && now<stop+2f;
            if(aboard){sample=curb;activity="Едет в университет";return true;}
            if(now<leave+1.15f){
                sample=Vector3.Lerp(door,curb,(now-leave)/1.15f);
                activity="Выходит на остановке";return true;
            }
            float t=Mathf.InverseLerp(leave+1.15f,MorningHandoff-2.7f+step*.48f,now);
            sample=Route(t,curb,cross,path,approach,WestGate,Promenade,Entrance,Threshold);
            sample.x+=Mathf.Sin(t*Mathf.PI)*(person-1.5f)*.23f;
            activity="Идёт с остановки в университет";
            return true;
        }
        float start=EveningWalk+step;
        float queued=stop-1.6f;
        if(now<queued){
            float t=Mathf.InverseLerp(start,queued,now);
            sample=Route(t,Threshold,Entrance,Promenade,WestGate,approach,path,cross,curb);
            sample.x+=Mathf.Sin(t*Mathf.PI)*(person-1.5f)*.23f;
            waiting=now<start;
            activity="Идёт к остановке";return true;
        }
        float board=stop+2.25f+step;
        if(now>=board+1.25f || !doorOpen && now>stop+10){
            aboard=true;sample=curb;activity="Уезжает из университета";return true;
        }
        waiting=now<board || !doorOpen;
        sample=waiting?curb+new Vector3(0,0,(person-1.5f)*.39f):Vector3.Lerp(curb,door,(now-board)/1.25f);
        activity=waiting?"Ждёт на остановке":"Садится в "+vehicleName;
        return true;
    }

    static Vector3 Route(float progress,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 e,Vector3 f,Vector3 g,Vector3 h)
    {
        float ab=Vector3.Distance(a,b),bc=Vector3.Distance(b,c),cd=Vector3.Distance(c,d),de=Vector3.Distance(d,e);
        float ef=Vector3.Distance(e,f),fg=Vector3.Distance(f,g),gh=Vector3.Distance(g,h);
        float left=progress*(ab+bc+cd+de+ef+fg+gh);
        if(left<=ab)return Vector3.MoveTowards(a,b,left);left-=ab;
        if(left<=bc)return Vector3.MoveTowards(b,c,left);left-=bc;
        if(left<=cd)return Vector3.MoveTowards(c,d,left);left-=cd;
        if(left<=de)return Vector3.MoveTowards(d,e,left);left-=de;
        if(left<=ef)return Vector3.MoveTowards(e,f,left);left-=ef;
        if(left<=fg)return Vector3.MoveTowards(f,g,left);left-=fg;
        return Vector3.MoveTowards(g,h,left);
    }
}
