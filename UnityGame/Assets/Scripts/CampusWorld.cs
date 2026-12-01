using UnityEngine;

public sealed class CampusWorld : MonoBehaviour
{
    public static Font Typeface {get; private set;}
    public Camera Cam { get; private set; }
    public static Camera ActiveCamera { get; private set; }
    CampusFloors floors;
    Transform exterior;
    Vector3 focus;
    float yaw,pitch;
    Vector2 press,previous;
    bool dragging,rotating,multi,help,allowPick;
    int previousTouches, firstFinger, secondFinger;
    Vector2 lastA,lastB;
    GUIStyle text,small,button;
    static readonly Color paper=new Color32(255,244,218,255),ink=new Color32(43,65,57,255);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(!FindFirstObjectByType<CampusWorld>())new GameObject("Polytech Tycoon").AddComponent<CampusWorld>();
    }
    void Awake()
    {
        Typeface=Resources.Load<Font>("Fonts/PTSans-Regular");
        Application.targetFrameRate=45;QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=0;
        var view=new GameObject("Камера кампуса");Cam=view.AddComponent<Camera>();view.tag="MainCamera";ActiveCamera=Cam;
        Cam.orthographic=true;Cam.nearClipPlane=.1f;Cam.farClipPlane=350;Cam.clearFlags=CameraClearFlags.SolidColor;
        Cam.allowHDR=false;Cam.allowMSAA=false;Cam.transparencySortMode=TransparencySortMode.Orthographic;
        exterior=new GameObject("Осенний кампус").transform;CampusGround.Build(exterior);
        exterior.gameObject.AddComponent<CampusLife>();
        HitBuilding("1",new Vector3(-6.5f,4.7f,2.7f),new Vector3(12.7f,9.55f,4.8f),-21);
        HitBuilding("1",new Vector3(5.3f,4.7f,4.7f),new Vector3(11.9f,9.55f,4.9f),4);
        HitBuilding("2",new Vector3(-1.6f,2.1f,20),new Vector3(21,4.7f,4.2f),0);
        HitBuilding("2",new Vector3(-1.6f,2.1f,13.65f),new Vector3(4,4.7f,8.6f),0);
        foreach(var part in exterior.GetComponentsInChildren<Transform>())part.gameObject.layer=8;
        floors=gameObject.AddComponent<CampusFloors>();ShowExterior(true);
    }
    void HitBuilding(string id,Vector3 position,Vector3 size,float rotation)
    {
        var o=new GameObject(id);o.transform.SetParent(exterior);o.transform.position=position;
        o.transform.rotation=Quaternion.Euler(0,rotation,0);o.AddComponent<BoxCollider>().size=size;
    }
    public void ShowExterior(bool visible)
    {
        // The walking schedule keeps running while the player inspects a classroom.
        Cam.cullingMask=visible?(1<<8):1;help=false;
        Cam.backgroundColor=visible?new Color32(179,188,153,255):new Color32(224,215,193,255);
        if(visible)Home();
    }
    void Home()=>Frame(new Vector3(-1,1.8f,4.2f),Mathf.Max(17.5f,22f/Cam.aspect),25,42);
    void Waterfront()=>Frame(new Vector3(-5.3f,1,-4.9f),Mathf.Max(5.8f,7.3f/Cam.aspect),21,31);
    public void Frame(Vector3 target,float orthoSize,float angle,float elevation){
        focus=target;yaw=angle;pitch=elevation;Cam.orthographicSize=orthoSize;ApplyCamera();
    }
    void ApplyCamera(){
        var rotation=Quaternion.Euler(pitch,yaw,0);
        Cam.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*130,rotation);
    }
    Vector3 Ground(Vector2 screen){
        var ray=Cam.ScreenPointToRay(screen);
        return ray.origin+ray.direction*(-ray.origin.y/ray.direction.y);
    }
    void Anchor(Vector2 before,Vector2 after,float zoom,float turn){
        var at=Ground(before);Cam.orthographicSize=Mathf.Clamp(Cam.orthographicSize*zoom,2.3f,Mathf.Max(67,48/Cam.aspect));
        yaw+=turn;ApplyCamera();focus+=at-Ground(after);
        focus.x=Mathf.Clamp(focus.x,-55,55);focus.z=Mathf.Clamp(focus.z,-50,60);ApplyCamera();
    }
    bool Hud(Vector2 p)=>p.y<65 || p.y>Screen.height-60 || help;
    void Begin(Vector2 p){press=previous=p;dragging=false;allowPick=!Hud(p);}
    void Drag(Vector2 p){
        if(!allowPick && !floors.IsInside)return;
        if((p-press).sqrMagnitude>20)dragging=true;
        if(dragging){if(rotating)Anchor(previous,previous,1,(previous.x-p.x)*.32f);else Anchor(previous,p,1,0);}
        previous=p;
    }
    void End(Vector2 p){
        if(!dragging&&allowPick&&!floors.IsInside&&Physics.Raycast(Cam.ScreenPointToRay(p),out var hit))
            floors.Enter(hit.collider.name=="2"?2:1);
    }
    void Update(){
        int n=Input.touchCount;
        if(n>=2){
            var a=Input.GetTouch(0);var b=Input.GetTouch(1);
            if(a.fingerId>b.fingerId){var temp=a;a=b;b=temp;}
            if(previousTouches>=2 && a.fingerId==firstFinger && b.fingerId==secondFinger &&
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
            if(Mathf.Abs(wheel)>.001f)Anchor(p,p,Mathf.Exp(-Mathf.Clamp(wheel,-4,4)*.13f),0);
        }
        previousTouches=n;
        if(!floors.IsInside && Input.GetKeyDown(KeyCode.Escape)){if(help)help=false;else Home();}
    }
    static void Plate(Rect r,Color color){
        var prev=GUI.color;GUI.color=ink;GUI.DrawTexture(new Rect(r.x+1,r.y+2,r.width,r.height),Texture2D.whiteTexture);
        GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=color;GUI.DrawTexture(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),Texture2D.whiteTexture);GUI.color=prev;
    }
    bool Button(Rect r,string caption){
        Plate(r,paper);return GUI.Button(r,caption,button);
    }
    void Pin(Vector3 loc,string caption,int id,float width){
        var p=Cam.WorldToScreenPoint(loc);if(p.z<0||p.y<58||p.y>Screen.height-58)return;
        if(Button(new Rect(p.x-width/2,Screen.height-p.y-19,width,21),caption))floors.Enter(id);
    }
    void OnGUI(){
        if(!floors||floors.IsInside)return;
        if(text==null){
            text=new GUIStyle(GUI.skin.label){font=Typeface,fontStyle=FontStyle.Bold,fontSize=14,padding=new RectOffset(0,0,0,0)};
            text.normal.textColor=ink;
            small=new GUIStyle(text){fontStyle=FontStyle.Normal,fontSize=11};
            button=new GUIStyle(small){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        }
        var w=Screen.width;var h=Screen.height;
        Plate(new Rect(12,12,151,43),paper);GUI.Label(new Rect(22,16,136,18),"Polytech Tycoon",text);
        GUI.Label(new Rect(22,35,138,16),floors.Role,small);
        Plate(new Rect(w-105,12,93,30),paper);
        GUI.Label(new Rect(w-99,13,81,27),floors.Balance.ToString("N0")+" ₽",button);
        if(Cam.orthographicSize>7.5f){
            Pin(new Vector3(-.6f,9.85f,4),"Корпус I",1,65);
            Pin(new Vector3(-2,5.1f,20),"Корпус II",2,69);
        }
        if(Button(new Rect(12,h-44,103,30),"Набережная"))Waterfront();
        if(Button(new Rect(122,h-44,70,30),"Кампус"))Home();
        if(Button(new Rect(w-47,h-44,32,30),"?"))help=!help;
        if(help){
            var r=new Rect(w-249,h-138,234,84);Plate(r,paper);
            GUI.Label(new Rect(r.x+9,r.y+6,219,39),"Перетаскивание — обзор. Щипок или колесо — масштаб. Два пальца или Shift — поворот.",small);
            if(Button(new Rect(r.x+8,r.y+48,115,26),"Авторы графики") && !string.IsNullOrEmpty(Application.absoluteURL))
                Application.OpenURL(new System.Uri(new System.Uri(Application.absoluteURL),"ArtCredits.txt").ToString());
        }
    }
}
