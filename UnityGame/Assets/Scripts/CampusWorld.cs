using UnityEngine;

public sealed class CampusWorld : MonoBehaviour
{
    public static Font Typeface {get; private set;}
    public Camera Cam { get; private set; }
    public static Camera ActiveCamera { get; private set; }
    internal bool CameraMoving=>cameraTravel<1;
    internal bool SectionMoving=>sectionTravel<1;
    CampusFloors floors;
    CampusMarina marina;
    CampusProjects projects;
    CampusCommute commute;
    Transform exterior,fence;
    Vector3 focus;
    float yaw,pitch;
    Vector3 startFocus,targetFocus;
    Vector3 startLens,targetLens;
    float cameraTravel=1;
    Vector4 startSection,targetSection,section;
    float sectionTravel=1;
    int sectionBuilding;
    readonly BoxCollider[][] buildingHits=new BoxCollider[2][];
    const float CameraSeconds=.48f,SectionSeconds=.38f;
    static readonly Vector4 CompleteCampus=new(14,7,0,0);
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
        float rise=CampusArchitecture.MainElevation;
        buildingHits[0]=new[]{HitBuilding("1",new Vector3(-6.5f,0,2.7f),new Vector3(12.7f,9.55f+rise,4.8f),-21),
            HitBuilding("1",new Vector3(5.3f,0,4.7f),new Vector3(11.9f,9.55f+rise,4.9f),4)};
        buildingHits[1]=new[]{HitBuilding("2",new Vector3(CampusPassage.CenterX,0,20),new Vector3(21,4.7f,4.2f),0),
            HitBuilding("2",new Vector3(CampusPassage.CenterX,0,14.57f),new Vector3(4,4.7f,6.76f),0)};
        foreach(var part in exterior.GetComponentsInChildren<Transform>())part.gameObject.layer=8;
        floors=gameObject.AddComponent<CampusFloors>();
        floors.Initialize(saved);
        RefreshFence();
        gameObject.AddComponent<CampusTasks>();gameObject.AddComponent<CampusServices>();
        gameObject.AddComponent<CampusTransitPanel>().Init(this,floors.GameState);
        projects=exterior.gameObject.AddComponent<CampusProjects>();projects.Init(this,floors.GameState);
        commute=exterior.gameObject.AddComponent<CampusCommute>();commute.Init(this,floors.GameState);
        marina=gameObject.AddComponent<CampusMarina>();marina.Init(exterior,floors,this);
        Cam.cullingMask=(1<<8)|1;
        SetSection(0,0,0);
        FrameImmediately(new Vector3(-1,1.8f,4.2f),Mathf.Max(17.5f,22f/Cam.aspect),25,42);
        session.Initialize(this,floors,clock,options);
    }

    internal void RefreshFence()
    {
        bool installed=floors.GameState.HasSecurity(SecurityUpgrade.Perimeter);
        if(installed && !fence)fence=CampusFence.Build(exterior);
        if(fence && fence.gameObject.activeSelf!=installed)fence.gameObject.SetActive(installed);
    }
    BoxCollider HitBuilding(string id,Vector3 position,Vector3 size,float rotation)
    {
        var o=new GameObject(id);o.transform.SetParent(exterior);o.transform.position=position;
        o.transform.rotation=Quaternion.Euler(0,rotation,0);
        var box=o.AddComponent<BoxCollider>();box.size=size;box.center=Vector3.up*(size.y*.5f);
        return box;
    }

    internal void SetSection(int building,int level,float cut)
    {
        startSection=section;
        targetSection=CompleteCampus;
        if(building!=0){targetSection[building-1]=cut;targetSection.z=level<3?2:level==3?1:0;}
        sectionTravel=sectionBuilding!=building?0:1;
        sectionBuilding=building;
        CampusSound.SetLocation(building!=0);
        if(sectionTravel==1)ApplySection(targetSection);
    }

    void ApplySection(Vector4 value)
    {
        section=value;
        Shader.SetGlobalVector("_CampusSectionCuts",value);
        for(int i=0;i<buildingHits.Length;i++){
            float height=Mathf.Min(value[i],i==0?CampusArchitecture.MainRoof:4.7f);
            foreach(var box in buildingHits[i]){
                var size=box.size;size.y=height;box.size=size;box.center=Vector3.up*(height*.5f);
            }
        }
    }

    internal void Home()=>Frame(new Vector3(-1,1.8f,4.2f),Mathf.Max(17.5f,22f/Cam.aspect),25,42);
    internal void OpenProjects()=>projects.Open();
    internal void ShowTitleView()
    {
        bool wide=CampusSession.WideMenu;
        float angle=23+Mathf.Sin(Time.time*.14f)*.65f;
        const float elevation=26;
        var rotation=Quaternion.Euler(elevation,angle,0);
        float size=Mathf.Max(22,(wide?39f:21f)/Cam.aspect);
        var center=new Vector3(-2,2,5);
        if(wide)center-=rotation*Vector3.right*(size*Cam.aspect*.42f);
        else center-=rotation*Vector3.up*(size*.13f);
        cameraTravel=1;focus=center;yaw=angle;pitch=elevation;
        Cam.orthographicSize=size;lastAspect=Cam.aspect;
        ApplyCamera();
    }
    public void Frame(Vector3 target,float orthoSize,float angle,float elevation)
    {
        startFocus=focus;targetFocus=target;
        startLens=new Vector3(Cam.orthographicSize,yaw,pitch);
        targetLens=new Vector3(orthoSize,yaw+Mathf.DeltaAngle(yaw,angle),elevation);
        cameraTravel=0;
    }

    internal void FrameImmediately(Vector3 target,float orthoSize,float angle,float elevation){
        cameraTravel=1;
        focus=target;yaw=angle;pitch=elevation;Cam.orthographicSize=orthoSize;ConstrainCamera();
    }

    void UpdateFraming()
    {
        if(!CampusSession.Running)return;
        if(sectionTravel<1){
            sectionTravel=Mathf.Min(1,sectionTravel+Time.unscaledDeltaTime/SectionSeconds);
            var next=Vector4.Lerp(startSection,targetSection,Mathf.SmoothStep(0,1,sectionTravel));
            next.z=sectionTravel>.55f?targetSection.z:startSection.z;
            ApplySection(next);
        }
        if(cameraTravel>=1)return;
        cameraTravel=Mathf.Min(1,cameraTravel+Time.unscaledDeltaTime/CameraSeconds);
        float u=Mathf.SmoothStep(0,1,cameraTravel);
        var lens=Vector3.Lerp(startLens,targetLens,u);
        focus=Vector3.Lerp(startFocus,targetFocus,u);
        Cam.orthographicSize=lens.x;yaw=lens.y;pitch=lens.z;
        ConstrainCamera();
    }
    void ApplyCamera(){
        var rotation=Quaternion.Euler(pitch,yaw,0);
        Cam.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*130,rotation);
    }
    void ConstrainCamera()
    {
        lastAspect=Cam.aspect;
        var rotation=Quaternion.Euler(pitch,yaw,0);
        Vector3 Flat(Vector3 axis){
            var forward=rotation*Vector3.forward;
            return axis-forward*(axis.y/forward.y);
        }
        var u=Flat(rotation*Vector3.right)*Cam.aspect;
        var v=Flat(rotation*Vector3.up);
        float sx=Mathf.Abs(u.x)+Mathf.Abs(v.x),sz=Mathf.Abs(u.z)+Mathf.Abs(v.z);
        const float west=-48,east=55,south=-54,north=59;
        Cam.orthographicSize=Mathf.Min(Cam.orthographicSize,(east-west)*.5f/sx,(north-south)*.5f/sz);
        var ground=Flat(focus);
        float rx=sx*Cam.orthographicSize,rz=sz*Cam.orthographicSize;
        focus.x+=Mathf.Clamp(ground.x,west+rx,east-rx)-ground.x;
        focus.z+=Mathf.Clamp(ground.z,south+rz,north-rz)-ground.z;
        ApplyCamera();
    }
    Vector3 Ground(Vector2 screen){
        var ray=Cam.ScreenPointToRay(screen);
        return ray.GetPoint(((floors.IsInside?floors.FloorSpace.Height:0)-ray.origin.y)/ray.direction.y);
    }
    void Anchor(Vector2 before,Vector2 after,float zoom,float turn){
        cameraTravel=1;
        var at=Ground(before);Cam.orthographicSize=Mathf.Clamp(Cam.orthographicSize*zoom,floors.IsInside?1.7f:2.3f,Mathf.Max(67,48/Cam.aspect));
        if(CampusOptions.Rotate)yaw+=turn*CampusOptions.Sensitivity;ApplyCamera();focus+=at-Ground(after);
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
        if(dragging || !allowPick || SectionMoving || Hud(p))return;
        var ray=Cam.ScreenPointToRay(p);
        bool hitBuilding=Physics.Raycast(ray,out var hit,Cam.farClipPlane,1<<8);
        int building=hitBuilding?(hit.collider.name=="2"?2:1):0;
        float distance=hitBuilding?hit.distance:float.PositiveInfinity;
        if(floors.TryPickFloor(p,ray,building,distance) || CampusStudentCards.TryPick(Cam,p))return;
        if(projects.TryOpen(ray,distance)){floors.Exit(false);return;}
        if(building!=0)floors.Enter(building);
    }
    void Update(){
        if(CampusSession.AtTitle){ShowTitleView();return;}
        UpdateFraming();
        if(!Mathf.Approximately(lastAspect,Cam.aspect)){ConstrainCamera();floors.RefitFloor();}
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
            if(Mathf.Abs(wheel)>.001f && !Hud(p))Anchor(p,p,Mathf.Exp(-Mathf.Clamp(wheel,-4,4)*.13f*CampusOptions.Sensitivity),0);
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
            Pin(new Vector3(-.6f,CampusArchitecture.MainRoof+.25f,4),"I  ·  Корпус",1,88,s);
            Pin(new Vector3(CampusPassage.CenterX,5.1f,20),"II  ·  Корпус",2,92,s);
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
        float bw=Mathf.Min(510,w-12),bx=(w-bw)/2,by=h-57;
        CampusUI.Fill(new Rect(bx+1,by+3,bw,48),new Color(.06f,.10f,.15f,.24f),11);
        CampusPalette.Tile(new Rect(bx,by,bw,52),CampusPalette.Navy);
        float step=(bw-8)/5;
        Rect Cell(int i)=>new Rect(bx+4+step*i,by+3,step,46);
        if(CampusPalette.Nav(Cell(0),CampusIcon.College,"Кампус",CampusPalette.Mint,!onProjects)){if(onProjects)projects.Dismiss();if(floors.IsInside)floors.Exit();else Home();CampusSound.Play("tap");}
        if(CampusPalette.Nav(Cell(1),CampusIcon.Projects,"Проекты",CampusPalette.Sun,onProjects)){if(onProjects)projects.Dismiss();else projects.Open();}
        if(CampusPalette.Nav(Cell(2),CampusIcon.Staff,"Ректорат",CampusPalette.Violet)){if(onProjects)projects.Dismiss();floors.ToggleStaff();}
        if(CampusPalette.Nav(Cell(3),CampusIcon.Broom,"Службы",CampusPalette.Peach)){if(onProjects)projects.Dismiss();CampusServices.Show();}
        if(CampusPalette.Nav(Cell(4),CampusIcon.Guide,w<430?"Справка":"Справочник",CampusPalette.Mint)){if(onProjects)projects.Dismiss();floors.ToggleGuide();}
    }
}
