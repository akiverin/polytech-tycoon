using UnityEngine;

public sealed class CampusWorld : MonoBehaviour
{
    public static Font Typeface {get; private set;}
    public Camera Cam { get; private set; }
    public static Camera ActiveCamera { get; private set; }
    CampusFloors floors;
    CampusMarina marina;
    CampusProjects projects;
    CampusCommute commute;
    Transform exterior,fence;
    internal FacultyParking FacultyParking { get; private set; }
    Vector3 focus;
    float yaw,pitch;
    float lastAspect;
    Vector2 press,previous;
    bool dragging,rotating,multi,allowPick,multiOnHud;
    int previousTouches, firstFinger, secondFinger;
    Vector2 lastA,lastB;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(!FindAnyObjectByType<CampusWorld>())new GameObject("Polytech Tycoon").AddComponent<CampusWorld>();
    }
    void Awake()
    {
        Typeface=Resources.Load<Font>("Fonts/PTSans-Regular");
        Application.targetFrameRate=45;QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=0;
        var view=new GameObject("Камера кампуса");Cam=view.AddComponent<Camera>();view.tag="MainCamera";ActiveCamera=Cam;
        view.AddComponent<AudioListener>();
        var session=gameObject.AddComponent<CampusSession>();
        var saved=session.Prepare();
        var options=gameObject.AddComponent<CampusOptions>();
        gameObject.AddComponent<CampusSound>();
        var clock=gameObject.AddComponent<CampusClock>();
        clock.Initialize(saved);
        gameObject.AddComponent<CampusStudentCards>();
        Cam.orthographic=true;Cam.nearClipPlane=.1f;Cam.farClipPlane=350;Cam.clearFlags=CameraClearFlags.SolidColor;
        Cam.allowHDR=false;Cam.allowMSAA=false;Cam.transparencySortMode=TransparencySortMode.Orthographic;
        exterior=new GameObject("Осенний кампус").transform;CampusGround.Build(exterior);
        exterior.gameObject.AddComponent<CampusLife>();
        exterior.gameObject.AddComponent<CampusTraffic>();
        exterior.gameObject.AddComponent<CampusDayShadows>();
        const float k=CampusSite.ModelScale;
        var offset=CampusSite.ModelOffset;
        HitBuilding("1",offset+CampusSite.Point(-6.57f*k,2.825f*k,14.4f),new Vector3(12.6f*k,29f,4.7f*k),-21);
        HitBuilding("1",offset+CampusSite.Point(5.33f*k,4.75f*k,14.4f),new Vector3(11.9f*k,29f,4.9f*k),4);
        HitBuilding("2",offset+CampusSite.Point(-1.6f*k,20f*k,7.65f),new Vector3(21f*k,15.3f,4.20f*k),0);
        HitBuilding("2",offset+CampusSite.Point(-1.6f*k,13.65f*k,7.65f),new Vector3(4*k,15.3f,8.6f*k),0);
        foreach(var part in exterior.GetComponentsInChildren<Transform>())part.gameObject.layer=8;
        floors=gameObject.AddComponent<CampusFloors>();
        floors.Initialize(saved);
        RefreshFence();
        gameObject.AddComponent<CampusTasks>();gameObject.AddComponent<CampusServices>();
        gameObject.AddComponent<CampusTransitPanel>().Init(this,floors.GameState);
        projects=exterior.gameObject.AddComponent<CampusProjects>();projects.Init(this,floors.GameState);
        commute=exterior.gameObject.AddComponent<CampusCommute>();commute.Init(this,floors.GameState);
        FacultyParking=exterior.gameObject.AddComponent<FacultyParking>();
        FacultyParking.Init(floors.GameState);
        marina=gameObject.AddComponent<CampusMarina>();marina.Init(exterior,floors,this);
        ShowExterior(true);
        session.Initialize(this,floors,clock,options);
    }

    internal void RefreshFence()
    {
        bool installed=floors.GameState.HasSecurity(SecurityUpgrade.Perimeter);
        if(installed && !fence)fence=CampusFence.Build(exterior);
        if(fence && fence.gameObject.activeSelf!=installed)fence.gameObject.SetActive(installed);
        if(FacultyParking)FacultyParking.RefreshCheckpoint();
    }
    void HitBuilding(string id,Vector3 position,Vector3 size,float rotation)
    {
        var o=new GameObject(id);o.transform.SetParent(exterior);o.transform.position=position;
        o.transform.rotation=Quaternion.Euler(0,rotation,0);o.AddComponent<BoxCollider>().size=size;
    }
    public void ShowExterior(bool visible)
    {
        // The walking schedule keeps running while the player inspects a classroom.
        Shader.SetGlobalFloat("_CampusInside",visible?0:1);
        Cam.cullingMask=visible?(1<<8):1;CampusSound.SetLocation(!visible);
        Cam.backgroundColor=visible?new Color32(179,188,153,255):new Color32(224,215,193,255);
        if(visible)Home();
    }
    void Home()=>Frame(new Vector3(CampusSite.ModelEast-5f,6.6f,25),Mathf.Max(39f,43f/Cam.aspect),-25,42);
    internal void ShowTitleView()
    {
        bool wide=CampusSession.WideMenu;
        float angle=-25+Mathf.Sin(Time.time*.14f)*.65f;
        const float elevation=42;
        var rotation=Quaternion.Euler(elevation,angle,0);
        float size=Mathf.Max(49,(wide?79f:47f)/Cam.aspect);
        var center=new Vector3(CampusSite.ModelEast-5f,8,26);
        if(wide)center-=rotation*Vector3.right*(size*Cam.aspect*.30f);
        else center-=rotation*Vector3.up*(size*.13f);
        focus=center;yaw=angle;pitch=elevation;
        Cam.orthographicSize=size;lastAspect=Cam.aspect;
        ApplyCamera();
    }
    void Waterfront()=>Frame(new Vector3(-5.3f,1,-4.9f),Mathf.Max(5.8f,7.3f/Cam.aspect),21,31);
    public void Frame(Vector3 target,float orthoSize,float angle,float elevation){
        focus=target;yaw=angle;pitch=elevation;Cam.orthographicSize=orthoSize;ConstrainCamera();
    }
    void ApplyCamera(){
        var rotation=Quaternion.Euler(pitch,yaw,0);
        Cam.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*130,rotation);
    }
    void ConstrainCamera()
    {
        lastAspect=Cam.aspect;
        if((Cam.cullingMask & (1<<8))==0){ApplyCamera();return;}
        var rotation=Quaternion.Euler(pitch,yaw,0);
        Vector3 Flat(Vector3 axis){
            var forward=rotation*Vector3.forward;
            return axis-forward*(axis.y/forward.y);
        }
        var u=Flat(rotation*Vector3.right)*Cam.aspect;
        var v=Flat(rotation*Vector3.up);
        float sx=Mathf.Abs(u.x)+Mathf.Abs(v.x),sz=Mathf.Abs(u.z)+Mathf.Abs(v.z);
        const float west=-92,east=91,south=-76,north=116;
        Cam.orthographicSize=Mathf.Min(Cam.orthographicSize,(east-west)*.5f/sx,(north-south)*.5f/sz);
        var ground=Flat(focus);
        float rx=sx*Cam.orthographicSize,rz=sz*Cam.orthographicSize;
        focus.x+=Mathf.Clamp(ground.x,west+rx,east-rx)-ground.x;
        focus.z+=Mathf.Clamp(ground.z,south+rz,north-rz)-ground.z;
        ApplyCamera();
    }
    Vector3 Ground(Vector2 screen){
        var ray=Cam.ScreenPointToRay(screen);
        return ray.origin+ray.direction*(-ray.origin.y/ray.direction.y);
    }
    void Anchor(Vector2 before,Vector2 after,float zoom,float turn){
        var at=Ground(before);Cam.orthographicSize=Mathf.Clamp(Cam.orthographicSize*zoom,2.3f,Mathf.Max(67,48/Cam.aspect));
        if(CampusOptions.Rotate)yaw+=turn*CampusOptions.Sensitivity;ApplyCamera();focus+=at-Ground(after);
        if(floors.IsInside){focus.x=Mathf.Clamp(focus.x,-55,55);focus.z=Mathf.Clamp(focus.z,-50,60);}
        ConstrainCamera();
    }
    bool Hud(Vector2 p){
        float s=CampusOptions.InterfaceScale;
        return CampusClock.Over(p) || CampusTasks.Over(p) || CampusStudentCards.OverReport(p) || p.y<63*s || p.y>Screen.height-63*s || (floors.IsInside && floors.AboveControls(p));
    }
    void Begin(Vector2 p){press=previous=p;dragging=false;allowPick=!Hud(p);}
    void Drag(Vector2 p){
        if(!allowPick)return;
        if((p-press).sqrMagnitude>20*CampusOptions.PixelRatio*CampusOptions.PixelRatio)dragging=true;
        if(dragging){if(rotating)Anchor(previous,previous,1,(previous.x-p.x)*.32f/CampusOptions.PixelRatio);else Anchor(previous,previous+(p-previous)*CampusOptions.Sensitivity,1,0);}
        previous=p;
    }
    void End(Vector2 p){
        if(dragging || !allowPick || floors.IsInside)return;
        var ray=Cam.ScreenPointToRay(p);
        bool building=Physics.Raycast(ray,out var hit);
        if(projects.TryOpen(ray,building?hit.distance:float.PositiveInfinity) || CampusStudentCards.TryPick(Cam,p))return;
        if(building)
            floors.Enter(hit.collider.name=="2"?2:1);
    }
    void Update(){
        if(CampusSession.AtTitle){ShowTitleView();return;}
        if(!Mathf.Approximately(lastAspect,Cam.aspect))ConstrainCamera();
        int n=Input.touchCount;
        if(!floors || CampusOptions.Blocked || CampusTasks.Blocked || CampusServices.Blocked || CampusStudentCards.Opened || CampusMarina.Opened || CampusProjects.Blocked || CampusTransitPanel.Blocked || floors.RankingVisible){allowPick=false;previousTouches=n;return;}
        if(n>=2){
            var a=Input.GetTouch(0);var b=Input.GetTouch(1);
            if(a.fingerId>b.fingerId){var temp=a;a=b;b=temp;}
            if(previousTouches<2)multiOnHud=Hud(a.position)||Hud(b.position);
            if(!multiOnHud && previousTouches>=2 && a.fingerId==firstFinger && b.fingerId==secondFinger &&
                    (a.position!=lastA || b.position!=lastB)){
                Vector2 old=lastB-lastA,now=b.position-a.position;
                Anchor((lastA+lastB)*.5f,(a.position+b.position)*.5f,
                    Mathf.Max(2,old.magnitude)/Mathf.Max(2,now.magnitude),Vector2.SignedAngle(old,now));
            }
            firstFinger=a.fingerId;secondFinger=b.fingerId;lastA=a.position;lastB=b.position;
            multi=true;dragging=true;
        }else if(n==1){
            var t=Input.GetTouch(0);
            if(t.phase==TouchPhase.Began){multi=false;rotating=false;Begin(t.position);}
            else if(!multi){
                if(t.phase==TouchPhase.Moved)Drag(t.position);
                if(t.phase==TouchPhase.Ended)End(t.position);
            }
        }else if(previousTouches==0){
            var p=(Vector2)Input.mousePosition;
            if(Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1)){
                rotating=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||Input.GetMouseButton(1);Begin(p);
            }
            if(Input.GetMouseButton(0)||Input.GetMouseButton(1))Drag(p);
            if(Input.GetMouseButtonUp(0))End(p);
            float wheel=Input.mouseScrollDelta.y;
            if(Mathf.Abs(wheel)>.001f)Anchor(p,p,Mathf.Exp(-Mathf.Clamp(wheel,-4,4)*.13f*CampusOptions.Sensitivity),0);
        }
        previousTouches=n;
    }
    void Pin(Vector3 position,string caption,int id,float width,float scale)
    {
        var p=Cam.WorldToScreenPoint(position)/scale;
        float y=Screen.height/scale-p.y;
        if(p.z<=0 || y<68 || y>Screen.height/scale-65)return;
        var r=new Rect(p.x-width/2,y-22,width,26);
        if(CampusUI.Button(r,caption,id==1?CampusUI.Green:CampusUI.Ink,CampusUI.Cream,13)){
            CampusSound.Play("tap");floors.Enter(id);
        }
    }
    void OnGUI()
    {
        if(!floors || floors.IsInside || floors.RankingVisible || CampusOptions.Blocked || CampusTasks.Blocked || CampusServices.Blocked || CampusStudentCards.Opened || CampusMarina.Opened || CampusProjects.Blocked || CampusTransitPanel.Blocked)return;
        float s=CampusOptions.InterfaceScale,w=Screen.width/s,h=Screen.height/s;
        var previousMatrix=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        DrawCampusHeader(w,false);
        if(CampusOptions.ShowLabels && Cam.orthographicSize>7.5f){
            Pin(new Vector3(CampusSite.ModelEast+1,30.05f,20),"I  ·  Корпус",1,88,s);
            Pin(new Vector3(CampusSite.ModelEast-7,16.6f,63),"II  ·  Корпус",2,92,s);
        }
        DrawCampusDock(w,h,false);
        GUI.matrix=previousMatrix;
    }

    internal void DrawCampusHeader(float w,bool onProjects)
    {
        float fundsWidth=Mathf.Clamp(w*.34f,118,151);
        var funds=new Rect(w-fundsWidth-54,8,fundsWidth,42);
        var university=new Rect(8,8,Mathf.Min(205,funds.x-12),42);
        CampusPalette.Tile(university,CampusPalette.Navy);
        CampusPalette.Icon(new Rect(university.x+4,university.y+3,31,31),CampusIcon.College);
        float textX=university.x+39;
        float textWidth=university.xMax-textX-5;
        CampusUI.Label(new Rect(textX,9,textWidth,20),"Polytech Tycoon",textWidth<124?13:16,CampusPalette.Paper,true);
        string level="Ур. "+floors.UniversityLevel;
        CampusUI.Label(new Rect(textX,28,textWidth,13),textWidth<132?level:level+" · "+(floors.Role=="Заместитель ректора"?"Зам. ректора":floors.Role),11,CampusPalette.Mint,true);
        CampusPalette.Progress(new Rect(textX,42,textWidth-2,4),floors.GameState.LevelProgress);
        CampusPalette.Tile(funds,CampusPalette.Sun);
        CampusPalette.Icon(new Rect(funds.x+4,funds.y+6,30,30),CampusIcon.Wallet);
        CampusUI.Label(new Rect(funds.x+36,funds.y+1,funds.width-39,15),"Бухгалтерия",10,CampusPalette.Navy,true);
        if(GUI.Button(funds,GUIContent.none,GUIStyle.none)){
            if(onProjects)projects.Dismiss();
            floors.OpenFinances();
        }
        floors.DrawTreasuryAmount(new Rect(funds.x+35,funds.y+13,funds.width-39,26));
        if(GUI.Button(university,GUIContent.none,GUIStyle.none)){
            if(onProjects)projects.Dismiss();
            floors.ToggleRanking();
        }
    }

    internal void DrawCampusDock(float w,float h,bool onProjects)
    {
        float bw=Mathf.Min(574,w-12),bx=(w-bw)/2,by=h-57;
        CampusUI.Fill(new Rect(bx+1,by+3,bw,48),new Color(.06f,.10f,.15f,.24f),11);
        CampusPalette.Tile(new Rect(bx,by,bw,52),CampusPalette.Navy);
        float step=(bw-8)/6;
        Rect Cell(int i)=>new Rect(bx+4+step*i,by+3,step,46);
        if(CampusPalette.Nav(Cell(0),CampusIcon.College,"Кампус",CampusPalette.Mint,!onProjects)){if(onProjects)projects.Dismiss();Home();CampusSound.Play("tap");}
        if(CampusPalette.Nav(Cell(1),CampusIcon.Projects,"Проекты",CampusPalette.Sun,onProjects)){if(onProjects)projects.Dismiss();else projects.Open();}
        if(CampusPalette.Nav(Cell(2),CampusIcon.Staff,"Ректорат",CampusPalette.Violet)){if(onProjects)projects.Dismiss();floors.ToggleStaff();}
        if(CampusPalette.Nav(Cell(3),CampusIcon.Broom,"Службы",CampusPalette.Peach)){if(onProjects)projects.Dismiss();CampusServices.Show();}
        if(CampusPalette.Nav(Cell(4),CampusIcon.Star,"Навыки",CampusPalette.Sun)){if(onProjects)projects.Dismiss();floors.OpenSkills();}
        if(CampusPalette.Nav(Cell(5),CampusIcon.Guide,w<430?"Справка":"Справочник",CampusPalette.Mint)){if(onProjects)projects.Dismiss();floors.ToggleGuide();}
    }
}
