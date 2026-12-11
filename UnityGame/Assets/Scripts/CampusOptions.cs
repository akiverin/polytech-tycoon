using System.Runtime.InteropServices;
using UnityEngine;

public static class CampusUI
{
    public static readonly Color Ink = new Color32(38,48,72,255),
        Green = new Color32(28,110,107,255), Cream = new Color32(250,247,237,255),
        Gold = new Color32(255,209,121,255), Soft = new Color32(220,232,218,255);
    static GUIStyle regular, bold;
    public static void Fill(Rect area,Color color,float radius=8)
    {
        GUI.DrawTexture(area,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    public static void Label(Rect area,string value,int size,Color color,bool heavy=false,TextAnchor align=TextAnchor.MiddleLeft)
    {
        if(regular==null) {
            regular=new GUIStyle(GUI.skin.label){font=CampusWorld.Typeface,padding=new RectOffset(0,0,0,0),clipping=TextClipping.Clip};
            bold=new GUIStyle(regular){fontStyle=FontStyle.Bold};
        }
        var style=heavy?bold:regular;
        style.fontSize=size;style.normal.textColor=color;style.alignment=align;
        GUI.Label(area,value,style);
    }
    public static bool Button(Rect r,string value,Color bg,Color fg,int size=14)
    {
        bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
        CampusPalette.Tile(r,r.Contains(Event.current.mousePosition)?Color.Lerp(bg,fg,.09f):bg);
        Label(r,value,size,fg,true,TextAnchor.MiddleCenter);
        return hit;
    }
}

public sealed class CampusOptions : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern float CampusPixelRatio();
#endif
    static float pixelRatio=1, master, music, effects, sensitivity, magnify;
    static bool opened, consoleOpened, muted, labels, wind, rotate, shaders;
    static int fps;
    static readonly int[] frameRates={30,45,60};
    int tab;
    static readonly string[] tabs={"Звук","Графика","Камера","Игра"};
    static readonly CampusIcon[] tabIcons={CampusIcon.Speaker,CampusIcon.Graphics,CampusIcon.PhotoCamera,CampusIcon.Controller};
    readonly CampusRadioPanel radio=new();
    static bool radioOpened;
    CampusFloors floors;
    Vector2 scroll;
    bool focusCommand;
    string command="", consoleMessage="";
    TouchScreenKeyboard commandKeyboard;
    const string CommandField="CampusConsoleCommand";
    static int closedFrame=-1;
    internal static bool SettingsOpen => opened || radioOpened || consoleOpened;
    internal static bool ConsoleEnabled { get; private set; }
    public static bool Blocked => SettingsOpen || closedFrame==Time.frameCount || CampusSession.BlocksGame;
    public static bool ShowLabels => labels;
    public static bool Rotate => rotate;
    public static float Sensitivity => sensitivity;
    public static float Master => muted?0:master;
    public static float Music => music;
    public static float Effects => effects;
    public static float PixelRatio => pixelRatio;
    public static float InterfaceScale => CampusViewport.Fit(pixelRatio*Mathf.Clamp(magnify,.85f,1.18f),335,340);
    const string Key="polytech.options.";

    void Awake()
    {
        opened=radioOpened=consoleOpened=false;closedFrame=-1;
        Read();Apply();
    }
    void Read()
    {
        master=PlayerPrefs.GetFloat(Key+"volume",.78f); music=PlayerPrefs.GetFloat(Key+"music",.54f);
        effects=PlayerPrefs.GetFloat(Key+"fx",.88f); sensitivity=PlayerPrefs.GetFloat(Key+"camera",1);
        magnify=PlayerPrefs.GetFloat(Key+"ui",1); muted=PlayerPrefs.GetInt(Key+"mute",0)!=0;
        labels=PlayerPrefs.GetInt(Key+"labels",1)!=0; wind=PlayerPrefs.GetInt(Key+"wind",1)!=0;
        shaders=PlayerPrefs.GetInt(Key+"shaders",1)!=0;
        rotate=PlayerPrefs.GetInt(Key+"rotate",1)!=0;
        fps=Mathf.Clamp(PlayerPrefs.GetInt(Key+"fps",1),0,2);
        ConsoleEnabled=PlayerPrefs.GetInt(Key+"console",0)!=0;
    }
    void Apply()
    {
        Application.targetFrameRate=frameRates[fps];
        Shader.SetGlobalFloat("_CampusWind",wind?1:0);
        Shader.SetGlobalFloat("_CampusColorGrade",shaders?1:0);
    }
    void Save()
    {
        PlayerPrefs.SetFloat(Key+"volume",master);PlayerPrefs.SetFloat(Key+"music",music);
        PlayerPrefs.SetFloat(Key+"fx",effects);PlayerPrefs.SetFloat(Key+"camera",sensitivity);
        PlayerPrefs.SetFloat(Key+"ui",magnify);PlayerPrefs.SetInt(Key+"mute",muted?1:0);
        PlayerPrefs.SetInt(Key+"labels",labels?1:0);PlayerPrefs.SetInt(Key+"wind",wind?1:0);
        PlayerPrefs.SetInt(Key+"rotate",rotate?1:0);PlayerPrefs.SetInt(Key+"shaders",shaders?1:0);
        PlayerPrefs.SetInt(Key+"fps",fps);PlayerPrefs.SetInt(Key+"console",ConsoleEnabled?1:0);CampusPreferences.Save();
    }
    void Update()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        pixelRatio=Mathf.Clamp(CampusPixelRatio(),.65f,4);
#endif
        if(consoleOpened){
            ReadCommandKeyboard();
            if(Input.GetKeyDown(KeyCode.F2) || Input.GetKeyDown(KeyCode.Escape))CloseConsole();
        }else if(radioOpened){
            radio.PollKeyboard();
            if(Input.GetKeyDown(KeyCode.Escape))CloseRadio();
        }else if(opened && Input.GetKeyDown(KeyCode.Escape))Close();
        else if(CampusSession.Running && ConsoleEnabled && Input.GetKeyDown(KeyCode.F2) && floors && !floors.ManagementVisible &&
            !CampusTasks.Blocked && !CampusStudentCards.Opened && !CampusServices.Blocked &&
            !CampusProjects.Blocked && !CampusTransitPanel.Blocked)
            OpenConsole();
    }
    void Close(){Save();closedFrame=Time.frameCount;opened=false;CampusSound.Play("tap");}
    internal void Open(){opened=true;scroll=Vector2.zero;CampusSound.Play("tap");}
    void OnApplicationPause(bool paused){if(paused && opened)Save();}
    internal void OpenRadio()
    {
        radioOpened=true;
        CampusSound.Play("tap");
    }

    void CloseRadio(){radio.Close();radioOpened=false;closedFrame=Time.frameCount;}

    internal void OpenConsole()
    {
        if(!ConsoleEnabled || !CampusSession.HasGame || !floors) return;
        if(opened)Save();
        opened=false;consoleOpened=true;focusCommand=true;
        command="";consoleMessage="Введите команду или выберите её выше.";
        CampusSound.Play("tap");
    }

    void CloseConsole()
    {
        if(commandKeyboard!=null)commandKeyboard.active=false;
        commandKeyboard=null;
        consoleOpened=false;closedFrame=Time.frameCount;
        CampusSound.Play("tap");
    }

    void ReadCommandKeyboard()
    {
        if(commandKeyboard==null)return;
        if(commandKeyboard.status==TouchScreenKeyboard.Status.Visible){
            command=commandKeyboard.text;
            return;
        }
        bool submitted=commandKeyboard.status==TouchScreenKeyboard.Status.Done;
        if(submitted)command=commandKeyboard.text;
        commandKeyboard=null;
        if(submitted)RunCommand();
    }

    void RunCommand()
    {
        if(!consoleOpened || !ConsoleEnabled || !floors)return;
        var terms=command.Split((char[])null,System.StringSplitOptions.RemoveEmptyEntries);
        switch(string.Join(" ",terms).ToLowerInvariant()){
            case "money infinite":
                floors.GameState.SetUnlimitedBudget(true);
                consoleMessage="Бесконечный бюджет включён.";
                break;
            case "money normal":
                floors.GameState.SetUnlimitedBudget(false);
                consoleMessage="Обычный бюджет восстановлен.";
                break;
            case "crowd":
                consoleMessage=$"Заторы {CampusPedestrians.Stalls} · обходы {CampusPedestrians.Passes} · макс. {CampusPedestrians.LongestStall:0.0} с";
                break;
            default: consoleMessage="Команда не найдена.";break;
        }
        CampusSound.Play("tap");
    }

    void DrawConsole(float w,float h)
    {
        var ev=Event.current;
        if(ev.type==EventType.KeyDown && (ev.keyCode==KeyCode.Escape || ev.keyCode==KeyCode.F2)){
            ev.Use();CloseConsole();return;
        }
        CampusUI.Fill(new Rect(0,0,w,h),new Color(.035f,.09f,.11f,.68f),0);
        float width=Mathf.Min(440,w-20);
        const float height=208,margin=15;
        var bounds=new Rect((w-width)*.5f,(h-height)*.5f,width,height);
        CampusPalette.Tile(bounds,CampusUI.Ink);
        GUI.BeginGroup(bounds);
        CampusUI.Label(new Rect(margin,10,width-78,34),"Игровая консоль",23,CampusUI.Cream,true);
        bool close=CampusPalette.CloseButton(new Rect(0,0,width,46));
        float content=width-margin*2;
        string budget=floors.GameState.unlimitedBudget?"Бюджет без лимита":"Обычный бюджет";
        CampusUI.Label(new Rect(margin,48,content,21),budget,14,CampusUI.Gold,true);
        var field=new Rect(margin,77,content-111,36);
        bool enter=ev.type==EventType.KeyDown && (ev.keyCode==KeyCode.Return || ev.keyCode==KeyCode.KeypadEnter);
        if(enter)ev.Use();
        GUI.SetNextControlName(CommandField);
        command=GUI.TextField(field,command,64);
        if(focusCommand && ev.type==EventType.Repaint){
            GUI.FocusControl(CommandField);focusCommand=false;
        }
        if(Input.touchSupported && TouchScreenKeyboard.isSupported && commandKeyboard==null &&
            ev.rawType==EventType.MouseUp && field.Contains(ev.mousePosition))
            commandKeyboard=TouchScreenKeyboard.Open(command,TouchScreenKeyboardType.ASCIICapable,
                autocorrection:false,multiline:false,secure:false,alert:false,textPlaceholder:"",characterLimit:64);
        if(CampusUI.Button(new Rect(field.xMax+6,77,105,36),"Выполнить",CampusUI.Gold,CampusUI.Ink,14) || enter)
            RunCommand();
        float third=(content-12)/3;
        if(CampusUI.Button(new Rect(margin,124,third,29),"money infinite",CampusUI.Soft,CampusUI.Ink,13))command="money infinite";
        if(CampusUI.Button(new Rect(margin+third+6,124,third,29),"money normal",CampusUI.Soft,CampusUI.Ink,13))command="money normal";
        if(CampusUI.Button(new Rect(margin+2*(third+6),124,third,29),"crowd",CampusUI.Soft,CampusUI.Ink,13))command="crowd";
        CampusUI.Label(new Rect(margin,165,content,26),consoleMessage,14,CampusUI.Cream);
        GUI.EndGroup();
        if(close)CloseConsole();
    }

    static bool Switch(float w,float y,string title,bool value)
    {
        CampusUI.Label(new Rect(0,y,w-65,36),title,15,CampusUI.Ink);
        var r=new Rect(w-54,y+4,52,29);
        if(GUI.Button(r,GUIContent.none,GUIStyle.none)){value=!value;CampusSound.Play("tap");}
        CampusUI.Fill(r,value?CampusUI.Green:new Color32(143,156,150,255),14);
        CampusUI.Fill(new Rect(r.x+(value?27:4),r.y+4,21,21),CampusUI.Cream,11);
        return value;
    }
    static void Slider(float w,float y,string title,ref float value,float min,float max)
    {
        CampusUI.Label(new Rect(0,y,w-60,22),title,15,CampusUI.Ink);
        CampusUI.Label(new Rect(w-65,y,62,22),Mathf.RoundToInt(value*100)+" %",14,CampusUI.Green,true,TextAnchor.MiddleRight);
        var r=new Rect(5,y+22,w-11,23);
        var ev=Event.current;var id=GUIUtility.GetControlID(FocusType.Passive,r);
        switch(ev.GetTypeForControl(id)){
            case EventType.MouseDown:
                if(!r.Contains(ev.mousePosition))break;
                GUIUtility.hotControl=id;goto case EventType.MouseDrag;
            case EventType.MouseDrag:
                if(GUIUtility.hotControl!=id)break;
                value=Mathf.Lerp(min,max,Mathf.InverseLerp(r.x,r.xMax,ev.mousePosition.x)); ev.Use();break;
            case EventType.MouseUp:
                if(GUIUtility.hotControl==id){GUIUtility.hotControl=0;ev.Use();}break;
        }
        var rail=new Rect(r.x,r.y+10,r.width,5);CampusUI.Fill(rail,CampusUI.Soft,2);
        float fill=r.width*Mathf.InverseLerp(min,max,value);
        CampusUI.Fill(new Rect(rail.x,rail.y,fill,5),CampusUI.Green,2);
        CampusUI.Fill(new Rect(rail.x+fill-7,rail.y-5,15,15),CampusUI.Green,8);
    }
    static int Choice(float w,float y,string[] names,int selected)
    {
        float step=w/names.Length;
        for(int i=0;i<names.Length;i++)
            if(CampusUI.Button(new Rect(i*step,y,step-4,33),names[i],i==selected?CampusUI.Green:CampusUI.Soft,
                i==selected?CampusUI.Cream:CampusUI.Ink,13)) {selected=i;CampusSound.Play("tap");}
        return selected;
    }
    void OnGUI()
    {
        if(!floors)TryGetComponent(out floors);
        if(!SettingsOpen)return;
        var old=GUI.matrix;int depth=GUI.depth;
        float scale=radioOpened?CampusViewport.Fit(InterfaceScale,335,400):InterfaceScale;
        Vector2 viewport=CampusViewport.Size(scale);float w=viewport.x,h=viewport.y;
        GUI.depth=-100;GUI.matrix=CampusViewport.Matrix(scale);
        if(consoleOpened){
            DrawConsole(w,h);
        }else if(radioOpened){
            if(radio.Draw(w,h))CloseRadio();
        }else{
            CampusUI.Fill(new Rect(0,0,w,h),new Color(.035f,.09f,.11f,.68f),0);
            float pw=Mathf.Min(440,w-20),ph=Mathf.Min(425,h-20);
            var modal=new Rect((w-pw)*.5f,(h-ph)*.5f,pw,ph);
            CampusPalette.Tile(modal,CampusPalette.Paper);GUI.BeginGroup(modal);
            CampusPalette.Icon(new Rect(14,9,32,32),CampusIcon.Settings);
            CampusUI.Label(new Rect(51,9,pw-117,35),"Настройки",24,CampusUI.Ink,true);
            if(CampusPalette.CloseButton(new Rect(0,0,pw,46)))Close();
            float tabWidth=(pw-24)/tabs.Length;
            for(int i=0;i<tabs.Length;i++){
                if(CampusPalette.Nav(new Rect(12+i*tabWidth,48,tabWidth,44),tabIcons[i],tabs[i],CampusPalette.Mint,tab==i)){
                    tab=i;scroll=Vector2.zero;CampusSound.Play("tap");
                }
            }
            float content=tab==0?286:tab==1?281:tab==2?210:148,cw=pw-49;
            var scrollRect=new Rect(17,99,pw-30,ph-119);
            scroll=GUI.BeginScrollView(scrollRect,scroll,new Rect(0,0,cw,content),false,false);
            if(tab==0){
                CampusPalette.Tile(new Rect(0,0,cw,63),CampusPalette.Navy);
                CampusPalette.Icon(new Rect(6,12,38,38),CampusIcon.Radio);
                CampusUI.Label(new Rect(48,5,cw-170,22),"Радио кампуса",13,CampusUI.Gold,true);
                CampusUI.Label(new Rect(48,28,cw-168,26),CampusSound.TrackTitle,14,CampusUI.Cream,true);
                if(CampusUI.Button(new Rect(cw-116,13,105,36),"Открыть плеер",CampusUI.Soft,CampusUI.Ink,12))
                {
                    OpenRadio();
                }
                muted=Switch(cw,70,"Без звука",muted);
                Slider(cw,111,"Общая громкость",ref master,0,1);
                Slider(cw,164,"Музыка",ref music,0,1);
                Slider(cw,217,"Звуки кампуса",ref effects,0,1);
            }else if(tab==1){
                labels=Switch(cw,0,"Подписи на карте",labels);wind=Switch(cw,43,"Анимация листвы",wind);
                CampusUI.Label(new Rect(0,93,cw,22),"Частота кадров",15,CampusUI.Ink,true);
                fps=Choice(cw,122,new[]{"30 FPS","45 FPS","60 FPS"},fps);
                Slider(cw,169,"Размер интерфейса",ref magnify,.85f,1.18f);
                shaders=Switch(cw,229,"Шейдеры",shaders);
                Apply();
            }else if(tab==2){
                rotate=Switch(cw,0,"Поворот камеры",rotate);Slider(cw,50,"Чувствительность",ref sensitivity,.55f,1.5f);
                CampusUI.Label(new Rect(0,114,cw,22),"Обзор — перетаскивание. Масштаб — щипок или колесо.",12,CampusUI.Green);
                CampusUI.Label(new Rect(0,138,cw,22),"Поворот — два пальца, Shift или правая кнопка.",12,CampusUI.Green);
                if(CampusUI.Button(new Rect(0,174,157,31),"Авторы и лицензии",CampusUI.Soft,CampusUI.Ink,13)&&!string.IsNullOrEmpty(Application.absoluteURL))
                    Application.OpenURL(new System.Uri(new System.Uri(Application.absoluteURL),"ArtCredits.txt").ToString());
            }else{
                bool enabled=Switch(cw,0,"Игровая консоль",ConsoleEnabled);
                if(enabled!=ConsoleEnabled){ConsoleEnabled=enabled;Save();}
                if(ConsoleEnabled && CampusSession.HasGame){
                    if(CampusUI.Button(new Rect(0,48,cw,34),"Открыть консоль",CampusUI.Green,CampusUI.Cream))OpenConsole();
                    CampusUI.Label(new Rect(0,91,cw,23),"В игре также можно нажать F2.",13,CampusUI.Green);
                }else if(ConsoleEnabled){
                    CampusUI.Label(new Rect(0,48,cw,23),"Консоль появится после запуска игры.",13,CampusUI.Green);
                }
            }
            GUI.EndScrollView();GUI.EndGroup();
        }
        GUI.matrix=old;GUI.depth=depth;
    }
}
