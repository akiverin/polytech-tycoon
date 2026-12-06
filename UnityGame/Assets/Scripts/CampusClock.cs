using UnityEngine;

public sealed class CampusClock : MonoBehaviour
{
    const double SecondsPerDay=600;
    const string LegacySaveKey="polytech.clock.tenMinuteDay";
    const int Opening=8, Closing=22;
    const double SecondsPerHour=SecondsPerDay/(Closing-Opening);
    internal const float MinutesPerSecond=(float)(60/SecondsPerHour);
    static double calendar;
    internal static double OpenSeconds=>calendar;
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
    public static bool Raining=>!CampusSession.AtTitle && Sky==2;
    public static string Weather=>Raining?"Дождь":Sky==1?"Облачно":"Ясно";
    public static string TimeLabel {get;private set;}
    public static float Sunlight {get;private set;}
    public static Vector2 GroundShadow {get;private set;}
    double previous,nextSave;
    const int TripleSpeedLevel=5, QuadrupleSpeedLevel=10;
    const string SpeedKey="polytech.clock.speed";
    int speed=1;
    int previousMinute=-1, settledDay;
    float dawnUntil;
    bool restoringNight;
    CampusWorld world;
    CampusStorm storm;
    CampusOptions options;
    internal void Initialize(AcademicState saved)
    {
        world=GetComponent<CampusWorld>();
        options=GetComponent<CampusOptions>();
        storm=new CampusStorm(transform);
        speed=Mathf.Clamp(PlayerPrefs.GetInt(SpeedKey,1),1,4);
        calendar=ReadSavedClock(saved,out restoringNight);
        if(CampusSession.AtTitle)calendar=(16.7-Opening)*SecondsPerHour;
        SetRunning(false);
        RefreshTimeLabel();
    }

    static double ValidTime(double value)=>double.IsFinite(value) && value>=0?value:0;

    static double ReadSavedClock(AcademicState saved,out bool wasNight)
    {
        wasNight=false;
        if(saved==null)return 0;
        if(saved.hasSavedClock)return ValidTime(saved.savedClock);
        if(PlayerPrefs.HasKey(LegacySaveKey))return ValidTime(PlayerPrefs.GetFloat(LegacySaveKey));
        if(PlayerPrefs.HasKey("polytech.clock.openSeconds"))return ValidTime(PlayerPrefs.GetFloat("polytech.clock.openSeconds")*600d/360d);
        double old=ValidTime(PlayerPrefs.GetFloat("polytech.clock.seconds",120f));
        int days=(int)(old/360);double hour=old%360/15;
        if(hour>=Closing)days++;
        wasNight=hour<Opening || hour>=Closing;
        if(wasNight)hour=Opening;
        return days*SecondsPerDay+(hour-Opening)*SecondsPerHour;
    }

    internal static int SavedDay(AcademicState save)=>1+(int)(ReadSavedClock(save,out _)/SecondsPerDay);

    internal void SetRunning(bool running)
    {
        previous=Time.realtimeSinceStartupAsDouble;
        if(running){
            if(!floors)floors=GetComponent<CampusFloors>();
            if(floors)speed=Mathf.Min(speed,MaximumSpeed(floors.UniversityLevel));
        }
        Time.timeScale=!CampusSession.InForeground?0:CampusSession.AtTitle?1:running?speed:0;
        PaintLight();
    }

    void Update()
    {
        double now=Time.realtimeSinceStartupAsDouble;
        if(CampusSession.AtTitle){
            calendar+=Time.deltaTime;
            previous=now;
            return;
        }
        if(!CampusSession.Running){previous=now;return;}
        calendar+=(now-previous)*speed;
        previous=now;
        if(!floors)floors=GetComponent<CampusFloors>();
        if(floors && settledDay!=DayIndex){
            if(settledDay>0 || restoringNight)dawnUntil=Time.unscaledTime+5;
            settledDay=DayIndex;floors.GameState.AdvanceFinancialDay(settledDay);
            restoringNight=false;
        }
        PaintLight();
        RefreshTimeLabel();
        if(now>nextSave){nextSave=now+10;Store();}
    }

    void RefreshTimeLabel()
    {
        int minute=(int)(Hour*60)%1440;
        if(minute==previousMinute)return;
        previousMinute=minute;
        TimeLabel=(minute/60).ToString("00")+":"+(minute%60).ToString("00");
    }

    static float Ramp(float from,float to,float hour)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,hour));

    void PaintLight()
    {
        float hour=CampusSession.AtTitle?16.8f:Hour;
        float dawn=Ramp(Opening,9.7f,hour);
        float duskProgress=Mathf.InverseLerp(16,19.05f,hour);
        float dusk=Mathf.Lerp(duskProgress,Mathf.SmoothStep(0,1,duskProgress),.45f);
        Sunlight=Mathf.Lerp(.30f,1,dawn)*(1-dusk);

        float sunrise=(1-Ramp(8.35f,10.05f,hour))*(.69f+.31f*Ramp(8,8.35f,hour));
        float sunset=Ramp(16,16.95f,hour)*(1-Ramp(17.23f,18.79f,hour));
        float blueHour=Ramp(17.82f,18.96f,hour)*(1-Ramp(19.14f,21.5f,hour));
        var weather=CampusSession.AtTitle?Vector2.zero:LightWeather();
        float cloud=weather.x,wet=weather.y;
        float flash=world && world.Cam?storm.Tick(wet,world.Cam):0;
        float mist=(1-Ramp(8.12f,9,hour))*(.78f+.22f*Ramp(8,8.12f,hour));
        Shader.SetGlobalVector("_CampusWeather",new Vector4(wet,CampusSession.AtTitle?0:SurfaceWater(),mist,flash));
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
        tint+=new Color(.14f,.155f,.195f,0)*flash;
        Color incoming=Color.Lerp(new Color(1,.96f,.80f),
            Color.Lerp(new Color(1,.58f,.39f),new Color(1,.65f,.24f),sunset),gold*.88f);
        incoming=Color.Lerp(incoming,new Color(.55f,.78f,1),cloud*(.76f-.45f*gold));
        float beam=Sunlight*(1-cloud*.66f);
        Shader.SetGlobalVector("_CampusTint",new Vector4(tint.r,tint.g,tint.b,1));
        Shader.SetGlobalVector("_CampusAtmosphere",new Vector4(gold,windowLight,wet,blueHour));
        Shader.SetGlobalVector("_CampusLights",new Vector4(lamps,closing,beam,((DayIndex-1)%17)*.381966f));
        Shader.SetGlobalColor("_CampusSunColor",incoming);
        Shader.SetGlobalFloat("_CampusNight",1-Sunlight);

        float sunAzimuth=Mathf.InverseLerp(8,18.3f,hour);
        float shadowLength=.71f+Mathf.Max(sunrise*.7f,sunset*.92f);
        GroundShadow=new Vector2(Mathf.Lerp(-1,1,sunAzimuth)*shadowLength,.32f+gold*.49f);
        ShadowStrength=Sunlight*(1-cloud*.58f);
        if(CampusSession.AtTitle)ShadowStrength=Mathf.Max(.76f,ShadowStrength);
        if(world && world.Cam){
            bool outside=(world.Cam.cullingMask & (1<<8))!=0;
            Color sky=Color.Lerp(new Color32(39,51,86,255),new Color32(175,184,143,255),Sunlight);
            sky=Color.Lerp(sky,new Color32(151,133,141,255),sunrise*.31f);
            sky=Color.Lerp(sky,new Color32(193,149,116,255),sunset*.39f);
            sky=Color.Lerp(sky,new Color(.72f,.78f,.77f),mist*.17f+flash*.18f);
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

    static float SurfaceWater()
    {
        const double period=4*SecondsPerHour;
        double withinDay=calendar%SecondsPerDay;
        bool previousRain=withinDay>=period && RainAt(calendar-withinDay%period-1);
        float hours=(float)((withinDay%period)/SecondsPerHour);
        return Raining?Ramp(0,.45f,hours):previousRain?1-Ramp(0,1.35f,hours):0;
    }

    void OnDestroy()=>storm?.Dispose();
    internal static float ShadowStrength {get;private set;}
    void OnApplicationQuit()=>Store();
    void Store()
    {
        if(CampusSession.HasGame && TryGetComponent<CampusFloors>(out var campus))campus.GameState.Save();
    }

    CampusFloors floors;
    void OnGUI()
    {
        if(!floors)floors=GetComponent<CampusFloors>();
        if(!floors || CampusOptions.Blocked || CampusStudentCards.Opened)return;
        float s=CampusOptions.InterfaceScale;var m=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float width=Screen.width/s;
        if(!floors.RankingVisible && !CampusServices.Blocked && !CampusTasks.Blocked && (!CampusProjects.Blocked || CampusProjects.ShowHud) && !CampusTransitPanel.Blocked)
            Draw(width,MaximumSpeed(floors.UniversityLevel));
        if(dawnUntil>Time.unscaledTime){
            int depth=GUI.depth;GUI.depth=-85;
            float bw=Mathf.Min(width-24,302);var r=new Rect((width-bw)/2,101,bw,52);
            CampusUI.Fill(r,CampusUI.Ink,10);CampusUI.Fill(new Rect(r.x+1,r.y+11,4,30),CampusUI.Gold,2);
            CampusUI.Label(new Rect(r.x+13,r.y+3,bw-25,24),"Новый учебный день  ·  "+DayIndex,18,CampusUI.Cream,true);
            CampusUI.Label(new Rect(r.x+13,r.y+28,bw-22,17),"08:00   Кампус открыт после ночи",12,CampusUI.Gold);
            GUI.depth=depth;
        }
        DrawLevelReward(width);
        GUI.matrix=m;
    }

    void DrawLevelReward(float width)
    {
        var state=floors.GameState;
        if(!CampusSession.Running || Event.current.type!=EventType.Repaint || Time.unscaledTime>=state.rewardLevelUntil)return;
        float boxWidth=Mathf.Min(width-20,326);
        var box=new Rect((width-boxWidth)*.5f,width<560?145:104,boxWidth,47);
        string level=state.rewardFirstLevel==state.rewardLastLevel?"Уровень "+state.rewardLastLevel:
            "Уровни "+state.rewardFirstLevel+"–"+state.rewardLastLevel;
        int depth=GUI.depth;GUI.depth=-86;
        CampusPalette.Tile(box,CampusPalette.Navy);
        CampusPalette.Icon(new Rect(box.x+5,box.y+6,30,30),CampusIcon.Trophy);
        CampusUI.Label(new Rect(box.x+38,box.y+2,box.width-44,22),level,15,CampusPalette.Sun,true);
        string amount="+"+state.rewardLevelCash.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" ₽  ·  +"+state.rewardSkillPoints+" оч. навыков";
        CampusUI.Label(new Rect(box.x+38,box.y+23,box.width-44,20),amount,12,CampusPalette.Paper,true);
        GUI.depth=depth;
    }

    static Rect ClockRect(float width)=>new Rect(width-217,54,209,33);
    static Rect ConsoleRect(float width)=>new Rect(width-108,92,100,28);
    public static bool Over(Vector2 screen)
    {
        float s=CampusOptions.InterfaceScale;
        float width=Screen.width/s;
        var point=new Vector2(screen.x/s,(Screen.height-screen.y)/s);
        return ClockRect(width).Contains(point) || CampusOptions.ConsoleEnabled && ConsoleRect(width).Contains(point);
    }

    internal static int MaximumSpeed(int universityLevel)
        =>universityLevel>=QuadrupleSpeedLevel?4:universityLevel>=TripleSpeedLevel?3:2;

    void CycleSpeed(int maximum)
    {
        speed=speed<maximum?speed+1:1;
        SetRunning(CampusSession.Running);
        PlayerPrefs.SetInt(SpeedKey,speed);
        Store();
    }

    void Draw(float width,int maximum)
    {
        bool day=Sunlight>.30f;
        Rect r=ClockRect(width);
        CampusPalette.Tile(r,CampusPalette.Navy);
        var weather=Raining?CampusIcon.Rain:Sky==1?CampusIcon.Cloud:day?CampusIcon.Sun:CampusIcon.Moon;
        CampusPalette.Icon(new Rect(r.x+4,r.y+4,23,23),weather);
        CampusUI.Label(new Rect(r.x+29,r.y+1,45,28),TimeLabel,15,CampusPalette.Paper,true);
        CampusUI.Label(new Rect(r.x+75,r.y+1,51,14),Weather,10,CampusPalette.Sun);
        CampusUI.Label(new Rect(r.x+75,r.y+13,52,15),"День "+DayIndex,11,CampusUI.Soft);
        var speedButton=new Rect(r.x+125,r.y+2,46,29);
        CampusPalette.Tile(speedButton,speed>1?CampusPalette.Sun:CampusPalette.Mint);
        CampusPalette.Icon(new Rect(speedButton.x+2,speedButton.y+5,17,17),CampusIcon.Speed);
        CampusUI.Label(new Rect(speedButton.x+19,speedButton.y,24,26),"×"+speed,13,CampusPalette.Navy,true);
        if(GUI.Button(speedButton,GUIContent.none,GUIStyle.none)){
            CycleSpeed(maximum);
            CampusSound.Play("tap");
        }
        if(Event.current.type==EventType.Repaint && speedButton.Contains(Event.current.mousePosition)){
            string hint=maximum switch {
                2=>$"×3 с уровня {TripleSpeedLevel}   ·   ×4 с уровня {QuadrupleSpeedLevel}",
                3=>$"Скорость ×1–×3   ·   ×4 с уровня {QuadrupleSpeedLevel}",
                _=>"Скорость ×1–×4"
            };
            var tip=new Rect(r.x,r.yMax+4,209,26);
            if(CampusOptions.ConsoleEnabled)tip.x=Mathf.Max(5,ConsoleRect(width).x-tip.width-6);
            int depth=GUI.depth;GUI.depth=-84;
            CampusPalette.Tile(tip,CampusPalette.Navy);
            CampusUI.Label(new Rect(tip.x+9,tip.y,tip.width-18,tip.height),hint,11,CampusPalette.Paper,true,TextAnchor.MiddleCenter);
            GUI.depth=depth;
        }
        if(CampusPalette.IconButton(new Rect(r.xMax-35,r.y+1,33,31),CampusIcon.Radio,"Радио кампуса",CampusPalette.Navy))
            options.OpenRadio();
        if(CampusOptions.ConsoleEnabled && CampusUI.Button(ConsoleRect(width),">_  Консоль",CampusPalette.Navy,CampusPalette.Mint,13))
            options.OpenConsole();
    }
}
