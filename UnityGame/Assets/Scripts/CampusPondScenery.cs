using System.Collections.Generic;
using UnityEngine;

internal static class CampusPondScenery
{
    static readonly Vector2[] Coves={
        new(-14.1f,-10.78f),new(-8.7f,-9.60f),new(-4.2f,-10.42f),new(11.25f,-9.99f),
        new(16.7f,-8.60f),new(22.36f,-8.22f),new(28.7f,-7.92f),new(35.30f,-7.6f)
    };
    static readonly float[] OldReeds={-13.6f,-13f,8.6f,15.4f,12.4f,-8.5f};
    static readonly Color32[] Leaves={new(120,151,108,255),new(141,161,101,255),new(98,132,99,255)};
    // A stepped leaf with a radial cleft. The thin side is visible against the water.
    static readonly Vector2[] PadRim={new(0,0),new(.45f,-.89f),new(.77f,-.66f),new(.77f,-.49f),
        new(1,-.38f),new(1,.24f),new(.79f,.24f),new(.79f,.61f),new(.53f,.78f),new(.40f,.95f),
        new(-.31f,.95f),new(-.31f,.82f),new(-.67f,.72f),new(-.67f,.54f),new(-.94f,.38f),
        new(-.94f,-.37f),new(-.70f,-.48f),new(-.70f,-.64f),new(-.34f,-.88f),new(-.13f,-.88f)};

    internal static int[] RemoveExportedProps(int surface,Vector3[] vertices,int[] triangles)
    {
        if(surface!=-1 && surface!=7 && surface!=9)return triangles;
        bool Replaced(Vector3 p){
            if(p.y<-.52f || p.y>.73f)return false;
            if(surface!=-1 && CampusShoreGarden.WasPlanter(p,surface))return true;
            if(p.z< -11.48f && p.z> -12.64f && p.x>=0 && p.x<=5.08f)return true; // skiffs
            if(surface==-1)return false;
            if(p.z< -6.86f && p.z> -11.31f && p.x>1.76f && p.x<5.02f)return true; // old public jetty
            if(surface!=7)return false;
            if(p.z< -9.98f && p.z> -10.26f && p.x> -4.25f && p.x< -3.09f)return true; // pond birds
            if(p.z> -7.65f || p.z< -9.22f)return false;
            foreach(float x in OldReeds)if(Mathf.Abs(p.x-x)<.97f)return true;
            return false;
        }
        var keep=new List<int>(triangles.Length);
        for(int i=0;i<triangles.Length;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if(Replaced(vertices[a]) && Replaced(vertices[b]) && Replaced(vertices[c]))continue;
            keep.Add(a);keep.Add(b);keep.Add(c);
        }
        return keep.ToArray();
    }

    static void LilyPad(CampusPropMesh mesh,Vector3 at,float radius,float heading,int variant,bool bloom)
    {
        mesh.Place(at,Quaternion.Euler(0,heading,0));
        Vector3 V(Vector2 p)=>new(p.x*radius,0,p.y*radius*.85f);
        Color32 color=Leaves[variant%Leaves.Length],rim=new(79,110,86,255);
        Vector3 center=new(0,0,radius*.14f),down=Vector3.down*.014f;
        for(int i=0;i<PadRim.Length;i++){
            Vector3 a=V(PadRim[i]),b=V(PadRim[(i+1)%PadRim.Length]);
            mesh.Face(color,center,a,b);
            mesh.Face(rim,a,b,b+down,a+down);
        }
        Color32 vein=new(161,179,128,255);
        foreach(var tip in new[]{new Vector2(-.73f,.24f),new Vector2(-.21f,.75f),new Vector2(.61f,.48f)}){
            Vector3 a=center+Vector3.up*.003f,b=V(tip)+Vector3.up*.003f;
            mesh.Face(vein,a,b,b+Vector3.right*.015f,a+Vector3.right*.026f);
        }
        if(!bloom)return;
        // Two offset cups of petals keep each flower readable from above and from the bank.
        for(int row=0;row<2;row++)for(int i=0;i<6;i++){
            float a=(i+row*.5f)*Mathf.PI/3;
            Vector3 dir=new(Mathf.Cos(a),0,Mathf.Sin(a)),across=Vector3.Cross(dir,Vector3.up);
            float length=row==0?.14f:.091f;
            var middle=center+Vector3.up*(.021f+.021f*row);
            var tip=middle+dir*length+Vector3.up*(.047f+.023f*row);
            var shoulder=middle+dir*length*.58f+Vector3.up*.023f;
            mesh.Face(row==0?new Color32(223,166,154,255):new Color32(248,225,199,255),
                middle,shoulder-across*.041f,tip,shoulder+across*.045f);
        }
        mesh.Box(center.x,.080f,center.z,.068f,.037f,.068f,"E5B665");
    }

    internal static void Build(Transform parent,Shader shader)
    {
        var mesh=new CampusPropMesh();
        var planting=new CampusShoreGarden();
        planting.Planters(mesh);
        var reflection=new CampusPropMesh(CampusFinish.Plain);
        CampusRowboats.Append(parent,mesh,reflection);
        for(int c=0;c<Coves.Length;c++){
            Vector2 inlet=Coves[c];
            for(int i=0;i<6;i++){
                float angle=i*2.39f+c*.42f,distance=.16f+.28f*i;
                float x=inlet.x+Mathf.Cos(angle)*distance,z=inlet.y+Mathf.Sin(angle)*distance*.50f;
                LilyPad(mesh,new Vector3(x,-.307f-i*.0021f,z),.14f+((c*3+i*5)%8)*.020f,
                    angle*Mathf.Rad2Deg,i+c,i==2 && c%2==0);
            }
        }
        for(int i=0;i<8;i++){
            // Break the reeds into clumps and open channels; keep both landing stages clear.
            float x=i==3?4.51f:-13.6f+i*6.37f;
            float z=-8.3f+.10f*x-.45f*Mathf.Sin(x*.13f)-.43f;
            int count=2+(i*3)%4;
            for(int j=0;j<count;j++){
                float dx=(j-(count-1)*.5f)*(.23f+.081f*(i%3));
                float dz=Mathf.Sin(i*2.7f+j*3.82f)*.24f;
                float height=.50f+.117f*((i*3+j*2)%5);
                planting.Sprite(4+(j+i/2)%2,new Vector3(x+dx,-.49f-(j%2)*.055f,z+dz),height,(i+j)%3==0);
            }
        }
        planting.Sprite(6,new Vector3(-4.23f,-.409f,-10.48f),.77f);
        planting.Sprite(7,new Vector3(-3.17f,-.406f,-10.16f),.67f,true);
        var detail=mesh.Build(parent,"Цветники, лодочная пристань и кувшинки",new Material(shader),Vector3.zero);
        detail.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
        var waterInk=new Material(shader);
        waterInk.SetInt("_Src",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        waterInk.SetInt("_Dst",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        waterInk.SetInt("_Write",0);waterInk.renderQueue=2991;
        var shade=reflection.Build(parent,"Отражения пришвартованных лодок",waterInk,Vector3.zero);
        shade.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
        planting.Install(parent);
    }
}
