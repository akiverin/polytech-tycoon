using UnityEngine;

internal static class CampusPondScenery
{
    static readonly Vector2[] Coves={
        new(-14.1f,-10.78f),new(-8.7f,-9.60f),new(-4.2f,-10.42f),new(11.25f,-9.99f),
        new(16.7f,-8.60f),new(22.36f,-8.22f),new(28.7f,-7.92f),new(35.30f,-7.6f)
    };
    static readonly string[] Pads={"71926F","91A56A","68875D","B4A267"};

    internal static void Build(Transform parent,Shader shader)
    {
        var ink=new Material(shader);
        var islands=new CampusPropMesh();
        for(int c=0;c<Coves.Length;c++){
            Vector2 inlet=Coves[c];
            for(int i=0;i<7;i++){
                float angle=i*2.39f+c*.42f,distance=.13f+.27f*i;
                float x=inlet.x+Mathf.Cos(angle)*distance,z=inlet.y+Mathf.Sin(angle)*distance*.38f;
                float y=-.309f-i*.0021f;
                float size=.086f+((c*3+i*5)%8)*.026f;
                string leaf=Pads[(i+c)%Pads.Length];
                islands.Box(x,y,z,size*.88f,.011f,size*1.20f,leaf);
                islands.Box(x-size*.32f,y+.001f,z+size*.095f,size*.63f,.011f,size*.73f,leaf);
                islands.Box(x+size*.12f,y+.007f,z+size*.04f,size*.46f,.006f,size*.039f,"B2B785");
                if(i==2 && c%2==0){
                    islands.Box(x,y+.017f,z,.051f,.027f,.051f,"F5E7BA");
                    islands.Box(x+.012f,y+.031f,z,.029f,.019f,.029f,"E2B77E");
                }
            }
        }
        for(int i=0;i<8;i++){
            float x=-13.6f+i*6.37f,z=-8.3f+.10f*x-.45f*Mathf.Sin(x*.13f)-.43f;
            for(int j=0;j<7;j++){
                float ox=(j%4-1.6f)*.136f,oz=(j/4-.44f)*.115f;
                float h=.26f+((j*7+i*2)%6)*.082f;
                islands.Box(x+ox,-.36f+h*.5f,z+oz,.025f,h,.023f,j%3==0?"A18B57":"687B53");
                if((j+i)%2==0)
                    islands.Box(x+ox,-.346f+h,z+oz,.052f,.097f,.053f,"927253");
            }
        }
        Transform detail=islands.Build(parent,"Камыши и кувшинки",ink,Vector3.zero);
        detail.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
    }
}
