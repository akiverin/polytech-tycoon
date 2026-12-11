using UnityEngine;

internal static class CampusVehicleLights
{
    static readonly Color32 Warm=new(255,230,177,255);
    static readonly Color32 Tail=new(255,72,48,230);

    internal static void Street(Transform vehicle,bool tram)
    {
        var glow=new CampusRoadLightMesh();
        float front=tram?2.95f:2.075f;
        Color32 color=tram?new Color32(230,239,255,255):Warm;
        AddPairs(glow,.49f,.65f,front,tram?5.8f:5.25f,.104f,.058f,color);
        var sign=CampusTraffic.CabSign(tram);
        glow.Lens(0,sign.y,sign.z+.040f,
            tram?.094f:.235f,tram?.035f:.032f,new Color32(255,190,103,236));
        glow.Build(vehicle,"Пиксельные фары и габариты");
    }

    internal static void Car(Transform vehicle,float halfWidth,float halfLength,float height,float reach)
    {
        var glow=new CampusRoadLightMesh();
        AddPairs(glow,halfWidth,height,halfLength,reach,.084f,.049f,Warm);
        glow.Build(vehicle,"Пиксельные фары и габариты");
    }

    internal static void Boat(Transform vehicle)
    {
        var glow=new CampusRoadLightMesh();
        glow.Lens(-.32f,.242f,.62f,.043f,.045f,new Color32(255,99,69,235));
        glow.Lens(.32f,.242f,.62f,.043f,.045f,new Color32(119,255,158,235));
        glow.Lens(0,.26f,-1.24f,.034f,.038f,Warm);
        glow.Build(vehicle,"Навигационные огни");
    }

    static void AddPairs(CampusRoadLightMesh glow,float side,float y,float length,float reach,float width,float height,Color32 head)
    {
        float forward=length+.049f,rear=-length-.044f;
        for(int bank=-1;bank<=1;bank+=2){
            float x=bank*side;
            glow.Lens(x,y,forward,width*1.72f,height*1.90f,head,CampusRoadLightMesh.Kind.Halo);
            glow.Lens(x,y,forward+.004f,width,height,head);
            glow.Lens(x,y-.03f,rear,width,height*.90f,Tail);
            glow.RoadPatch(x,forward,x+bank*.18f,forward+reach,.138f,reach*.160f,
                CampusTraffic.VehicleGround,head,CampusRoadLightMesh.Kind.Beam);
            glow.RoadPatch(x,rear,x,rear-reach*.24f,.101f,reach*.062f,
                CampusTraffic.VehicleGround,Tail,CampusRoadLightMesh.Kind.Tail);
            // The broad road patch is grounded. This short sliver connects it to the lamp in mist.
            glow.Quad(new Vector3(x-.058f,y-.03f,forward+.014f),new Vector3(x+.058f,y-.03f,forward+.014f),
                new Vector3(x-.335f,.124f,forward+1.24f),new Vector3(x+.335f,.124f,forward+1.24f),
                head,CampusRoadLightMesh.Kind.Haze);
        }
    }
}
