using UnityEngine;

public sealed class CampusClock : MonoBehaviour
{
    const double SecondsPerDay=360;
    const string SaveKey="polytech.clock.seconds";
    static double calendar;
    public static float Hour => (float)((calendar%SecondsPerDay)*24/SecondsPerDay);
    public static int DayIndex => 1+(int)(calendar/SecondsPerDay);
    public static string TimeLabel {get;private set;}
    public static float Sunlight {get;private set;}
    public static Vector2 GroundShadow {get;private set;}
    double start,previous,nextSave;
    int previousMinute=-1;
    CampusWorld world;
    void Awake()
    {
        world=GetComponent<CampusWorld>();
        start=PlayerPrefs.GetFloat(SaveKey,135f);
        previous=Time.realtimeSinceStartupAsDouble;
        Advance();
    }
    void Update()=>Advance();
    void Advance()
    {
        double now=Time.realtimeSinceStartupAsDouble;
        calendar=start+now-previous;
        float angle=(Hour-6)*Mathf.PI/12;
        float elev=Mathf.Sin(angle);
        Sunlight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.18f,.42f,elev));
        float amber=Sunlight*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.75f,elev)));
        Color tint=Color.Lerp(new Color(.37f,.49f,.69f),Color.white,Sunlight);
        tint=Color.Lerp(tint,new Color(1.13f,.84f,.67f),amber*.73f);
        Shader.SetGlobalVector("_CampusTint",new Vector4(tint.r,tint.g,tint.b,1));
        Shader.SetGlobalFloat("_CampusNight",1-Sunlight);
        GroundShadow=new Vector2(Mathf.Cos(angle)*(.43f+.54f*(1-Mathf.Max(0,elev))),-.28f-.12f*Mathf.Sin(angle));
        if(world && world.Cam){
            bool outside=(world.Cam.cullingMask & (1<<8))!=0;
            world.Cam.backgroundColor=outside?Color.Lerp(new Color32(43,63,80,255),new Color32(175,186,148,255),Sunlight):
                Color.Lerp(new Color32(112,119,124,255),new Color32(216,210,191,255),Sunlight*.65f+.35f);
        }
        int minute=(int)(Hour*60)%1440;
        if(minute!=previousMinute){
            previousMinute=minute;TimeLabel=(minute/60).ToString("00")+":"+(minute%60).ToString("00");
        }
        if(now>nextSave){nextSave=now+10;Store();}
    }
    void OnApplicationPause(bool paused){if(paused)Store();}
    void OnApplicationQuit()=>Store();
    static void Store(){PlayerPrefs.SetFloat(SaveKey,(float)calendar);PlayerPrefs.Save();}

    CampusFloors floors;
    void OnGUI()
    {
        if(!floors)floors=GetComponent<CampusFloors>();
        if(!floors || floors.RankingVisible || CampusOptions.Blocked || CampusStudentCards.Opened)return;
        float s=CampusOptions.InterfaceScale;var m=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        Draw(Screen.width/s,floors.InTransit);GUI.matrix=m;
    }

    public static void Draw(float width,bool cinematic)
    {
        bool day=Sunlight>.5f;
        Rect r=new Rect(width-153,cinematic && width<570?91:57,142,26);
        CampusUI.Fill(r,CampusUI.Ink,7);
        float x=r.x+13,y=r.y+13;
        var gold=CampusUI.Gold;
        CampusUI.Fill(new Rect(x-4,y-4,9,9),gold,2);
        if(day){
            CampusUI.Fill(new Rect(x-1,y-8,2,3),gold,0);CampusUI.Fill(new Rect(x-1,y+6,2,3),gold,0);
            CampusUI.Fill(new Rect(x-8,y-1,3,2),gold,0);CampusUI.Fill(new Rect(x+6,y-1,3,2),gold,0);
        }else CampusUI.Fill(new Rect(x,y-6,7,8),CampusUI.Ink,3);
        CampusUI.Label(new Rect(r.x+25,r.y,57,26),TimeLabel,15,CampusUI.Cream,true);
        CampusUI.Label(new Rect(r.x+79,r.y,56,26),"День "+DayIndex,12,CampusUI.Soft,false,TextAnchor.MiddleRight);
    }
}
