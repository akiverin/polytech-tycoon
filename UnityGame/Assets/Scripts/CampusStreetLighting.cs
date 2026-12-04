using UnityEngine;

// The suspension is above the tram contact wire. A single opaque mesh and a
// single emission mesh cover the street, including warm light on the pavement.
internal static class CampusStreetLighting
{
    const float PoleX=6.51f, PoleY=4.18f;
    const float PedestalHeight=.27f;
    const string Post="566466", Edge="7F8F88", Wire="465453", Enamel="586A69";
    static readonly float[] Spans={-94,-73,-55,-38,-22,-9.6f,6.8f,19.5f,37,55,74,95};
    static readonly Color32 Bulb=new(255,221,158,250), Pavement=new(255,192,109,245);

    internal static void Build(Transform parent,Material ink,Vector3 origin,Quaternion alignment)
    {
        var metal=new CampusPropMesh();
        var light=new CampusRoadLightMesh();
        var alignmentRoot=new GameObject("Фонари на подвесных тросах"){layer=parent.gameObject.layer}.transform;
        alignmentRoot.SetParent(parent,false);
        alignmentRoot.SetLocalPositionAndRotation(origin,alignment);
        foreach(float z in Spans){
            for(int side=-1;side<=1;side+=2){
                float x=PoleX*side;
                metal.Box(x,CampusStreet.SidewalkY+PedestalHeight*.5f,z,.30f,PedestalHeight,.30f,"726F66");
                metal.Box(x,.445f,z,.195f,.062f,.195f,"89877A");
                metal.Box(x,2.218f,z,.105f,3.55f,.109f,Post);
                metal.Box(x+side*.046f,2.246f,z-.020f,.017f,3.39f,.036f,Edge);
                metal.Box(x,3.984f,z,.090f,.40f,.091f,Post);
                metal.Box(x,4.217f,z,.122f,.073f,.124f,Edge);
                metal.Box(x-side*.081f,PoleY,z,.107f,.066f,.077f,Wire);
                AddFixture(metal,light,side*CampusTraffic.MotorLane,z);
            }
            Vector3 last=new(-PoleX,LineHeight(-PoleX),z);
            for(int segment=1;segment<=14;segment++){
                float x=PoleX*(segment/7f-1);
                Vector3 next=new(x,LineHeight(x),z);
                Vector3 edge=Vector3.up*.013f,depth=Vector3.forward*.010f;
                var shade=new Color32(61,74,77,255);
                metal.Face(shade,last-edge-depth,next-edge-depth,next+edge-depth,last+edge-depth);
                metal.Face(shade,last-edge+depth,last+edge+depth,next+edge+depth,next-edge+depth);
                metal.Face(new Color32(94,105,104,255),last+edge-depth,next+edge-depth,next+edge+depth,last+edge+depth);
                last=next;
            }
        }
        metal.Build(alignmentRoot,"Стойки, тросы и эмалированные плафоны",ink,Vector3.zero);
        light.Build(alignmentRoot,"Свет подвесных фонарей");
    }

    static float LineHeight(float x)=>PoleY-.57f*(1-(x/PoleX)*(x/PoleX));

    static void AddFixture(CampusPropMesh metal,CampusRoadLightMesh light,float x,float z)
    {
        float cable=LineHeight(x),hood=cable-.275f;
        metal.Box(x,cable+.005f,z,.117f,.084f,.064f,Edge);
        metal.Box(x,cable-.105f,z,.043f,.24f,.043f,Wire);
        metal.Box(x,hood+.043f,z,.257f,.090f,.283f,Edge);
        metal.Box(x,hood-.03f,z,.392f,.068f,.390f,Enamel);
        metal.Box(x,hood-.082f,z,.453f,.038f,.431f,"4C605D");
        metal.Box(x,hood-.104f,z,.352f,.024f,.336f,"D6CEAA");
        metal.Box(x,hood-.133f,z,.126f,.045f,.141f,"F5DEA9");
        light.Quad(new Vector3(x-.173f,hood-.12f,z-.144f),new Vector3(x+.173f,hood-.12f,z-.144f),
            new Vector3(x-.173f,hood-.12f,z+.144f),new Vector3(x+.173f,hood-.12f,z+.144f),
            Bulb,CampusRoadLightMesh.Kind.Suspended,0,-1);
        // A narrow line of warm glass remains legible from the orbit camera;
        // the metal cap stays dark during the evening.
        for(int side=-1;side<=1;side+=2){
            light.Lens(x,hood-.098f,z+side*.217f,.131f,.015f,Bulb,CampusRoadLightMesh.Kind.Suspended);
            float edge=x+side*.228f;
            light.Quad(new Vector3(edge,hood-.112f,z-.136f),new Vector3(edge,hood-.112f,z+.136f),
                new Vector3(edge,hood-.084f,z-.136f),new Vector3(edge,hood-.084f,z+.136f),
                Bulb,CampusRoadLightMesh.Kind.Suspended,0,-1);
        }
        light.RoadPatch(x,z-2.8f,x,z+2.8f,1.57f,1.57f,0,Pavement,CampusRoadLightMesh.Kind.Pool);
        var emitter=new Vector3(x,hood-.157f,z);
        var landing=new Vector3(x,CampusStreet.RailTop,z);
        light.Haze(emitter,landing,Vector3.right,.15f,1.48f,Bulb);
        light.Haze(emitter,landing,Vector3.forward,.14f,2.1f,Bulb);
    }
}
