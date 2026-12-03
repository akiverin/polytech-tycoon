using UnityEngine;

// The two rowing skiffs are moored at the public jetty. The yacht club uses its own berths.
internal static class CampusRowboats
{
    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}

    internal static void Append(CampusPropMesh mesh,CampusPropMesh reflection)
    {
        Deck(mesh,3f,-8.70f,1.42f,3.54f,16);
        Deck(mesh,3.44f,-10.96f,3.22f,.98f,5);
        foreach(var p in new[]{new Vector2(2.35f,-7.42f),new Vector2(3.65f,-7.42f),
            new Vector2(2.35f,-9.6f),new Vector2(3.65f,-9.6f),new Vector2(1.94f,-11.25f),new Vector2(4.93f,-11.25f)}){
            mesh.Box(p.x,-.075f,p.y,.145f,.97f,.145f,"76644F");
            mesh.Box(p.x,.407f,p.y,.181f,.062f,.181f,"41595B");
            mesh.Box(p.x,.446f,p.y,.149f,.019f,.149f,"9AA89A");
            mesh.Box(p.x,.267f,p.y,.155f,.069f,.155f,"C6AA7F");
        }
        // A low chain and a ring beside the gangway leave the long edge free for boarding.
        Cable(mesh,new Vector3(3.65f,.34f,-7.42f),new Vector3(3.65f,.34f,-9.6f),.16f,"A89B7D");
        mesh.Box(3.65f,.004f,-8.47f,.086f,.64f,.113f,"4A6264");
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
            Vector3 Ring(float angle,float radius,float x)=>new(x,.315f+Mathf.Sin(angle)*radius,-8.47f+Mathf.Cos(angle)*radius);
            mesh.Face(Paint(i%3==0?"F1D9AA":"CC6548"),
                Ring(a,.225f,3.715f),Ring(b,.225f,3.715f),Ring(b,.114f,3.715f),Ring(a,.114f,3.715f));
            mesh.Face(Paint(i%3==0?"BEAF8C":"A95741"),
                Ring(a,.225f,3.665f),Ring(b,.225f,3.665f),Ring(b,.225f,3.715f),Ring(a,.225f,3.715f));
        }

        void Moor(Vector3 site,float yaw,bool launch){
            var bearing=Quaternion.Euler(0,yaw,0);
            mesh.Place(site,bearing);reflection.Place(site,bearing);
            Skiff(mesh,reflection,launch);
        }
        Moor(new Vector3(1.13f,0,-12.05f),7,false);
        Moor(new Vector3(4f,0,-12.18f),172,true);
        mesh.Place(Vector3.zero,Quaternion.identity);
        Cable(mesh,new Vector3(2.15f,-.044f,-12.15f),new Vector3(1.94f,.275f,-11.25f),.092f,"B4A47C");
        Cable(mesh,new Vector3(4.98f,-.05f,-12.27f),new Vector3(4.93f,.275f,-11.25f),.11f,"B4A47C");
    }

    static void Deck(CampusPropMesh m,float x,float z,float width,float depth,int planks)
    {
        m.Box(x,-.063f,z,width,.226f,depth,"726F5D");
        string[] boards={"BB925F","C39C6B","B48D61","C9A677","B99468"};
        float pitch=depth/planks;
        for(int i=0;i<planks;i++){
            float zz=z-depth*.5f+(i+.5f)*pitch;
            m.Box(x,.083f,zz,width,.071f,pitch-.012f,boards[i%boards.Length]);
            float grainX=x+((i*3)%7-3)*width*.094f;
            m.Box(grainX,.121f,zz+pitch*.13f,width*(.12f+.05f*(i%3)),.004f,.02f,"D6B787");
            if(i%3!=1)foreach(int side in new[]{-1,1})
                m.Box(x+side*(width*.5f-.098f),.1215f,zz,.032f,.005f,.036f,"716B59");
        }
        foreach(int side in new[]{-1,1})
            m.Box(x+side*(width*.5f+.009f),.008f,z,.042f,.078f,depth,"897655");
    }

    static void Cable(CampusPropMesh m,Vector3 start,Vector3 finish,float sag,string tint)
    {
        Vector3 across=Vector3.Cross(Vector3.up,finish-start).normalized*.014f;
        Vector3 a=start;
        for(int i=1;i<=6;i++){
            float t=i/6f;
            Vector3 b=Vector3.Lerp(start,finish,t)-Vector3.up*(4*t*(1-t)*sag);
            m.Face(Paint(tint),a-across,b-across,b+across,a+across);
            m.Face(Paint(tint),a-Vector3.up*.015f,b-Vector3.up*.015f,b+Vector3.up*.015f,a+Vector3.up*.015f);
            a=b;
        }
    }

    static void Skiff(CampusPropMesh m,CampusPropMesh reflection,bool launch)
    {
        float[] stations={-1.11f,-.78f,-.25f,.31f,.78f,1.09f};
        float[] widths=launch?new[]{.26f,.39f,.42f,.38f,.19f,.032f}:new[]{.09f,.35f,.415f,.40f,.25f,.032f};
        float[] rise={.035f,-.01f,-.026f,-.026f,.009f,.088f};
        string bottom=launch?"713F3D":"355658",top=launch?"B9634B":"4F847E";
        Vector3 Edge(int i,int side,float width,float y)=>new(stations[i],y+rise[i],side*widths[i]*width);
        for(int i=0;i<stations.Length-1;i++){
            int next=i+1;
            foreach(int side in new[]{-1,1}){
                void Band(float w1,float h1,float w2,float h2,string color){
                    m.Face(Paint(color),Edge(i,side,w1,h1),Edge(next,side,w1,h1),Edge(next,side,w2,h2),Edge(i,side,w2,h2));
                }
                // Short, broken reflections follow the submerged chine rather than trailing the stern.
                Vector3 Water(int station,float spread)=>new(stations[station]+.038f,-.379f,side*widths[station]*spread-.022f);
                reflection.Face(new Color32(44,76,71,146),Water(i,.32f),Water(next,.32f),Water(next,1.10f),Water(i,1.10f));
                if((i+(side>0?1:0))%3!=0){
                    var a=Water(i,1.16f);var b=Water(next,1.16f);
                    var gap=Vector3.Lerp(a,b,.23f);
                    var edge=new Vector3(.012f,-.002f,side*.048f);
                    reflection.Face(launch?new Color32(119,87,68,85):new Color32(54,91,82,105),gap,b,b+edge,gap+edge);
                }
                Band(.43f,-.52f,.83f,-.30f,bottom);
                Band(.83f,-.30f,.93f,-.19f,top);
                Band(.93f,-.19f,.961f,-.166f,"E7CFA1");
                Band(.961f,-.166f,1,-.068f,top);
                Band(1,-.068f,.86f,-.066f,"E2C293");
                Band(.86f,-.066f,.60f,-.229f,side>0?"967653":"AB865B");
            }
            m.Face(Paint("78614B"),Edge(i,-1,.60f,-.229f),Edge(next,-1,.60f,-.229f),Edge(next,1,.60f,-.229f),Edge(i,1,.60f,-.229f));
        }
        foreach(int end in new[]{0,stations.Length-1}){
            m.Face(Paint(top),Edge(end,-1,1,-.068f),Edge(end,1,1,-.068f),Edge(end,1,.43f,-.52f),Edge(end,-1,.43f,-.52f));
        }
        foreach(float z in new[]{-.10f,.10f})m.Box(-.01f,-.218f,z,1.32f,.048f,.104f,"B49361");
        foreach(float x in new[]{-.53f,.31f}){
            m.Box(x,-.111f,0,.159f,.059f,.672f,"C7A273");
            m.Box(x-.048f,-.077f,0,.036f,.010f,.65f,"E2C491");
        }
        // One boat carries an oar, the other a folded canvas at the transom.
        if(launch){
            m.Box(-.75f,-.070f,0,.342f,.128f,.43f,"596F73");
            m.Box(-.76f,-.002f,-.087f,.32f,.017f,.073f,"91A299");
            m.Box(-.69f,.007f,0,.044f,.017f,.42f,"D1B68B");
        }else{
            m.Face(Paint("AA7750"),new Vector3(-.72f,-.06f,-.20f),new Vector3(.43f,-.051f,.115f),
                new Vector3(.444f,-.051f,.079f),new Vector3(-.715f,-.06f,-.238f));
            m.Face(Paint("D8AD77"),new Vector3(.396f,-.049f,.111f),new Vector3(.705f,-.039f,.226f),
                new Vector3(.841f,-.038f,.217f),new Vector3(.84f,-.038f,.144f),new Vector3(.449f,-.049f,.069f));
        }
        foreach(int side in new[]{-1,1})
            m.Box(.058f,-.052f,side*.389f,.057f,.079f,.040f,"89938A");
    }
}
