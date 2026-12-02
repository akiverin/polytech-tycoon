using UnityEngine;

// Two low parking bays leave the forecourt, original steps and accessibility ramp open.
internal static class CampusCycleParking
{
    const string Metal="32454C", Edge="576F70", Light="9BA795", Rubber="2C3438";
    static readonly Vector2Int[] WheelEdge={
        new(8,-3),new(8,3),new(7,3),new(7,5),new(5,5),new(5,7),new(3,7),new(3,8),
        new(-3,8),new(-3,7),new(-5,7),new(-5,5),new(-7,5),new(-7,3),new(-8,3),new(-8,-3),
        new(-7,-3),new(-7,-5),new(-5,-5),new(-5,-7),new(-3,-7),new(-3,-8),
        new(3,-8),new(3,-7),new(5,-7),new(5,-5),new(7,-5),new(7,-3)
    };
    static readonly string[] BikePaint={"699D8C","B66D45","7D8AA8"};
    static readonly string[] ScooterPaint={"529A91","D5A65A","6475AC","B5735C"};

    internal static void Build(Transform parent,Shader shader)
    {
        var ink=new Material(shader);
        BuildBay(parent,ink,new Vector3(-3.80f,.074f,-2.36f),true);
        BuildBay(parent,ink,new Vector3(4.57f,.074f,-2.49f),false);

        var connection=new CampusPropMesh();
        connection.Box(0,-.013f,0,1.66f,.028f,1.58f,"9F9F8E");
        for(int i=0;i<5;i++){
            float z=-.62f+i*.31f;
            connection.Box(0,.006f,z,1.62f,.010f,.294f,i%2==0?"BDAF91":"C8BA9A");
            connection.Box((i%2==0?1:-1)*.34f,.013f,z,.026f,.004f,.289f,"AE9E82");
            connection.Box(-.77f,.013f,z,.055f,.006f,.295f,"DDCBA4");
            connection.Box(.77f,.013f,z,.055f,.006f,.295f,"DDCBA4");
        }
        connection.Build(parent,"Мощёный подход к главному входу",ink,new Vector3(-.72f,.079f,-4.41f));
    }

    static void BuildBay(Transform parent,Material ink,Vector3 position,bool bicycle)
    {
        var display=new CampusPropMesh();
        string[] colors=bicycle?BikePaint:ScooterPaint;
        float spacing=bicycle?.68f:.50f;
        float width=colors.Length*spacing+.18f;
        string marking=bicycle?"80B3A2":"D6B47A";
        display.Box(0,.004f,0,width,.006f,1.61f,bicycle?"596B65":"68675D");
        display.Box(0,.009f,-.791f,width+.02f,.004f,.038f,marking);
        display.Box(0,.009f,.791f,width+.02f,.004f,.038f,marking);
        for(int side=-1;side<=1;side+=2)
            display.Box(side*width*.50f,.010f,0,.033f,.006f,1.61f,marking);
        for(int i=0;i<=colors.Length;i++){
            float edge=(i-colors.Length*.5f)*spacing;
            display.Box(edge,.011f,-.59f,.031f,.005f,.32f,marking);
        }
        display.Box(0,.11f,.37f,width-.13f,.073f,.091f,Metal);
        display.Box(0,.146f,.37f,width-.17f,.021f,.078f,Edge);
        for(int i=0;i<colors.Length;i++){
            float x=(i-(colors.Length-1)*.5f)*spacing;
            Loop(display,x+(bicycle?.21f:.16f),bicycle);
            if(bicycle)Bike(display,x,colors[i]);
            else Scooter(display,x,colors[i]);
        }
        BayMarker(display,-width*.50f+.13f,.63f,bicycle,marking);
        display.Build(parent,bicycle?"Велопарковка · три стойки":"Электросамокаты · четыре док-станции",ink,position)
            .GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
    }

    static void Loop(CampusPropMesh mesh,float x,bool bicycle)
    {
        float height=bicycle?.48f:.28f,z=.40f;
        mesh.Box(x,.029f,z,.106f,.046f,.31f,Metal);
        mesh.Box(x,height*.5f,z-.12f,.054f,height,.061f,Metal);
        mesh.Box(x,height*.5f,z+.12f,.054f,height,.061f,Metal);
        mesh.Box(x,height-.022f,z,.061f,.065f,.270f,Edge);
        mesh.Box(x,height+.012f,z,.046f,.013f,.219f,Light);
    }

    static void Bike(CampusPropMesh mesh,float x,string paint)
    {
        const float radius=.218f,wheelbase=.96f;
        Vector3 rear=new(x,radius+.013f,-wheelbase*.5f),front=new(x,radius+.013f,wheelbase*.5f);
        Wheel(mesh,rear,radius,.045f,true);
        Wheel(mesh,front,radius,.045f,true);
        Vector3 crank=new(x,.242f,-.032f),saddle=new(x,.565f,-.19f),head=new(x,.584f,.348f);
        Beam(mesh,rear,saddle,.030f,paint);
        Beam(mesh,rear,crank,.035f,Edge);
        Beam(mesh,saddle,crank,.047f,paint);
        Beam(mesh,saddle,head,.039f,paint);
        Beam(mesh,crank,head,.055f,paint);
        Beam(mesh,front,head,.036f,paint);
        Beam(mesh,head,new(x,.699f,.33f),.034f,Metal);
        mesh.Box(x,.586f,-.209f,.115f,.047f,.217f,"3E3C38");
        mesh.Box(x,.613f,-.221f,.094f,.014f,.166f,"78654F");
        mesh.Box(x,.708f,.33f,.361f,.032f,.037f,Metal);
        for(int side=-1;side<=1;side+=2){
            mesh.Box(x+side*.151f,.713f,.334f,.067f,.036f,.063f,Edge);
            mesh.Box(x+side*.056f,.246f,-.031f,.074f,.046f,.096f,Metal);
        }
        mesh.Box(x,.547f,.39f,.070f,.060f,.065f,Edge);
        mesh.Box(x,.552f,.428f,.056f,.044f,.017f,"E7D7AA");
        mesh.Box(x,.493f,-.591f,.057f,.044f,.032f,"A65244");
        Mudguard(mesh,rear,radius+.017f,.068f,Metal);
        Mudguard(mesh,front,radius+.017f,.068f,Metal);
    }

    static void Scooter(CampusPropMesh mesh,float x,string paint)
    {
        const float radius=.101f;
        Vector3 rear=new(x,.116f,-.47f),front=new(x,.116f,.46f);
        Wheel(mesh,rear,radius,.061f,false);
        Wheel(mesh,front,radius,.061f,false);
        Mudguard(mesh,rear,radius+.012f,.083f,Metal);
        Mudguard(mesh,front,radius+.012f,.083f,paint);
        mesh.Box(x,.135f,-.075f,.132f,.069f,.73f,Metal);
        mesh.Box(x,.166f,-.092f,.151f,.025f,.65f,paint);
        mesh.Box(x,.186f,-.118f,.116f,.019f,.55f,Rubber);
        for(int i=0;i<5;i++)
            mesh.Box(x,.197f,-.33f+i*.104f,.105f,.006f,.017f,Edge);
        Beam(mesh,new(x,.164f,.28f),new(x,.299f,.423f),.057f,paint);
        Beam(mesh,new(x,.191f,.461f),new(x,.824f,.365f),.054f,paint);
        mesh.Box(x,.82f,.365f,.331f,.032f,.041f,Metal);
        mesh.Box(x,.845f,.369f,.115f,.04f,.074f,Metal);
        mesh.Box(x,.866f,.369f,.063f,.011f,.039f,"8AC0AF");
        mesh.Box(x,.772f,.407f,.064f,.052f,.033f,"E9DAB0");
        mesh.Box(x,.22f,-.48f,.075f,.023f,.031f,"C9694F");
    }

    static void Beam(CampusPropMesh mesh,Vector3 start,Vector3 end,float thickness,string color)
    {
        var delta=end-start;
        mesh.Place((start+end)*.5f,Quaternion.FromToRotation(Vector3.forward,delta));
        mesh.Box(0,0,0,thickness,thickness,delta.magnitude+.015f,color);
        mesh.Place(Matrix4x4.identity);
    }

    static void Wheel(CampusPropMesh mesh,Vector3 center,float radius,float thickness,bool spokes)
    {
        Color tire=new Color32(38,42,45,255),wall=new Color32(51,58,58,255),
            rim=new Color32(134,145,131,255);
        Vector3 Point(Vector2Int p,float scale,float x)
            =>center+new Vector3(x,p.y*radius*scale/8,p.x*radius*scale/8);
        float side=thickness*.5f;
        float inner=spokes?.70f:.45f;
        for(int i=0;i<WheelEdge.Length;i++){
            var a=WheelEdge[i];var b=WheelEdge[(i+1)%WheelEdge.Length];
            mesh.Face(tire,Point(a,1,-side),Point(a,1,side),Point(b,1,side),Point(b,1,-side));
            mesh.Face(wall,Point(a,1,side),Point(a,inner,side),Point(b,inner,side),Point(b,1,side));
            mesh.Face(tire,Point(a,1,-side),Point(a,inner,-side),Point(b,inner,-side),Point(b,1,-side));
            // Step the rim just inside the tire so its silhouette never becomes coplanar.
            mesh.Face(rim,Point(a,inner+.07f,.012f),Point(a,inner-.04f,.012f),
                Point(b,inner-.04f,.012f),Point(b,inner+.07f,.012f));
            mesh.Face(rim,Point(a,inner+.07f,-.012f),Point(a,inner-.04f,-.012f),
                Point(b,inner-.04f,-.012f),Point(b,inner+.07f,-.012f));
        }
        if(spokes){
            Beam(mesh,center+new Vector3(0,-radius*.68f,0),center+new Vector3(0,radius*.68f,0),.014f,Light);
            Beam(mesh,center+new Vector3(0,-radius*.43f,-radius*.52f),center+new Vector3(0,radius*.43f,radius*.52f),.012f,Edge);
            Beam(mesh,center+new Vector3(0,-radius*.43f,radius*.52f),center+new Vector3(0,radius*.43f,-radius*.52f),.012f,Light);
        }
        mesh.Box(center.x,center.y,center.z,thickness+.015f,radius*.65f,radius*.65f,Edge);
        mesh.Box(center.x,center.y,center.z,thickness+.022f,radius*.18f,radius*.18f,Light);
    }

    static void Mudguard(CampusPropMesh mesh,Vector3 center,float radius,float width,string color)
    {
        mesh.Box(center.x,center.y+radius*.98f,center.z,width,.033f,radius*.69f,color);
        for(int side=-1;side<=1;side+=2){
            mesh.Box(center.x,center.y+radius*.87f,center.z+side*radius*.42f,width,.052f,radius*.23f,color);
            mesh.Box(center.x,center.y+radius*.74f,center.z+side*radius*.59f,width,.061f,radius*.15f,color);
        }
    }

    static void BayMarker(CampusPropMesh mesh,float x,float z,bool bicycle,string paint)
    {
        mesh.Box(x,.075f,z,.132f,.14f,.127f,Metal);
        mesh.Box(x,.41f,z,.065f,.72f,.062f,Metal);
        mesh.Box(x,.748f,z,.390f,.311f,.076f,Metal);
        mesh.Box(x,.753f,z-.042f,.342f,.263f,.018f,paint);
        string[] symbol=bicycle?new[]{"...##..","..##.#.","##.####","#.#.#.#","###.###"}:
            new[]{".....##","....##.","....#..","...##..","#####..","#...#.."};
        for(int row=0;row<symbol.Length;row++){
            for(int col=0;col<symbol[row].Length;col++){
                if(symbol[row][col]=='.')continue;
                mesh.Box(x+(col-3)*.035f,.753f+((symbol.Length-1)*.5f-row)*.035f,z-.054f,.034f,.034f,.009f,Metal);
            }
        }
    }
}
