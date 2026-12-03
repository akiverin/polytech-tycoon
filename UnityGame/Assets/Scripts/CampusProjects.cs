using System.Globalization;
using UnityEngine;

internal sealed class CampusProjects : MonoBehaviour
{
    internal static readonly Vector3 Park=new Vector3(23,0,34);
    internal static readonly Vector3 Circuit=new Vector3(33,0,16.5f);
    static CampusProjects instance;
    internal static bool Blocked=>instance && (instance.open || instance.closed==Time.frameCount);
    static readonly CultureInfo Russian=CultureInfo.GetCultureInfo("ru-RU");
    static readonly string[] Tabs={"Парк","Спорт","Рыбалка","Яхты","Полигон"};
    static readonly string[] Titles={"Прогулочный парк","Спортплощадка","Рыболовный клуб","Яхт-клуб","Испытательный полигон"};
    static readonly Color32[] Accents={CampusPalette.Mint,CampusPalette.Peach,new Color32(137,214,255,255),CampusPalette.Violet,CampusPalette.Sun};
    static readonly CampusIcon[] Icons={CampusIcon.Tree,CampusIcon.Ball,CampusIcon.Fish,CampusIcon.Sail,CampusIcon.RaceCar};
    static readonly string[][] Upgrades={
        new[]{"Дорожки и первые скамейки","Читальная беседка и места для отдыха","Клумбы и новые посетители","В парке открыты все зоны отдыха"},
        new[]{"Разметка, покрытие и ворота","Тренажёры и тренировочный инвентарь","Трибуна, табло и освещение","Площадка готова к соревнованиям"},
        new[]{"Деревянный причал и места для рыбалки","Домик с прокатом снастей","Навес и дополнительные места","Клуб полностью обустроен"},
        new[]{"Понтон и первая яхта","Прокат и усиленная команда","Регаты и новые возможности флота","Вложение в автоматический спуск","Автоматический спуск работает"},
        new[]{"Трасса и учебный болид","Боксы и электрокар","Трибуна, табло и третий прототип","Инженерный центр полностью оснащён"}
    };
    CampusWorld world;
    AcademicState state;
    CampusRecreation recreation;
    CampusMarina marina;
    bool open;
    CampusVenue selection;
    internal static bool MarinaVisible=>instance && instance.open && instance.selection==CampusVenue.Marina;
    int closed=-1,parkTier=-1,circuitTier=-1;
    readonly Transform[] park=new Transform[3], track=new Transform[3], cars=new Transform[3];
    Transform closedPark,closedTrack;
    CampusActor[] walkers;
    Material ink;

    internal void Init(CampusWorld view,AcademicState game)
    {
        instance=this;world=view;state=game;
        ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        BuildPark();BuildTrack();recreation=new CampusRecreation(transform,ink);Sync();
    }

    internal static bool KeepTree(float x,float z,int kind)
    {
        if(Mathf.Abs(x-Circuit.x)<10.3f && Mathf.Abs(z-Circuit.z)<6.6f)return false;
        if(kind<8 && Mathf.Abs(x-Park.x)<4.2f && Mathf.Abs(z-Park.z)<4.2f)return false;
        if(Mathf.Abs(x-CampusRecreation.Court.x)<5.4f && Mathf.Abs(z-CampusRecreation.Court.z)<4.15f)return false;
        if(Mathf.Abs(x-CampusRecreation.Fishing.x-1f)<3.35f && Mathf.Abs(z-CampusRecreation.Fishing.z-1.6f)<2.57f)return false;
        return true;
    }

    static Vector3 Loop(float a,float x,float z,float y)=>new Vector3(Mathf.Cos(a)*x,y,Mathf.Sin(a)*z);
    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static void Ring(CampusPropMesh mesh,float rx,float rz,float width,float y,string dark,string light,bool racing=false)
    {
        const int n=48;
        for(int i=0;i<n;i++){
            float alpha=2*Mathf.PI*i/n,beta=2*Mathf.PI*(i+1)/n;
            mesh.Face(Paint(i%3==0?light:dark),Loop(alpha,rx+width,rz+width,y),Loop(beta,rx+width,rz+width,y),
                Loop(beta,rx-width,rz-width,y),Loop(alpha,rx-width,rz-width,y));
            if(!racing)continue;
            string curb=(i/2)%2==0?"E7D7AE":"B4513C";
            foreach(float side in new[]{-1f,1f}){
                float margin=width*side;
                mesh.Face(Paint(curb),Loop(alpha,rx+margin+.15f,rz+margin+.15f,y+.014f),Loop(beta,rx+margin+.15f,rz+margin+.15f,y+.014f),
                    Loop(beta,rx+margin-.15f,rz+margin-.15f,y+.014f),Loop(alpha,rx+margin-.15f,rz+margin-.15f,y+.014f));
            }
        }
    }
    static void Sign(CampusPropMesh mesh,float x,float y,float z,string[] pixels,string panel,string accent)
    {
        float width=pixels[0].Length*.075f+.22f,height=pixels.Length*.075f+.16f;
        mesh.Box(x,y,z,width,height,.09f,panel);
        mesh.Box(x,y+height*.5f,z,width+.04f,.046f,.109f,"738784");
        for(int row=0;row<pixels.Length;row++)
            for(int col=0;col<pixels[row].Length;col++)
                if(pixels[row][col]!='.')
                    mesh.Box(x+(col-(pixels[row].Length-1)*.5f)*.075f,y+((pixels.Length-1)*.5f-row)*.075f,z-.048f,.072f,.072f,.013f,accent);
    }

    Transform ProjectSite(Vector3 origin,bool engineering)
    {
        var lot=new CampusPropMesh();
        const string steel="596763",timber="A17B5B",paper="DCC09A";
        string[] leaf={"..XX.",".XXX.","XXXXX","..X..","..X.."};
        string[] wrench={"...X.","..XX.","..XX.",".XXX.","XX..."};
        for(int i=-2;i<=2;i++){
            float x=i*.49f;
            lot.Box(x,.36f,.25f,.044f,.53f,.125f,steel);
            lot.Box(x,.58f,.25f,.091f,.035f,.138f,"7D8B7D");
        }
        lot.Box(0,.34f,.25f,2.13f,.106f,.087f,engineering?"B77559":timber);
        lot.Box(0,.47f,.25f,2.13f,.074f,.093f,paper);
        lot.Box(0,.50f,-.21f,.075f,.81f,.104f,steel);
        lot.Box(0,.093f,-.21f,.22f,.13f,.24f,"8B9380");
        Sign(lot,0,.92f,-.21f,engineering?wrench:leaf,engineering?"674F48":"486861",paper);
        return lot.Build(transform,engineering?"Участок будущего полигона":"Участок прогулочного парка",ink,origin);
    }

    void BuildPark()
    {
        closedPark=ProjectSite(Park,false);
        var clearing=new CampusPropMesh();
        Ring(clearing,3.55f,3.25f,.62f,.108f,"A18D73","B79774");
        Ring(clearing,3.55f,3.25f,.52f,.121f,"C8AD83","DBC298");
        foreach(float side in new[]{-1f,1f}){
            float margin=side*.50f;
            Ring(clearing,3.55f+margin,3.25f+margin,.038f,.134f,"B5A285","E7D0A7");
            clearing.Place(new Vector3(side*4.74f,0,.64f),Quaternion.Euler(0,side*-88,0));
            clearing.Box(0,.082f,.16f,2.16f,.18f,1.14f,"B5A68B");
            clearing.Box(0,.174f,.16f,2.12f,.023f,1.10f,"C8B99D");
            CampusBenches.Append(clearing,0,.182f,0);
            clearing.Place(Vector3.zero,Quaternion.identity);
            clearing.Box(side*1.21f,.54f,-2.61f,.28f,.91f,.28f,"858271");
            clearing.Box(side*1.21f,1.32f,-2.61f,.124f,2.45f,.156f,"425955");
            clearing.Box(side*1.21f,2.55f,-2.61f,.20f,.072f,.23f,"718582");
            // Thin stainless inlays lift the dark uprights from the trees.
            clearing.Box(side*1.21f+.026f,1.68f,-2.694f,.015f,1.49f,.011f,"8B9385");
        }
        for(int i=0;i<46;i++){
            float angle=i*2.39996f,offset=(i%7-3)*.14f;
            var p=Loop(angle,3.55f+offset,3.25f+offset,.131f);
            clearing.Box(p.x,p.y,p.z,.075f+(i%4)*.03f,.008f,.075f,i%3==0?"D28952":i%3==1?"E6C795":"AC946F");
        }
        clearing.Box(0,2.37f,-2.61f,2.61f,.48f,.142f,"3A605A");
        clearing.Box(-.56f,2.42f,-2.692f,.89f,.080f,.02f,"E7CF9B");
        clearing.Box(-.37f,2.29f,-2.692f,1.31f,.031f,.02f,"99B099");
        Sign(clearing,.80f,2.37f,-2.70f,new[]{"..X..",".XXX.","XXXXX",".XXX.","..X.."},"46645C","F2C878");
        clearing.Box(0,.134f,-2.80f,1.97f,.025f,1.13f,"C8B29A");
        for(int i=0;i<5;i++)clearing.Box(0,.150f,-3.26f+i*.24f,1.98f,.009f,.023f,"A29279");
        park[0]=clearing.Build(transform,"Вход в прогулочный парк",ink,Park);

        var pavilion=new CampusPropMesh();
        pavilion.Box(0,.125f,0,3.13f,.23f,2.80f,"64746E");
        pavilion.Box(0,.185f,-1.52f,1.68f,.18f,.31f,"9AA398");
        for(int row=0;row<14;row++){
            float z=-1.24f+row*.19f;
            pavilion.Box(0,.268f,z,3.16f,.055f,.179f,row%4==0?"A97956":"C7996C");
            pavilion.Box((row%3-1)*.34f,.298f,z+.052f,1.13f,.008f,.015f,"DFAD78");
        }
        foreach(float x in new[]{-1.43f,1.43f})foreach(float z in new[]{-1.13f,1.13f}){
            pavilion.Box(x,1.38f,z,.19f,2.28f,.19f,"3D5655");
            pavilion.Box(x+.066f,1.48f,z-.035f,.055f,1.95f,.102f,"728078");
            pavilion.Box(x,.347f,z,.28f,.14f,.28f,"839087");
        }
        foreach(float z in new[]{-1.14f,1.14f}){
            pavilion.Box(0,2.47f,z,3.28f,.17f,.17f,"425E5C");
            pavilion.Box(0,2.44f,z+.092f,2.64f,.027f,.032f,"C7A96E");
        }
        for(int i=0;i<13;i++){
            float x=-1.56f+i*.26f;
            pavilion.Box(x,2.60f,0,.148f,.115f,2.79f,i%3==0?"A77251":"C39261");
            pavilion.Box(x,2.665f,0,.11f,.016f,2.68f,"E5B683");
        }
        for(int i=0;i<7;i++){
            float x=-1.22f+i*.40f;
            pavilion.Box(x,1.38f,1.14f,.073f,1.82f,.071f,"688079");
        }
        CampusBenches.Append(pavilion,0,.29f,-.21f);
        for(int side=-1;side<=1;side+=2){
            pavilion.Box(side*1.15f,.49f,.78f,.36f,.42f,.42f,"57726B");
            pavilion.Box(side*1.15f,.70f,.78f,.40f,.051f,.47f,"8D9A83");
            pavilion.Box(side*1.15f,.82f,.78f,.24f,.22f,.33f,"728950");
            pavilion.Box(side*1.15f+.067f,.95f,.75f,.15f,.095f,.19f,"A5A757");
        }
        park[1]=pavilion.Build(transform,"Читальная беседка",ink,Park);

        var garden=new CampusPropMesh();
        foreach(float center in new[]{-1.28f,1.28f}){
            garden.Box(center,.227f,0,1.57f,.44f,.84f,"A0795F");
            garden.Box(center,.456f,0,1.50f,.056f,.80f,"654F3B");
            foreach(float side in new[]{-1f,1f}){
                garden.Box(center,.468f,side*.405f,1.64f,.065f,.075f,"CC9A76");
                garden.Box(center+side*.785f,.468f,0,.073f,.065f,.85f,"CC9A76");
            }
            for(int i=0;i<18;i++){
                float x=center-.62f+i%6*.243f,z=-.26f+i/6*.24f,h=.17f+(i%4)*.06f;
                garden.Box(x,.50f+h*.5f,z,.047f,h,.049f,"646F46");
                garden.Box(x-.06f,.556f,z,.13f,.041f,.062f,"87935A");
                garden.Box(x+.043f,.596f,z+.021f,.118f,.038f,.070f,"A5A15B");
                garden.Box(x,.52f+h,z,.12f,.069f,.124f,i%3==0?"F2B056":i%3==1?"B85E62":"D47856");
                garden.Box(x,.56f+h,z,.047f,.020f,.055f,"F5D080");
            }
        }
        park[2]=garden.Build(transform,"Клумбы и злаки",ink,Park+new Vector3(0,0,4.0f));
        walkers=new CampusActor[7];
        for(int i=0;i<walkers.Length;i++)
           walkers[i]=CampusSprites.Student(park[0],CampusSprites.LookCount-1-i,Park,1.24f+(i%3)*.08f);
    }

    void BuildTrack()
    {
        closedTrack=ProjectSite(Circuit,true);
        var asphalt=new CampusPropMesh();
        Ring(asphalt,8.0f,4.64f,1.37f,.125f,"4B575D","505B61",true);
        Ring(asphalt,9.43f,6.07f,.060f,.135f,"707476","858986");
        Ring(asphalt,6.40f,3.04f,.068f,.128f,"69716D","80877B");
        for(int i=0;i<24;i++){
            float a=2*Mathf.PI*i/24,b=a+.073f;
            asphalt.Face(Paint("AAB3A7"),Loop(a,8.01f,4.65f,.14f),Loop(b,8.01f,4.65f,.14f),
                Loop(b,7.99f,4.63f,.14f),Loop(a,7.99f,4.63f,.14f));
        }
        for(int i=0;i<94;i++){
            float a=i*2.39996f,offset=(i%13-6)*.17f;
            Vector3 p=Loop(a,8+offset,4.64f+offset,.131f);
            asphalt.Box(p.x,p.y,p.z,.062f+(i%3)*.035f,.008f,.062f,i%5==0?"687174":"414C54");
        }
        for(int i=0;i<8;i++){
            float x=(i-3.5f)*.25f;
            asphalt.Box(x,.145f,-4.64f,.19f,.018f,2.04f,"EAE4BE");
            for(int j=0;j<6;j++)asphalt.Box(x,.166f,-5.62f+j*.38f,.19f,.01f,.17f,(i+j)%2==0?"303C48":"EAE4BE");
        }
        for(int i=0;i<11;i++){
            float x=i*.62f-3.1f;
            asphalt.Box(x,.28f,6.35f,.48f,.41f,.49f,i%2==0?"B4513C":"E7D7AE");
            asphalt.Box(x,.52f,6.35f,.42f,.07f,.52f,i%2==0?"D96F4B":"F3DDA7");
        }
        // Stacked rubber walls on the braking side read in silhouette.
        for(int i=0;i<10;i++){
            float x=-5.85f+i*.48f,z=-1.15f-Mathf.Sqrt(i*.188f);
            for(int layer=0;layer<2;layer++){
                asphalt.Box(x,.197f+layer*.145f,z,.42f,.13f,.41f,layer==0?"323943":"4A5358");
                asphalt.Box(x,.270f+layer*.145f,z,.30f,.022f,.29f,"3A4349");
            }
        }
        asphalt.Box(3.76f,.83f,1.49f,.096f,1.48f,.119f,"495D61");
        Sign(asphalt,3.76f,1.55f,1.49f,new[]{".X..X.","XX.XX.","XXXXX.",".X..X."},"344653","FFCC83");
        var path=new CampusPropMesh();
        for(int i=0;i<12;i++)
            path.Box(0,.075f,6.4f+i*.48f,1.32f,.07f,.44f,i%3==0?"C4A87C":"D5B992");
        path.Build(transform,"Дорожка к инженерному участку",ink,Circuit);
        track[0]=asphalt.Build(transform,"Испытательный полигон",ink,Circuit);
        var pits=new CampusPropMesh();
        for(int i=0;i<3;i++){
            float x=-2.2f+i*2.15f;
            string stripe=i==0?"D98D51":i==1?"609C93":"B9786A";
            pits.Box(x,.19f,0,1.97f,.24f,2.58f,"908775");
            pits.Box(x,.896f,1.12f,1.77f,1.28f,.135f,"6C7976");
            pits.Box(x,1.58f,0,1.89f,.16f,2.38f,"405B60");
            pits.Box(x,1.535f,-1.23f,1.90f,.094f,.066f,stripe);
            for(int j=0;j<7;j++)pits.Box(x,1.674f,-1.05f+.35f*j,1.82f,.022f,.151f,j%2==0?"678082":"526B70");
            foreach(float side in new[]{-1f,1f}){
                pits.Box(x+side*.84f,.926f,-1.02f,.092f,1.30f,.11f,"383E4B");
                pits.Box(x+side*.77f,.319f,-.58f,.052f,.025f,.69f,stripe);
                pits.Box(x+side*.82f,1.19f,0,.079f,.062f,2.08f,"697D7F");
            }
            pits.Box(x,.474f,.60f,1.48f,.32f,.35f,"354E55");
            pits.Box(x,.653f,.59f,1.56f,.056f,.43f,"B19A77");
            pits.Box(x-.43f,.743f,.59f,.26f,.13f,.21f,stripe);
            pits.Box(x+.41f,.825f,.64f,.35f,.31f,.066f,"333F4C");
            pits.Box(x+.41f,.864f,.602f,.25f,.157f,.014f,"9BC2B1");
            pits.Box(x,1.40f,-1.117f,.24f,.37f,.11f,stripe);
            for(int j=0;j<=i;j++)
                pits.Box(x,.31f+.064f*j,.877f,.48f,.037f,.14f,"A07B58");
        }
        track[1]=pits.Build(transform,"Пит-лейн учебной команды",ink,Circuit);
        var stand=new CampusPropMesh();
        for(int i=0;i<4;i++){
            float z=.3f*i;
            stand.Box(0,.22f+.12f*i,z,3.7f,.28f+.24f*i,.31f,"526769");
            for(int seat=0;seat<8;seat++){
                float x=(seat-3.5f)*.48f;
                stand.Box(x,.392f+.24f*i,z,.43f,.074f,.279f,i%2==0?"A98258":"C49A65");
                stand.Box(x,.447f+.24f*i,z+.104f,.43f,.097f,.058f,i%2==0?"BD9866":"D4AF78");
            }
        }
        stand.Box(0,1.48f,1.25f,3.93f,.58f,.13f,"35445F");
        stand.Box(0,1.50f,1.173f,3.66f,.43f,.033f,"263949");
        for(int i=0;i<7;i++){
            float x=-1.6f+i*.49f;
            for(int j=0;j<3;j++)
                stand.Box(x,1.399f+j*.094f,1.145f,.14f,.041f,.020f,j!=1?"D9C789":"A5C9AE");
            stand.Box(x+.086f,1.50f,1.145f,.028f,.19f,.021f,"D9C789");
        }
        foreach(float side in new[]{-1f,1f}){
            stand.Box(side*1.98f,.79f,.54f,.076f,1.15f,1.45f,"4C6264");
            stand.Box(side*2.02f,1.39f,.50f,.069f,.066f,1.49f,"81938D");
            stand.Box(side*2.03f,1.66f,1.15f,.087f,1.06f,.12f,"485C61");
        }
        for(int i=0;i<7;i++){
            float x=(i-3)*.65f;
            stand.Box(x,2.11f,1.11f,.59f,.055f,.53f,i%2==0?"667F82":"577375");
            stand.Box(x,2.13f,.836f,.58f,.041f,.042f,"A1AA91");
        }
        track[2]=stand.Build(transform,"Трибуна и табло",ink,Circuit+new Vector3(0,0,7.0f));
        string[] colors={"D4904A","3D9395","BF5344"};
        for(int i=0;i<cars.Length;i++){
            var car=new CampusPropMesh();
            car.Box(0,.193f,0,.68f,.16f,1.46f,"303C46");
            car.Box(0,.29f,0,i==1?.84f:.75f,.235f,1.54f,colors[i]);
            car.Box(0,.377f,.64f,.59f,.092f,.27f,colors[i]);
            car.Box(0,.432f,.45f,.13f,.03f,.47f,"F5D99A");
            car.Box(0,.321f,.768f,.49f,.049f,.035f,"364852");
            car.Box(0,.324f,-.773f,.56f,.062f,.034f,"685153");
            car.Box(0,.511f,-.18f,.48f,.123f,.61f,"384658");
            if(i==1){
                car.Box(0,.626f,-.29f,.54f,.237f,.61f,"4F8E8B");
                car.Box(0,.621f,.025f,.43f,.14f,.037f,"82AAA1");
                car.Box(0,.752f,-.29f,.47f,.041f,.49f,"A3BAA5");
            }else{
                car.Box(0,.604f,-.39f,.37f,.13f,.23f,"485665");
                car.Box(0,.554f,.095f,.42f,.12f,.077f,"83A9A7");
            }
            if(i==2){
                car.Box(0,.63f,-.69f,.70f,.057f,.23f,"EBBA7F");
                for(int side=-1;side<=1;side+=2)
                    car.Box(side*.28f,.547f,-.67f,.047f,.179f,.048f,"495969");
            }
            foreach(float x in new[]{-.42f,.42f})foreach(float z in new[]{-.48f,.46f}){
                car.Box(x,.23f,z,.21f,.31f,.33f,"29343B");
                car.Box(x*1.27f,.23f,z,.036f,.16f,.17f,"7C8B83");
                car.Box(x*1.31f,.238f,z,.026f,.057f,.06f,"C5BEA2");
                car.Box(x*.88f,.405f,z,.20f,.065f,.37f,colors[i]);
            }
            cars[i]=car.Build(transform,new[]{"Учебный болид «Гайка»","Электрокар «Искра»","Прототип «Выдра»"}[i],ink,Circuit);
            CampusVehicleLights.Car(cars[i],.26f,.78f,.36f,2.6f);
        }
    }
    void Sync()
    {
        parkTier=state.parkLevel;circuitTier=state.engineeringLevel;
        closedPark.gameObject.SetActive(parkTier==0);
        closedTrack.gameObject.SetActive(circuitTier==0);
        for(int i=0;i<3;i++){
            park[i].gameObject.SetActive(i<parkTier);
            track[i].gameObject.SetActive(i<circuitTier);
            cars[i].gameObject.SetActive(i<circuitTier);
        }
        for(int i=0;i<walkers.Length;i++)walkers[i].gameObject.SetActive(i<parkTier*2+1);
    }
    void Update()
    {
        if(open && lastViewport!=Viewport)Select(selection);
        if(state==null)return;
        if(open && Input.GetKeyDown(KeyCode.Escape))Close();
        if(state.engineeringLevel!=circuitTier || state.parkLevel!=parkTier)Sync();
        bool leisure=LeisureOutside();
        recreation.Update(state,world.Cam,leisure);
        if(parkTier>0){
            for(int i=0;i<walkers.Length && i<parkTier*2+1;i++){
                float a=Time.time*(.15f+(i%2)*.018f)+i*2.3f;
                var walker=walkers[i];
                walker.gameObject.SetActive(leisure);
                if(!leisure)continue;
                if(i<2){
                    walker.transform.position=Park+new Vector3(i==0?-1.7f:1.7f,.39f,2.42f);
                    walker.SetSeated(false,(int)Time.time,Vector3.back);walker.Activity="Отдыхает в парке";
                }else{
                    var p=Park+Loop(a,3.53f+(i%2)*.19f,3.30f,.13f);
                    CampusCommute.Step(walker,p,"Гуляет в парке",world.Cam,true);
                }
            }
        }
        state.DispatchDueTrial();
        double due=state.trialReturn;
        bool running=due>0;
        float progress=running?1-Mathf.Clamp01((float)(due-CampusClock.OpenSeconds)/AcademicState.TrialDuration):0;
        for(int i=0;i<circuitTier;i++){
            float a=progress*Mathf.PI*4-i*.64f;
            cars[i].position=Circuit+Loop(a,8.0f-i*.40f,4.64f-i*.32f,.145f);
            cars[i].rotation=Quaternion.Euler(0,Mathf.Atan2(-8*Mathf.Sin(a),4.64f*Mathf.Cos(a))*Mathf.Rad2Deg,0);
        }
        if(running && due<=CampusClock.OpenSeconds)state.CompleteTrial();
    }
    bool LeisureOutside()
    {
        float minute=(float)(CampusClock.CampusMinutes%1440);
        if(minute<505 || minute>1260)return false;
        if(state.ClassroomCount==0)return true;
        if(state.TimetableRunning && minute>=AcademicState.GroupEndMinute(0))return true;
        foreach(int start in AcademicState.TimetableStarts)
            if(minute>=start && minute<start+90)return false;
        return true;
    }

    internal static void OpenMarina()
    {
        if(instance)instance.Open(CampusVenue.Marina);
    }
    internal void Open()=>Open(selection);

    static readonly Bounds[] VenuePlots={
        new(Park+Vector3.up*1.1f,new Vector3(8.7f,2.4f,8.7f)),
        new(CampusRecreation.Court+Vector3.up*1.1f,new Vector3(10.9f,2.4f,8.2f)),
        new(CampusRecreation.Fishing+new Vector3(.5f,.85f,.55f),new Vector3(7.7f,1.9f,5.1f)),
        new(new Vector3(6.6f,.60f,-12.1f),new Vector3(6.6f,2.1f,9.0f)),
        new(Circuit+new Vector3(0,1.0f,.35f),new Vector3(19.1f,2.5f,14.4f))
    };

    internal bool TryOpen(Ray ray,float obstruction)
    {
        int found=-1;
        for(int i=0;i<VenuePlots.Length;i++)
            if(VenuePlots[i].IntersectRay(ray,out float distance) && distance<obstruction){
                found=i;obstruction=distance;
            }
        if(found<0)return false;
        Open((CampusVenue)found);
        return true;
    }

    void Open(CampusVenue venue)
    {
        open=true;Select(venue);CampusSound.Play("tap");
    }

    Vector2 lastViewport,inspectorScroll;
    static Vector2 Viewport=>new Vector2(Screen.width,Screen.height)/CampusOptions.InterfaceScale;
    // Keep the shared controls only when they fit above the project inspector.
    internal static bool ShowHud=>instance && instance.open && Viewport.y>=371;
    internal static void LeaveForTasks(){if(instance && instance.open)instance.Close();}

    void Select(CampusVenue venue)
    {
        selection=venue;lastViewport=Viewport;
        var target=venue switch{
            CampusVenue.Circuit=>Circuit,CampusVenue.Court=>CampusRecreation.Court,
            CampusVenue.Fishing=>CampusRecreation.Fishing+new Vector3(0,0,-1.7f),
            CampusVenue.Marina=>new Vector3(6.6f,0,-15.0f),_=>Park
        };
        float size=venue switch{
            CampusVenue.Circuit=>Mathf.Max(8.7f,11.2f/world.Cam.aspect),
            CampusVenue.Court=>Mathf.Max(6,7.3f/world.Cam.aspect),
            CampusVenue.Fishing=>Mathf.Max(5.35f,4.75f/world.Cam.aspect),
            CampusVenue.Marina=>Mathf.Max(8,10.6f/world.Cam.aspect),
            _=>Mathf.Max(6.0f,5.25f/world.Cam.aspect)
        };
        const float elevation=47;
        // Look back toward the university so the rear wing cannot hide the field.
        float angle=venue==CampusVenue.Court?159:21;
        float scale=CampusOptions.InterfaceScale,w=Screen.width/scale,h=Screen.height/scale;
        Rect sheet=Sheet(w,h);
        var rotation=Quaternion.Euler(elevation,angle,0);
        if(sheet.x>w*.45f)target+=rotation*Vector3.right*(sheet.width/w*size*world.Cam.aspect);
        else target-=rotation*Vector3.up*(Mathf.Min(.53f,(h-sheet.y)/h)*size);
        world.Frame(target+Vector3.up*.62f,size,angle,elevation);
    }

    void Close(){open=false;closed=Time.frameCount;}
    internal void Dismiss()=>Close();

    static Rect Sheet(float w,float h)
    {
        bool side=w>=560 && w>h*1.25f;
        float width=side?Mathf.Min(352,w*.47f):Mathf.Min(412,w-12);
        float height=Mathf.Min(222,h-63);
        return new Rect(side?w-width-8:(w-width)*.5f,h-59-height,width,height);
    }
    internal static string Cash(int amount)=>amount.ToString("N0",Russian)+" ₽";

    void OnGUI()
    {
        if(!open || CampusOptions.Blocked)return;
        float scale=CampusOptions.InterfaceScale,w=Screen.width/scale,h=Screen.height/scale;
        var prev=GUI.matrix;int depth=GUI.depth;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-60;
        if(ShowHud)world.DrawCampusHeader(w,true);
        var r=Sheet(w,h);
        float width=r.width;
        const float height=222;
        bool scroll=r.height<height;
        if(scroll)width-=16;
        CampusPalette.Tile(r,CampusPalette.Paper);GUI.BeginGroup(r);
        if(scroll)inspectorScroll=GUI.BeginScrollView(new Rect(0,0,r.width,r.height),inspectorScroll,new Rect(0,0,width,height));
        CampusPalette.Tile(new Rect(0,0,width,43),CampusPalette.Navy);
        CampusPalette.Icon(new Rect(7,4,33,33),CampusIcon.Projects);
        CampusUI.Label(new Rect(43,3,width-189,34),width>=334?"Проекты кампуса":"Проекты",18,CampusPalette.Paper,true);
        var transit=new Rect(width-141,6,98,30);
        if(CampusUI.Button(transit,"Транспорт",CampusPalette.Mint,CampusPalette.Navy,12)){
            Close();CampusTransitPanel.Open();
            if(scroll)GUI.EndScrollView();
            GUI.EndGroup();GUI.matrix=prev;GUI.depth=depth;
            return;
        }
        if(CampusUI.Button(new Rect(width-37,6,30,30),"×",CampusPalette.Teal,CampusPalette.Paper,18))Close();

        float step=(width-12)/Tabs.Length;
        for(int i=0;i<Tabs.Length;i++){
            var rect=new Rect(6+step*i,42,step-1,42);
            if(CampusPalette.Nav(rect,Icons[i],Tabs[i],Accents[i],(int)selection==i)){
                Select((CampusVenue)i);CampusSound.Play("tap");
            }
        }
        DrawProject(width,height);
        if(scroll)GUI.EndScrollView();
        GUI.EndGroup();
        world.DrawCampusDock(w,h,true);
        GUI.matrix=prev;GUI.depth=depth;
    }

    void DrawProject(float width,float height)
    {
        int idx=(int)selection,tier=state.VenueTier(selection);
        int max=selection==CampusVenue.Marina?AcademicState.YachtMaxLevel:3;
        Color accent=Accents[idx];
        float titleY=85;
        CampusPalette.Icon(new Rect(9,titleY,34,34),Icons[idx]);
        CampusUI.Label(new Rect(48,titleY,width-146,23),Titles[idx],16,CampusPalette.Navy,true);
        var badge=new Rect(width-89,titleY+1,78,20);
        CampusUI.Fill(badge,tier==0?CampusUI.Soft:accent,4);
        CampusUI.Label(badge,tier==0?"Закрыто":tier+" из "+max,12,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        CampusPalette.Progress(new Rect(49,titleY+23,Mathf.Min(95,width*.25f),5),(float)tier/max,max);
        if(selection==CampusVenue.Marina){
            if(!marina)marina=world.GetComponent<CampusMarina>();
            if(marina)marina.DrawProject(width,height,Upgrades[idx][Mathf.Clamp(tier,0,max)]);
            return;
        }

        CampusUI.Label(new Rect(13,titleY+34,width-26,19),selection==CampusVenue.Circuit && tier==3?"Автозаезды без взноса · 09:00, 13:00, 17:00":Upgrades[idx][Mathf.Clamp(tier,0,max)],13,CampusPalette.Quiet);
        bool unlocked=state.VenueReady(selection);
        string info=unlocked?ProjectEffect(tier):selection==CampusVenue.Circuit?
            "Ур. 4, обученный педагог и оборудование 2/3":"Доступно с уровня 2";
        CampusUI.Label(new Rect(13,titleY+54,width-26,17),info,width<330?11:12,CampusPalette.Teal,true);
        if(selection==CampusVenue.Circuit && tier>0)DrawTrial(new Rect(9,height-66,width-18,27));
        else if((selection==CampusVenue.Fishing || selection==CampusVenue.Court) && tier>0){
            string status=CampusClock.Raining?"В дождь занятий нет":
                LeisureOutside()?"Открыто для студентов":"Студенты придут на перемене";
            CampusUI.Label(new Rect(13,titleY+73,width-26,17),status,12,CampusPalette.Quiet);
        }
        if(selection==CampusVenue.Circuit && tier==3){
            bool owned=state.circuitDispatchBought;
            bool available=owned || state.CanAfford(AcademicState.DispatchPrice);
            string label=owned?(state.AutomaticTrials?"Приостановить автозаезды":"Возобновить автозаезды"):
                "Автозаезды · "+Cash(AcademicState.DispatchPrice);
            if(CampusUI.Button(new Rect(9,height-38,width-18,32),label,available?CampusPalette.Sun:CampusUI.Soft,CampusPalette.Navy,14) &&
                available && state.ConfigureDispatch())CampusSound.Play(owned?"tap":"upgrade");
            return;
        }
        int cost=state.VenueCost(selection);
        bool buy=unlocked && cost>0 && state.CanAfford(cost) && (selection!=CampusVenue.Circuit || state.trialReturn<=0);
        string action=cost<0?"Максимальный уровень":(tier==0?"Открыть · ":"Улучшить · ")+Cash(cost);
        if(CampusUI.Button(new Rect(9,height-38,width-18,32),action,buy?CampusPalette.Sun:CampusUI.Soft,CampusPalette.Navy,14) &&
            buy && state.BuildProject(selection)){
            Sync();CampusSound.Play("upgrade");
        }
    }

    string ProjectEffect(int tier)
    {
        int comfort=selection==CampusVenue.Court?7:selection==CampusVenue.Fishing?6:5;
        if(selection==CampusVenue.Circuit)
            return "Заездов сегодня: "+state.TodayTrials+" / "+state.TrialLimit+"  ·  Всего: "+state.engineeringTrials;
        return "Довольство: +"+tier*comfort+(tier<3?"  ·  Затем +"+(tier+1)*comfort:"");
    }

    void DrawTrial(Rect rect)
    {
        string run=state.trialReturn>0?"Идёт заезд  ·  "+Mathf.CeilToInt((float)(state.trialReturn-CampusClock.OpenSeconds))+" с":
            state.TodayTrials>=state.TrialLimit?"Лимит на сегодня исчерпан":
            state.AutomaticTrials?"Авто · следующий старт с "+(9+state.TodayTrials*4)+":00":
            !state.CanRunTrial?"Заезды с 08:36 до 21:00":"Заезд −45 000 ₽  ·  Контракт +"+Cash(state.TrialAward);
        bool ready=!state.AutomaticTrials && state.CanRunTrial && state.CanAfford(45000);
        if(CampusUI.Button(rect,run,ready?CampusPalette.Teal:CampusUI.Soft,
            ready?CampusPalette.Paper:CampusPalette.Quiet,12)&&ready&&state.StartTrial())CampusSound.Play("bell");
    }
}
