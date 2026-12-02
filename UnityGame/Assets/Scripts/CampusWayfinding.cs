using System.Collections.Generic;
using UnityEngine;

// The promenade signs and reading shelf share a single vertex-colour mesh.
internal sealed class CampusWayfinding
{
    readonly List<Vector3> corners=new();
    readonly List<Color32> colors=new();
    readonly List<int> indices=new();
    Vector3 origin;
    static readonly Color32 metal=new(47,73,71,255), brass=new(225,183,112,255),
        cream=new(244,228,190,255), larch=new(165,112,72,255), teal=new(76,132,120,255),
        terra=new(192,102,72,255), blue=new(122,156,163,255);
    static readonly int[] faces={0,1,3,2, 5,4,6,7, 4,0,2,6, 1,5,7,3, 2,3,7,6, 4,5,1,0};
    static readonly float[] light={.98f,.80f,.76f,.86f,1,.70f};

    void Box(float x,float y,float z,float w,float h,float d,Color tint)
    {
        var c=origin+new Vector3(x,y,z);
        var half=new Vector3(w,h,d)*.5f;
        for(int face=0;face<6;face++)
        {
            int start=corners.Count;
            Color32 color=new Color(tint.r*light[face],tint.g*light[face],tint.b*light[face]);
            for(int j=0;j<4;j++){
                int k=faces[face*4+j];
                corners.Add(c+new Vector3((k&1)==0?-half.x:half.x,(k&2)==0?-half.y:half.y,(k&4)==0?-half.z:half.z));
                colors.Add(color);
            }
            indices.Add(start);indices.Add(start+1);indices.Add(start+2);
            indices.Add(start);indices.Add(start+2);indices.Add(start+3);
        }
    }

    void Noticeboard()
    {
        for(int i=-1;i<=1;i+=2)Box(i*.66f,.96f,0,.09f,1.9f,.11f,metal);
        Box(0,1.39f,0,1.46f,1.12f,.10f,larch);
        Box(0,1.40f,-.062f,1.30f,.93f,.035f,cream);
        Box(0,1.70f,-.089f,1.19f,.17f,.02f,teal);
        // Pixel map of the two campus wings beside the lake, and today's programme.
        Box(-.28f,1.30f,-.089f,.60f,.53f,.03f,new Color32(180,195,148,255));
        Box(-.28f,1.11f,-.111f,.60f,.13f,.016f,blue);
        Box(-.40f,1.35f,-.113f,.23f,.10f,.018f,terra);
        Box(-.20f,1.29f,-.113f,.22f,.11f,.018f,terra);
        Box(-.26f,1.48f,-.113f,.32f,.065f,.018f,metal);
        for(int i=0;i<5;i++)Box(.29f-(i%2)*.034f,1.5f-i*.082f,-.089f,.46f-(i%2)*.07f,.024f,.018f,i==0?terra:metal);
        Box(0,1.99f,0,1.64f,.08f,.30f,metal);
    }
    void BookExchange()
    {
        Box(0,.52f,0,.18f,1.03f,.20f,metal);
        Box(0,1.30f,0,1.08f,.78f,.43f,larch);
        Box(0,1.31f,-.22f,.92f,.61f,.042f,metal);
        Color32[] volumes={brass,blue,terra,cream,teal};
        for(int row=0;row<2;row++){
            for(int i=0;i<7-row;i++){
                float h=.16f+((i+row)%3)*.035f;
                Box(-.37f+i*.119f,1.03f+row*.28f+h*.5f,-.25f,.095f,h,.07f,volumes[(i+2*row)%5]);
            }
            Box(0,1.02f+row*.28f,-.24f,.88f,.032f,.13f,brass);
        }
        Box(0,1.73f,0,1.22f,.10f,.56f,teal);
    }
    void Entrance()
    {
        // The glazed vestibule stands on the top step, just behind the columns.
        var graphite=new Color32(47,64,66,255);
        var glass=new Color32(100,143,148,255);
        var reflectedSky=new Color32(161,187,178,255);
        Box(0,1.18f,1.09f,2.52f,1.18f,.13f,graphite);
        for(int i=-1;i<=1;i++){
            float x=i*.8f;
            Box(x,1.20f,1.008f,.72f,.98f,.035f,glass);
            Box(x,1.51f,.984f,.69f,.25f,.02f,reflectedSky);
            Box(x-.15f,1.32f,.982f,.36f,.15f,.022f,reflectedSky);
            Box(x,1.06f,.977f,.72f,.044f,.024f,graphite);
            Box(x+.19f,1.10f,.949f,.036f,.23f,.04f,brass);
            Box(x,.77f,.98f,.72f,.12f,.025f,metal);
        }
        // Folded copper on top of the canopy, a painted steel fascia and flushed lamps underneath.
        var copper=new Color32(176,116,94,255);
        for(int i=-3;i<=3;i++)
            Box(i*.51f,1.954f,1.15f,.036f,.022f,1.86f,copper);
        Box(0,1.849f,.131f,4.0f,.19f,.07f,graphite);
        Box(0,1.929f,.095f,3.98f,.039f,.022f,brass);
        Box(-.70f,1.81f,.088f,.58f,.058f,.016f,brass);
        Box(.70f,1.81f,.088f,.58f,.058f,.016f,brass);
        for(int i=-1;i<=1;i+=2){
            Box(i*1.6f,1.55f,.240f,.19f,.14f,.19f,metal);
            Box(i*1.6f,1.60f,.137f,.16f,.027f,.035f,brass);
            Box(i*1.6f,.32f,.240f,.24f,.32f,.24f,metal);
        }
    }

    internal static void Build(Transform parent,Shader shader)
    {
        var details=new CampusWayfinding{origin=new Vector3(1.70f,.04f,-.78f)};
        details.Noticeboard();
        details.origin=new Vector3(-6.60f,.04f,-6.02f);details.BookExchange();
        details.origin=new Vector3(-.7f,0,0);details.Entrance();
        var mesh=new Mesh{name="Входная группа и навигация кампуса"};
        mesh.SetVertices(details.corners);mesh.SetColors(details.colors);mesh.SetTriangles(details.indices,0);
        mesh.UploadMeshData(true);
        var props=new GameObject(mesh.name);props.transform.SetParent(parent,false);
        props.AddComponent<MeshFilter>().sharedMesh=mesh;
        props.AddComponent<MeshRenderer>().sharedMaterial=new Material(shader);
    }
}
