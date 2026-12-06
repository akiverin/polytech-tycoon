using UnityEngine;

// A club member has one actor for the entire outing, including the walk home.
internal sealed class CampusProjectVisit
{
    enum Phase { Inside, Approach, Activity, Return }
    readonly CampusActor actor;
    readonly CampusFootpath campusPath, entrancePath, lap;
    readonly CampusVenue venue;
    readonly int slot, seed;
    readonly float pace, distanceToActivity;
    Phase phase;
    float distance, lapDistance, timeToLeave;
    int bookedWindow=-1;
    float earliestStart;
    internal bool Participating=>phase==Phase.Activity;
    internal bool Approaching=>phase==Phase.Approach;
    bool boarding, aboard, atSea, steppingOff, leftDoor;

    internal CampusProjectVisit(Transform parent,CampusVenue venue,int slot,int look,CampusFootpath entrance,CampusFootpath lap=null)
    {
        this.venue=venue;this.slot=slot;this.lap=lap;
        seed=(int)venue*11+slot;
        pace=1.48f+seed%5*.055f;
        campusPath=CampusCommute.LeisurePath(venue);
        entrancePath=entrance;
        distanceToActivity=campusPath.Length+entrance.Length;
        actor=CampusSprites.Student(parent,look,CampusCommute.Threshold,1.22f+(slot%3)*.07f);
        actor.Profile=8192+seed;
        actor.gameObject.SetActive(false);
    }

    bool FindWindow(float now,out int start,out int end)
    {
        int stagger=(seed*7+CampusClock.DayIndex*3)%14;
        start=482+stagger;
        foreach(int bell in AcademicState.TimetableStarts){
            end=bell;
            if(now>=start && now<end)return true;
            if(bell+AcademicState.TimetableLessonMinutes==AcademicState.GroupEndMinute(seed%3))break;
            start=bell+AcademicState.TimetableLessonMinutes+stagger%3;
        }
        start=AcademicState.GroupEndMinute(seed%3)+4+stagger;
        end=1305-stagger;
        return now>=start && now<end;
    }

    internal void Tick(bool enabled,Camera camera,float deltaTime)
    {
        float now=CampusCommute.Minute;
        float dt=Mathf.Min(deltaTime,.18f);
        if(phase==Phase.Inside){
            if(!enabled || !FindWindow(now,out int start,out int end))return;
            int window=CampusClock.DayIndex*1440+start;
            if(bookedWindow!=window){
                bookedWindow=window;
                // Stagger the door even if several clubs open during the same minute.
                earliestStart=now+.9f*(slot+1)+(int)venue*2.35f;
            }
            if(now<earliestStart)return;
            float trip=distanceToActivity*CampusClock.MinutesPerSecond/pace;
            float extraReturn=lap==null?0:lap.Length*.5f*CampusClock.MinutesPerSecond/pace;
            float latest=end-trip-extraReturn-2;
            if(now+trip+5>latest)return;
            timeToLeave=Mathf.Min(latest,now+trip+18+seed%7*3);
            earliestStart=float.PositiveInfinity;
            leftDoor=false;
            phase=Phase.Approach;
        }
        if(!leftDoor){
            if(!actor.gameObject.activeSelf && (!enabled || now>=timeToLeave || bookedWindow/1440!=CampusClock.DayIndex)){
                CampusEntranceFlow.Leave(actor);
                phase=Phase.Inside;
                return;
            }
            bool visible=CampusEntranceFlow.Cross(actor,false,dt,camera,out leftDoor);
            actor.gameObject.SetActive(visible);
            if(leftDoor)distance=CampusCommute.StairMetres;
            return;
        }
        if(!enabled || now>=timeToLeave || bookedWindow/1440!=CampusClock.DayIndex){
            if(phase==Phase.Activity && lap!=null && lapDistance>lap.Length*.5f)lapDistance-=lap.Length;
            phase=Phase.Return;
        }
        float step=pace*dt;
        if(phase==Phase.Activity){
            if(lap!=null){
                lapDistance=Mathf.Repeat(lapDistance+step*(venue==CampusVenue.Court?1f:.67f),lap.Length);
                Move(lap.At(lapDistance),camera,AtVenue(),dt);
            }else if(venue==CampusVenue.Fishing){
                actor.Activity=AtVenue();
                actor.SetSeated(false,0,Vector3.back);
            }else CampusCommute.Step(actor,actor.transform.position,AtVenue(),camera,false);
            return;
        }
        if(phase==Phase.Return && Mathf.Abs(lapDistance)>.0001f){
            lapDistance=Mathf.MoveTowards(lapDistance,0,step);
            Move(lap.At(Mathf.Repeat(lapDistance,lap.Length)),camera,"Возвращается в корпус",dt);
            return;
        }
        bool arriving=phase==Phase.Approach;
        if(!arriving && distance<=CampusCommute.StairMetres+.02f){
            bool visible=CampusEntranceFlow.Cross(actor,true,dt,camera,out bool inside);
            actor.gameObject.SetActive(visible);
            if(inside)phase=Phase.Inside;
            return;
        }
        float nextDistance=Mathf.MoveTowards(distance,arriving?distanceToActivity:CampusCommute.StairMetres,step);
        float lane=CampusPathTraffic.WalkerLane(arriving,slot);
        float merge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(CampusCommute.StairMetres,
            CampusCommute.StairMetres+1.65f,nextDistance));
        float taper=merge*Mathf.Clamp01((campusPath.Length-nextDistance)/1.8f);
        Vector3 doorway=CampusSite.EntryAcross*((arriving?1:-1)*CampusEntranceFlow.Lane*(1-merge));
        Vector3 feet=At(nextDistance,lane*taper)+doorway;
        float sectionEnd=nextDistance<=campusPath.Length?campusPath.Length:distanceToActivity;
        float ahead=arriving?Mathf.Min(sectionEnd,nextDistance+1.5f):
            Mathf.Max(sectionEnd==campusPath.Length?CampusCommute.StairMetres:campusPath.Length,nextDistance-1.5f);
        Vector3 previous=actor.transform.position;
        Move(feet,camera,arriving?OnTheWay():"Возвращается в корпус",dt,At(ahead));
        if((actor.transform.position-feet).sqrMagnitude<.0001f)distance=nextDistance;
        else{
            var direction=(At(nextDistance)-At(distance)).normalized;
            float forward=Vector3.Dot(actor.transform.position-previous,direction);
            distance=Mathf.MoveTowards(distance,nextDistance,Mathf.Max(0,forward));
        }
        if((actor.transform.position-feet).sqrMagnitude>.018f)return;
        if(arriving && distance>=distanceToActivity)phase=Phase.Activity;
    }

    Vector3 At(float metres,float lane=0)=>metres<=campusPath.Length?campusPath.At(metres,lane):
        entrancePath.At(metres-campusPath.Length);

    internal void VisitYacht(bool enabled,Camera camera,Transform hull,bool moored,float dt)
    {
        Vector3 seat=hull.TransformPoint(new Vector3(.13f,.365f,-.41f));
        Vector3 boardingPoint=entrancePath.At(entrancePath.Length);
        if(aboard){
            atSea|=!moored;
            if(moored && (atSea || !enabled || CampusCommute.Minute>=timeToLeave)){
                aboard=false;actor.OnFooting=true;steppingOff=true;
            }else{
                actor.transform.position=seat;
                actor.SetSeated(false,0,hull.forward);
                actor.Activity=moored?"Готовится выйти под парусом":"На прогулке с яхт-клубом";
                return;
            }
        }
        if(boarding && (!moored || !enabled || CampusCommute.Minute>=timeToLeave)){
            boarding=false;steppingOff=true;
        }
        if(steppingOff){
            Move(boardingPoint,camera,"Возвращается на причал",dt);
            if((actor.transform.position-boardingPoint).sqrMagnitude<.0001f){
                steppingOff=false;atSea=false;phase=Phase.Return;
            }
            return;
        }
        if(!boarding)Tick(enabled,camera,dt);
        if(!Participating || !moored || !enabled)return;
        boarding=true;
        Move(seat,camera,"Поднимается на яхту",dt);
        if((actor.transform.position-seat).sqrMagnitude<.0001f){
            boarding=false;aboard=true;
        }
    }

    void Move(Vector3 target,Camera camera,string caption,float dt,Vector3? lookAhead=null)
    {
        float step=pace*Mathf.Min(dt,.18f)*1.18f;
        Vector3 foot=CampusPedestrians.Advance(actor,actor.transform.position,target,step,CampusPedestrians.OutdoorGap,lookAhead??target,
            lookAhead.HasValue);
        CampusCommute.Step(actor,foot,caption,camera,true);
    }

    string OnTheWay()=>venue switch {
        CampusVenue.Court=>"Идёт на тренировку", CampusVenue.Fishing=>"Несёт снасти на причал",
        CampusVenue.Marina=>"Идёт на парусную прогулку", _=>"Идёт в парк после занятий"
    };
    string AtVenue()=>venue switch {
        CampusVenue.Court=>"Играет на спортплощадке", CampusVenue.Fishing=>"Рыбачит с берега",
        CampusVenue.Marina=>"Ждёт посадки у причала", _=>"Гуляет по аллее парка"
    };
}
