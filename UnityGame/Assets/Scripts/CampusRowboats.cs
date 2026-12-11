using UnityEngine;

// The two rowing skiffs are moored at the public jetty. The yacht club uses its own berths.
internal static class CampusRowboats
{
    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}

    internal static void Append(Transform parent,CampusPropMesh mesh,CampusPropMesh reflection)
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
            CampusSelectedModels.Place(parent,"rowboat","Вёсельная лодка",
                site+Vector3.down*.435f,yaw+90,new Vector3(.82f,.95f,.88f));
            mesh.Place(site,bearing);
            if(launch)LifeJacket(mesh);
            else FishingCreel(mesh);
            mesh.Place(Vector3.zero,Quaternion.identity);
            reflection.Place(site,bearing);
            Reflect(reflection,launch);
        }
        Moor(new Vector3(1.13f,0,-12.05f),7,false);
        Moor(new Vector3(4f,0,-12.18f),172,true);
        Cable(mesh,new Vector3(2.15f,-.044f,-12.15f),new Vector3(1.94f,.275f,-11.25f),.092f,"B4A47C");
        Cable(mesh,new Vector3(4.98f,-.05f,-12.27f),new Vector3(4.93f,.275f,-11.25f),.11f,"B4A47C");
    }

    // The equipment sits on the cross-bench, in the skiff's own coordinate system.
    static void LifeJacket(CampusPropMesh mesh)
    {
        foreach(int side in new[]{-1,1}){
            float z=side*.073f;
            mesh.Box(.22f,-.062f,z,.28f,.062f,.09f,"D67446",finish:CampusFinish.Cloth);
            mesh.Box(.29f,-.027f,z,.045f,.012f,.080f,"F5D99A",finish:CampusFinish.Cloth);
        }
        mesh.Box(.102f,-.057f,0,.050f,.045f,.15f,"B15A40",finish:CampusFinish.Cloth);
        mesh.Box(.18f,-.022f,0,.030f,.012f,.223f,"424E51",finish:CampusFinish.Cloth);
    }

    static void FishingCreel(CampusPropMesh mesh)
    {
        const int panels=10;
        Vector3 Rim(int i,float scale,float y){
            float angle=2*Mathf.PI*i/panels;
            return new Vector3(.20f+.19f*scale*Mathf.Cos(angle),y,.065f+.12f*scale*Mathf.Sin(angle));
        }
        var lid=new Vector3[panels];
        for(int i=0;i<panels;i++){
            int next=(i+1)%panels;
            mesh.Face(Paint(i%2==0?"A27343":"B78954"),Rim(i,.76f,-.090f),Rim(next,.76f,-.090f),
                Rim(next,1,.05f),Rim(i,1,.05f));
            mesh.Face(Paint("D2AC6D"),Rim(i,1,.05f),Rim(next,1,.05f),Rim(next,.93f,.070f),Rim(i,.93f,.070f));
            lid[i]=Rim(i,.93f,.070f);
        }
        mesh.Face(Paint("CAA367"),lid);
        mesh.Box(.20f,.079f,.065f,.045f,.016f,.196f,"795641",finish:CampusFinish.Cloth);
    }

    static void Deck(CampusPropMesh m,float x,float z,float width,float depth,int planks)
    {
        m.Box(x,-.063f,z,width,.226f,depth,"726F5D");
        string[] boards={"BB925F","C39C6B","B48D61","C9A677","B99468"};
        float pitch=depth/planks;
        for(int i=0;i<planks;i++){
            float zz=z-depth*.5f+(i+.5f)*pitch;
            m.Box(x,.083f,zz,width,.071f,pitch-.012f,boards[i%boards.Length],finish:CampusFinish.Timber);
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

    static void Reflect(CampusPropMesh reflection,bool launch)
    {
        float[] stations={-1.11f,-.78f,-.25f,.31f,.78f,1.09f};
        float[] widths={.17f,.35f,.415f,.40f,.25f,.032f};
        var reflectedWood=new Color32(119,87,68,85);
        for(int i=0;i<stations.Length-1;i++){
            int next=i+1;
            foreach(int side in new[]{-1,1}){
                Vector3 Water(int station,float spread)=>new(stations[station]+.038f,-.379f,side*widths[station]*spread-.022f);
                reflection.Face(new Color32(44,76,71,146),Water(i,.32f),Water(next,.32f),Water(next,1.10f),Water(i,1.10f));
                if((i+(side>0?1:0)+(launch?1:0))%3!=0){
                    var a=Water(i,1.16f);var b=Water(next,1.16f);
                    var gap=Vector3.Lerp(a,b,.23f);
                    var edge=new Vector3(.012f,-.002f,side*.048f);
                    reflection.Face(reflectedWood,gap,b,b+edge,gap+edge);
                }
            }
        }
    }
}
