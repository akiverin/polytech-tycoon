using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The berth faces the water. Local +Z points towards the bow.
public sealed class CampusMarina : MonoBehaviour
{
    static CampusMarina instance;
    CampusFloors floors;
    CampusWorld world;
    Transform pier, sailboat, pennant, wake;
    CampusActor skipper, passenger;
    readonly Transform[] extensions=new Transform[3];
    readonly Vector3 berth=new Vector3(6.6f,-.21f,-12.1f);
    Material palette;
    bool opened, sailing;
    int modelTier=-1, closedFrame=-1;
    float elapsed;
    string notice="";
    const float Duration=20f;
    public static bool Opened => instance && (instance.opened || instance.closedFrame==Time.frameCount);

    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    // Batches furniture, coloured planks and canvas into one mesh per moving assembly.
    sealed class Model
    {
        readonly List<Vector3> pos=new();readonly List<int> tris=new();readonly List<Color32> colors=new();
        public void Face(Color color,params Vector3[] points){
            int first=pos.Count;foreach(var p in points){pos.Add(p);colors.Add(color);}
            for(int i=1;i<points.Length-1;i++){tris.Add(first);tris.Add(first+i);tris.Add(first+i+1);}
        }
        public void Box(float x,float y,float z,float w,float h,float d,string tint){
            Color c=Paint(tint);float a=w/2,b=h/2,e=d/2;
            Vector3 P(int sx,int sy,int sz)=>new Vector3(x+a*sx,y+b*sy,z+e*sz);
            Face(c,P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1));
            Face(c*.82f,P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1));
            Face(c*.93f,P(-1,-1,1),P(-1,1,1),P(1,1,1),P(1,-1,1));
            Face(c*.66f,P(-1,-1,-1),P(-1,1,-1),P(-1,1,1),P(-1,-1,1));
            Face(c*.74f,P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1));
        }
        public Transform Build(Transform parent,string name,Material material,Vector3 position){
            var obj=new GameObject(name);obj.layer=8;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
            var mesh=new Mesh{name=name};mesh.SetVertices(pos);mesh.SetTriangles(tris,0);mesh.SetColors(colors);mesh.RecalculateBounds();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;return obj.transform;
        }
    }

    public void Init(Transform exterior,CampusFloors game,CampusWorld view){
        instance=this;floors=game;world=view;palette=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        var dock=new Model();
        for(int i=0;i<14;i++)dock.Box(i*.22f,.01f,0,.205f,.16f,.92f,i%3==0?"B6855C":"CAA379");
        foreach(float x in new[]{.1f,2.7f})foreach(float z in new[]{-.45f,.45f})dock.Box(x,.08f,z,.13f,.61f,.13f,"50645C");
        pier=dock.Build(exterior,"Понтон яхт-клуба",palette,new Vector3(4.8f,0,-10.75f));
        var hut=new Model();hut.Box(0,.65f,0,1.42f,1.3f,.93f,"287677");hut.Box(0,1.43f,0,1.7f,.17f,1.22f,"F5D7A7");
        hut.Box(0,.9f,-.475f,1.1f,.53f,.05f,"273E46");hut.Box(.06f,.64f,-.62f,1.41f,.09f,.33f,"E7BB7A");
        for(int i=0;i<7;i++)hut.Box(-.72f+i*.24f,1.31f,-.62f,.23f,.16f,.34f,i%2==0?"E8925A":"F5DEB7");
        extensions[0]=hut.Build(exterior,"Касса регаты",palette,new Vector3(4.95f,.08f,-6.95f));
        var rack=new Model();for(int i=0;i<5;i++){rack.Box(i*.18f,.52f,0,.05f,.85f,.06f,"C49158");rack.Box(i*.18f,.92f,0,.13f,.28f,.07f,i%2==0?"EF9C4B":"D76950");}
        rack.Box(.36f,.59f,0,1.15f,.12f,.25f,"416C68");extensions[1]=rack.Build(pier,"Стойка вёсел",palette,new Vector3(2,.16f,.2f));
        var boat=new Model();
        Vector3[] rim={new(-.37f,.33f,-1.23f),new(.37f,.33f,-1.23f),new(.49f,.33f,-.58f),new(.45f,.33f,.42f),new(.24f,.33f,1.0f),new(0,.33f,1.42f),new(-.24f,.33f,1.0f),new(-.45f,.33f,.42f),new(-.49f,.33f,-.58f)};
        boat.Face(Paint("E8C697"),rim);
        for(int i=0;i<rim.Length;i++){var a=rim[i];var b=rim[(i+1)%rim.Length];Vector3 A(Vector3 v,float y,float t)=>new Vector3(v.x*t,y,v.z*t);
            boat.Face(Paint(i>4?"E6DFBA":"F8F1D9"),a,b,A(b,.22f,.98f),A(a,.22f,.98f));
            boat.Face(Paint(i>4?"256668":"367F86"),A(a,.22f,.98f),A(b,.22f,.98f),A(b,-.05f,.69f),A(a,-.05f,.69f));}
        boat.Box(0,.345f,-.52f,.54f,.03f,.71f,"443F36");
        foreach(float z in new[]{-.72f,-.35f})boat.Box(0,.385f,z,.62f,.075f,.125f,"C7935C");
        boat.Box(0,1.43f,.13f,.061f,2.22f,.061f,"735D47");boat.Box(.075f,.67f,-.29f,.07f,.067f,1.18f,"9F7652");
        Vector3 top=new(0,2.43f,.13f),aft=new(.13f,.72f,-.90f),basePt=new(0,.78f,.1f);
        Vector3 q=Vector3.Lerp(top,aft,.63f),r=Vector3.Lerp(top,basePt,.63f),q2=Vector3.Lerp(top,aft,.74f),r2=Vector3.Lerp(top,basePt,.74f);
        boat.Face(Paint("FFF0CD"),top,q,r);boat.Face(Paint("D9684A"),q,q2,r2,r);boat.Face(Paint("F6D7A1"),q2,aft,basePt,r2);
        boat.Face(Paint("FFF5DA"),new(.01f,2.06f,.17f),new(.03f,.71f,1.21f),new(.10f,.81f,.31f));
        sailboat=boat.Build(exterior,"Швертбот · Ласточка",palette,berth);
        var flag=new Model();flag.Face(Paint("E85943"),Vector3.zero,new Vector3(.02f,-.12f,0),new Vector3(.04f,-.064f,-.36f));
        pennant=flag.Build(sailboat,"Вымпел",palette,new Vector3(0,2.54f,.13f));
        var foam=new Model();foreach(float sign in new[]{-1f,1f})for(int i=0;i<4;i++)foam.Box(sign*(.26f+i*.12f),-.085f,-1.28f-i*.26f,.13f,.014f,.19f,"B9D7CC");
        wake=foam.Build(sailboat,"Кильватер",palette,Vector3.zero);
        extensions[2]=Instantiate(sailboat,exterior);extensions[2].name="Спортивный швертбот";extensions[2].localPosition=new Vector3(8.42f,-.20f,-11.92f);
        extensions[2].localScale=Vector3.one*.81f;extensions[2].localRotation=Quaternion.Euler(0,34,0);extensions[2].GetChild(1).gameObject.SetActive(false);
        skipper=Crew(10,"Студенческий шкипер",-.65f);
        passenger=Crew(13,"На прогулке с яхт-клубом",-.16f);
        passenger.gameObject.SetActive(false);
        SyncTier();
    }
    CampusActor Crew(int look,string activity,float z){
        var actor=CampusSprites.Student(sailboat,look,sailboat.position,.72f);
        actor.transform.localPosition=new Vector3(-.04f,.36f,z);actor.Activity=activity;actor.SetPose(5,0);
        return actor;
    }
    void SyncTier(){
        modelTier=floors.YachtLevel;
        for(int i=0;i<3;i++)extensions[i].gameObject.SetActive(modelTier>i);
        sailboat.gameObject.SetActive(modelTier>0);wake.gameObject.SetActive(sailing);
    }
    public void Open(){
        opened=true;notice="";world.Frame(new Vector3(4.0f,.65f,-9.6f),Mathf.Max(6,7.3f/world.Cam.aspect),20,34);
        CampusSound.Play("tap");
    }
    void Close(){opened=false;closedFrame=Time.frameCount;}
    void Update(){
        if(!pier)return;
        if(opened && Input.GetKeyDown(KeyCode.Escape))Close();
        if(modelTier!=floors.YachtLevel)SyncTier();
        if(modelTier==0)return;
        if(passenger.gameObject.activeSelf!=sailing)passenger.gameObject.SetActive(sailing);
        skipper.SetPose(5,(int)(Time.time*1.6f));passenger.SetPose(5,(int)(Time.time*1.55f+1));
        if(sailing && CampusClock.Raining){sailing=false;elapsed=0;wake.gameObject.SetActive(false);notice="Рейс завершён досрочно из-за дождя";}
        if(sailing){
            elapsed+=Time.deltaTime;
            if(elapsed>=Duration){sailing=false;wake.gameObject.SetActive(false);notice="Рейс завершён  ·  +"+Money(floors.PayYachtTrip())+"   ·   +"+(6+modelTier*3)+" довольства";}
        }
        float t=sailing?elapsed/Duration*2*Mathf.PI:0;
        var pos=berth+new Vector3(-5.4f*Mathf.Sin(t),.042f*Mathf.Sin(Time.time*1.72f),-3.1f*(1-Mathf.Cos(t)));
        sailboat.position=pos;float heading=Mathf.Atan2(-5.4f*Mathf.Cos(t),-3.1f*Mathf.Sin(t))*Mathf.Rad2Deg;
        sailboat.rotation=Quaternion.Euler(Mathf.Sin(Time.time*1.84f)*1.5f,heading,Mathf.Sin(Time.time*1.36f)*3.2f);
        pennant.localRotation=Quaternion.Euler(0,Mathf.Sin(Time.time*5)*13,0);
    }
    static string Money(int cash)=>cash.ToString("N0",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    void OnGUI(){
        if(!opened || CampusOptions.Blocked)return;
        var scale=CampusOptions.InterfaceScale;float w=Screen.width/scale,h=Screen.height/scale;
        float width=Mathf.Min(355,w-22);var r=new Rect(11,h-165,width,154);
        var m=GUI.matrix;var depth=GUI.depth;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-60;
        CampusUI.Fill(r,CampusUI.Cream,12);GUI.BeginGroup(r);
        CampusUI.Fill(new Rect(0,0,width,45),CampusUI.Ink,10);
        CampusUI.Label(new Rect(14,3,width-70,16),"БОЛЬШОЙ САДОВЫЙ ПРУД",10,CampusUI.Gold,true);
        CampusUI.Label(new Rect(13,17,width-62,26),"Яхт-клуб  /  "+modelTier+" ур.",19,CampusUI.Cream,true);
        if(CampusUI.Button(new Rect(width-38,8,29,29),"×",CampusUI.Green,CampusUI.Cream,19))Close();
        bool unlock=floors.UniversityLevel>=AcademicState.YachtUnlockLevel;
        string next=modelTier==0?"Понтон, касса и первый швертбот":modelTier==1?"Школа паруса и прокат инвентаря":modelTier==2?"Клубная регата и второй швертбот":"Клубная регата";
        CampusUI.Label(new Rect(13,49,width-25,21),next,14,CampusUI.Ink,true);
        var info=CampusClock.Raining?"Дождь над прудом · выход на воду закрыт":sailing?"Прогулка по пруду  ·  "+Mathf.CeilToInt(Duration-elapsed)+" с":notice!=""?notice:!unlock?"Доступно с уровня 2 университета":modelTier>0?"Доход за рейс  ·  "+Money(floors.YachtFare):"Откройте лодочную станцию на набережной";
        CampusUI.Label(new Rect(13,72,width-25,23),info,13,CampusUI.Green);
        var a=new Rect(10,106,(width-25)*.57f,37);var b=new Rect(a.xMax+5,106,width-a.xMax-15,37);
        int cost=floors.YachtPrice;bool buy=unlock && cost>0 && floors.Treasury>=cost && !sailing;
        string price=cost>0?(modelTier==0?"Открыть · ":"Улучшить · ")+Money(cost):"Макс. уровень";
        if(CampusUI.Button(a,price,buy?CampusUI.Green:CampusUI.Soft,buy?CampusUI.Cream:CampusUI.Ink,12) && buy && floors.ImproveYacht()){SyncTier();CampusSound.Play("upgrade");notice="";}
        bool canGo=modelTier>0 && !sailing && !CampusClock.Raining;
        if(CampusUI.Button(b,CampusClock.Raining?"Дождь":sailing?"В рейсе":"Начать рейс",canGo?CampusUI.Ink:CampusUI.Soft,canGo?CampusUI.Cream:CampusUI.Ink,13) && canGo){sailing=true;elapsed=0;wake.gameObject.SetActive(true);CampusSound.Play("bell");}
        GUI.EndGroup();GUI.matrix=m;GUI.depth=depth;
    }
}
