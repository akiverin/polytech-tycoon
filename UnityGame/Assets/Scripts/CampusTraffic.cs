using UnityEngine;

// The rails and road follow the diagonal bank at the west entrance.
internal sealed class CampusTraffic : MonoBehaviour
{
    readonly Transform[] vehicles=new Transform[3];
    readonly float[] positions={8,-45,-6};
    readonly float[] speeds={2.2f,2.2f,-1.8f};
    const float Slope=.16f;
    static Vector3 Road(float z,float lane)=>new Vector3(-23+Slope*z+lane,.10f,z);
    static float Heading=>Mathf.Atan(Slope)*Mathf.Rad2Deg;

    void Start()
    {
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        var rails=new CampusPropMesh();
        foreach(float side in new[]{-.45f,.45f}){
            rails.Box(side,0,0,.074f,.014f,185,"424952");
            rails.Box(side,.011f,0,.031f,.012f,185,"A6ADAA");
        }
        var track=rails.Build(transform,"Колея трамвая",ink,Road(0,-.96f));
        track.localRotation=Quaternion.Euler(0,Heading,0);
        for(int i=0;i<vehicles.Length;i++){
            bool tram=i==2;
            vehicles[i]=Carriage(tram,i).Build(transform,tram?"Трамвай":"Рейсовый автобус",ink,Vector3.zero);
            vehicles[i].localRotation=Quaternion.Euler(0,Heading+(tram?180:0),0);
            Place(i);
        }
    }

    static CampusPropMesh Carriage(bool tram,int variant)
    {
        var car=new CampusPropMesh();
        string body=tram?"B54E40":variant==0?"2E7D80":"4C6687";
        const string ink="283940", ivory="F1DEAB", glass="527C88";
        float length=tram?5.9f:4.15f;
        car.Box(0,.30f,0,1.14f,.34f,length-.23f,ink);
        car.Box(0,.58f,0,1.39f,.49f,length,body);
        car.Box(0,1.04f,0,1.34f,.51f,length-.06f,ivory);
        car.Box(0,1.35f,0,1.34f,.13f,length-.12f,body);
        car.Box(0,1.46f,0,1.20f,.1f,length-.26f,ivory);
        int bays=tram?9:6;
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<bays;i++){
                float pitch=(length-.23f)/bays,z=(i+.5f)*pitch-(length-.23f)/2;
                bool door=side==1 && (i==1 || i==bays-1);
                car.Box(side*.673f,door?.83f:1.04f,z,.034f,door?.91f:.42f,pitch-.055f,ink);
                car.Box(side*.70f,1.08f,z,.012f,.28f,pitch-.12f,glass);
                car.Box(side*.712f,1.16f,z+.035f,.008f,.075f,pitch*.45f,"9BC0BE");
                if(door)car.Box(side*.718f,.84f,z,.008f,.85f,.035f,ivory);
            }
            foreach(float z in new[]{length*-.31f,length*.31f}){
                car.Box(side*.627f,.21f,z,.12f,.34f,.43f,ink);
                car.Box(side*.695f,.21f,z,.026f,.16f,.20f,"979C92");
            }
            car.Box(side*.49f,.65f,length*.5f,.21f,.12f,.035f,"FFE8A2");
            car.Box(side*.49f,.65f,-length*.5f,.17f,.11f,.035f,"EB7353");
        }
        car.Box(0,1.05f,length*.5f,1.17f,.42f,.04f,ink);
        car.Box(0,1.03f,length*.5f+.026f,1.02f,.23f,.016f,glass);
        car.Box(0,1.22f,length*.5f+.024f,.50f,.08f,.021f,"E8BA65");
        car.Box(0,1.55f,-.5f,.75f,.14f,.92f,"7D8D8B");
        if(tram){
            // Hinged roof pickup and contact bar, open space inside the diamond.
            Vector3 apex=new Vector3(0,2.08f,.63f);
            foreach(float side in new[]{-.11f,.11f}){
                Vector3 p=apex+Vector3.right*side;
                foreach(float end in new[]{-.39f,.39f}){
                    Vector3 elbow=new Vector3(side,1.83f,.63f+end);
                    Vector3 bottom=new Vector3(side,1.55f,.63f);
                    var edge=new Vector3(0,.032f,0);
                    car.Face(new Color32(56,60,63,255),bottom,elbow,elbow+edge,bottom+edge);
                    car.Face(new Color32(56,60,63,255),elbow,p,p+edge,elbow+edge);
                }
            }
            car.Box(0,2.10f,.63f,.73f,.045f,.06f,ink);
        }
        return car;
    }

    void Place(int i)=>vehicles[i].localPosition=Road(positions[i],i==2?-.96f:.93f);
    void Update()
    {
        for(int i=0;i<vehicles.Length;i++){
            positions[i]=Mathf.Repeat(positions[i]+speeds[i]*Time.deltaTime+88f,176f)-88f;
            Place(i);
        }
    }
}
