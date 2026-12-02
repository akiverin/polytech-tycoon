using UnityEngine;

public sealed class CampusClock : MonoBehaviour
{
    const double SecondsPerDay=600;
    const string SaveKey="polytech.clock.tenMinuteDay";
    const int Opening=8, Closing=22;
    const double SecondsPerHour=SecondsPerDay/(Closing-Opening);
    static double calendar;
    internal static double OpenSeconds=>calendar;
    static bool initialized;
    public static float Hour => Opening+(float)((calendar%SecondsPerDay)/SecondsPerHour);
    public static double CampusMinutes => (DayIndex-1)*1440d+Opening*60+(calendar%SecondsPerDay)*60/SecondsPerHour;
    public static int DayIndex => 1+(int)(calendar/SecondsPerDay);
    static readonly int[] forecast={0,1,2,1,0,0,1,2};
    static int SkyAt(double seconds)
    {
        long day=(long)(seconds/SecondsPerDay);
        int period=(int)((seconds%SecondsPerDay)/(4*SecondsPerHour));
        return forecast[(int)((day*4+period)%forecast.Length)];
    }
    static int Sky=>SkyAt(calendar);
    internal static bool RainAt(double seconds)=>SkyAt(seconds)==2;
    public static bool Raining=>Sky==2;
    public static string Weather=>Raining?"Дождь":Sky==1?"Облачно":"Ясно";
    public static string TimeLabel {get;private set;}
    public static float Sunlight {get;private set;}
    public static Vector2 GroundShadow {get;private set;}
    double previous,nextSave;
    internal const int TripleSpeedLevel=11;
    const string SpeedKey="polytech.clock.speed";
    static int speed=1;
    int previousMinute=-1, settledDay;
    float dawnUntil;
    bool restoringNight,speedValidated;
    CampusWorld world;
    void Awake()
    {
        world=GetComponent<CampusWorld>();
        speed=Mathf.Clamp(PlayerPrefs.GetInt(SpeedKey,1),1,3);
        Time.timeScale=speed;
        if(PlayerPrefs.HasKey(SaveKey))calendar=PlayerPrefs.GetFloat(SaveKey);
        else if(PlayerPrefs.HasKey("polytech.clock.openSeconds"))calendar=PlayerPrefs.GetFloat("polytech.clock.openSeconds")*600d/360d;
        else{
            double old=PlayerPrefs.GetFloat("polytech.clock.seconds",120f);
            int days=(int)(old/360);double hour=old%360/15;
            if(hour>=Closing){days++;hour=Opening;restoringNight=true;}
            else if(hour<Opening){hour=Opening;restoringNight=true;}
            calendar=days*SecondsPerDay+(hour-Opening)*SecondsPerHour;
        }
        previous=Time.realtimeSinceStartupAsDouble;
        initialized=true;Advance();
    }
    void Update()=>Advance();
    void Advance()
    {
        double now=Time.realtimeSinceStartupAsDouble;
        calendar+=(now-previous)*speed;
        previous=now;
        if(!floors)floors=GetComponent<CampusFloors>();
        if(floors && !speedValidated){
            speedValidated=true;
            if(speed==3 && floors.UniversityLevel<TripleSpeedLevel)ChangeSpeed(2);
        }
        if(floors && settledDay!=DayIndex){
            if(settledDay>0 || restoringNight)dawnUntil=Time.unscaledTime+5;
            settledDay=DayIndex;floors.GameState.AdvanceFinancialDay(settledDay);
            restoringNight=false;Store();
        }
        PaintLight();
        int minute=(int)(Hour*60)%1440;
        if(minute!=previousMinute){
            previousMinute=minute;TimeLabel=(minute/60).ToString("00")+":"+(minute%60).ToString("00");
        }
        if(now>nextSave){nextSave=now+10;Store();}
    }

    static float Ramp(float from,float to,float hour)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,hour));

    void PaintLight()
    {
        float hour=Hour;
        float dawn=Ramp(Opening,9.7f,hour);
        float duskProgress=Mathf.InverseLerp(16,19.05f,hour);
        float dusk=Mathf.Lerp(duskProgress,Mathf.SmoothStep(0,1,duskProgress),.45f);
        Sunlight=Mathf.Lerp(.30f,1,dawn)*(1-dusk);

        float sunrise=(1-Ramp(8.35f,10.05f,hour))*(.69f+.31f*Ramp(8,8.35f,hour));
        float sunset=Ramp(16,16.95f,hour)*(1-Ramp(17.23f,18.79f,hour));
        float blueHour=Ramp(17.82f,18.96f,hour)*(1-Ramp(19.14f,21.5f,hour));
        var weather=LightWeather();
        float cloud=weather.x,wet=weather.y;
        float gold=Mathf.Max(sunrise*.85f,sunset)*(1-cloud*.55f);
        float lamps=Mathf.Max(1-Ramp(8.03f,8.80f,hour),Ramp(16.55f,18.38f,hour));
        float windowLight=Ramp(16.86f,18.84f,hour);
        float closing=Mathf.InverseLerp(20.3f,Closing,hour);

        Color warmSky=Color.Lerp(new Color(1.23f,.97f,.81f),new Color(1.31f,.945f,.65f),
            sunset/(sunrise+sunset+.01f));
        Color daylight=Color.Lerp(new Color(1.07f,1.035f,.94f),warmSky,gold);
        daylight=Color.Lerp(daylight,new Color(.89f,.966f,1.07f),cloud*.45f);
        Color night=Color.Lerp(new Color(.35f,.48f,.73f),new Color(.44f,.56f,.85f),blueHour);
        night=Color.Lerp(night,new Color(.57f,.55f,.79f),sunrise*.62f);
        night=Color.Lerp(night,new Color(.72f,.52f,.61f),sunset*(.64f-cloud*.27f));
        Color tint=Color.Lerp(night,daylight,Sunlight);
        Color incoming=Color.Lerp(new Color(1,.96f,.80f),
            Color.Lerp(new Color(1,.58f,.39f),new Color(1,.65f,.24f),sunset),gold*.88f);
        incoming=Color.Lerp(incoming,new Color(.55f,.78f,1),cloud*(.76f-.45f*gold));
        float beam=Sunlight*(1-cloud*.66f);
        Shader.SetGlobalVector("_CampusTint",new Vector4(tint.r,tint.g,tint.b,1));
        Shader.SetGlobalVector("_CampusAtmosphere",new Vector4(gold,windowLight,wet,blueHour));
        Shader.SetGlobalVector("_CampusLights",new Vector4(lamps,closing,beam,0));
        Shader.SetGlobalColor("_CampusSunColor",incoming);
        Shader.SetGlobalFloat("_CampusNight",1-Sunlight);

        float sunAzimuth=Mathf.InverseLerp(8,18.3f,hour);
        float shadowLength=.71f+Mathf.Max(sunrise*.7f,sunset*.92f);
        GroundShadow=new Vector2(Mathf.Lerp(-1,1,sunAzimuth)*shadowLength,.32f+gold*.49f);
        ShadowStrength=Sunlight*(1-cloud*.58f);
        if(world && world.Cam){
            bool outside=(world.Cam.cullingMask & (1<<8))!=0;
            Color sky=Color.Lerp(new Color32(39,51,86,255),new Color32(175,184,143,255),Sunlight);
            sky=Color.Lerp(sky,new Color32(151,133,141,255),sunrise*.31f);
            sky=Color.Lerp(sky,new Color32(193,149,116,255),sunset*.39f);
            world.Cam.backgroundColor=outside?sky:
                Color.Lerp(new Color32(118,126,150,255),new Color32(216,210,191,255),Sunlight*.65f+.35f);
        }
    }

    static Vector2 LightWeather()
    {
        const double period=4*SecondsPerHour;
        const double blendTime=.42*SecondsPerHour;
        double withinDay=calendar%SecondsPerDay;
        int previous=withinDay<period?Sky:SkyAt(calendar-withinDay%period-1);
        static Vector2 Tone(int sky)=>sky==0?Vector2.zero:sky==1?new(.42f,0):new(.80f,1);
        float blend=Mathf.SmoothStep(0,1,(float)(withinDay%period/blendTime));
        return Vector2.Lerp(Tone(previous),Tone(Sky),blend);
    }

    internal static float ShadowStrength {get;private set;}
    void OnApplicationPause(bool paused){if(paused)Store();}
    void OnApplicationQuit()=>Store();
    // Keep an academic transaction and its bell on the same saved clock.
    internal static void WriteTime(){if(initialized)PlayerPrefs.SetFloat(SaveKey,(float)calendar);}
    static void Store(){WriteTime();CampusPreferences.Save();}

    CampusFloors floors;
    void OnGUI()
    {
        if(!floors)floors=GetComponent<CampusFloors>();
        if(!floors || CampusOptions.Blocked || CampusStudentCards.Opened)return;
        float s=CampusOptions.InterfaceScale;var m=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float width=Screen.width/s;
        if(Raining && !floors.IsInside && Event.current.type==EventType.Repaint){
            var depth=GUI.depth;GUI.depth=200;var height=Screen.height/s;
            for(int i=0;i<55;i++){
                float y=Mathf.Repeat(i*53.7f+Time.unscaledTime*(180+i%5*11),height);
                float x=Mathf.Repeat(i*79.3f+y*.13f,width);
                GUI.DrawTexture(new Rect(x,y,1,5),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.72f,.87f,.95f,.48f),0,0);
            }
            GUI.depth=depth;
        }
        if(!floors.RankingVisible && !CampusServices.Blocked && !CampusTasks.Blocked && !CampusMarina.Opened && !CampusProjects.Blocked && !CampusTransitPanel.Blocked)
            Draw(width,floors.UniversityLevel>=TripleSpeedLevel);
        if(dawnUntil>Time.unscaledTime){
            int depth=GUI.depth;GUI.depth=-85;
            float bw=Mathf.Min(width-24,302);var r=new Rect((width-bw)/2,101,bw,52);
            CampusUI.Fill(r,CampusUI.Ink,10);CampusUI.Fill(new Rect(r.x+1,r.y+11,4,30),CampusUI.Gold,2);
            CampusUI.Label(new Rect(r.x+13,r.y+3,bw-25,24),"Новый учебный день  ·  "+DayIndex,18,CampusUI.Cream,true);
            CampusUI.Label(new Rect(r.x+13,r.y+28,bw-22,17),"08:00   Кампус открыт после ночи",12,CampusUI.Gold);
            GUI.depth=depth;
        }
        GUI.matrix=m;
    }

    static Rect ClockRect(float width)=>new Rect(width-200,57,189,28);
    public static bool Over(Vector2 screen)
    {
        float s=CampusOptions.InterfaceScale;
        return ClockRect(Screen.width/s).Contains(new Vector2(screen.x/s,(Screen.height-screen.y)/s));
    }

    static void ChangeSpeed(int value)
    {
        speed=value;Time.timeScale=value;
        PlayerPrefs.SetInt(SpeedKey,value);Store();
    }

    static void Draw(float width,bool triple)
    {
        bool day=Sunlight>.30f;
        Rect r=ClockRect(width);
        CampusPalette.Tile(r,CampusPalette.Navy);
        float x=r.x+13,y=r.y+13;
        var gold=CampusUI.Gold;
        CampusUI.Fill(new Rect(x-4,y-4,9,9),gold,2);
        if(Sky>0){
            Color cloud=Raining?new Color32(169,186,228,255):new Color32(222,232,245,255);
            CampusUI.Fill(new Rect(x-7,y-3,14,5),cloud,0);CampusUI.Fill(new Rect(x-3,y-6,7,5),cloud,0);
            if(Raining){CampusUI.Fill(new Rect(x-4,y+3,2,4),CampusPalette.Mint,0);CampusUI.Fill(new Rect(x+3,y+3,2,4),CampusPalette.Mint,0);}
        }else if(day){
            CampusUI.Fill(new Rect(x-1,y-8,2,3),gold,0);CampusUI.Fill(new Rect(x-1,y+6,2,3),gold,0);
            CampusUI.Fill(new Rect(x-8,y-1,3,2),gold,0);CampusUI.Fill(new Rect(x+6,y-1,3,2),gold,0);
        }else CampusUI.Fill(new Rect(x,y-6,7,8),CampusUI.Ink,3);
        CampusUI.Label(new Rect(r.x+25,r.y,52,27),TimeLabel,15,CampusUI.Cream,true);
        CampusUI.Label(new Rect(r.x+79,r.y+1,60,13),Weather,10,CampusUI.Gold);
        CampusUI.Label(new Rect(r.x+79,r.y+13,60,14),"День "+DayIndex,11,CampusUI.Soft);
        if(CampusUI.Button(new Rect(r.xMax-44,r.y+1,42,26),"×"+speed,
            speed>1?CampusPalette.Sun:CampusPalette.Teal,speed>1?CampusPalette.Navy:CampusUI.Cream,15)){
            ChangeSpeed(speed<(triple?3:2)?speed+1:1);
            CampusSound.Play("tap");
        }
    }
}
