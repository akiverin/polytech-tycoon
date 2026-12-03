using UnityEngine;
using UnityEngine.Rendering;

// The rain is a single batch of camera-facing streaks. Only a distant bolt is in world space.
internal sealed class CampusStorm
{
    readonly Transform cloud,bolt;
    readonly Mesh streaks,branches;
    readonly Material ink;
    readonly System.Random weather=new(71531);
    float nextStrike=-1,thunderAt=-1,strikeTime=-20f;

    internal CampusStorm(Transform parent)
    {
        ink=new Material(Resources.Load<Shader>("Shaders/CampusRain"));
        const int drops=360;
        var cloudVertices=new Vector3[drops*4];
        var corners=new Vector2[drops*4];
        var triangles=new int[drops*6];
        for(int i=0;i<drops;i++){
            var seed=new Vector3((float)weather.NextDouble(),(float)weather.NextDouble(),(float)weather.NextDouble());
            for(int j=0;j<4;j++){
                cloudVertices[i*4+j]=seed;
                corners[i*4+j]=new Vector2((j&1)-.5f,(j>>1)-.5f);
            }
            int v=i*4,t=i*6;
            triangles[t]=v;triangles[t+1]=v+2;triangles[t+2]=v+1;
            triangles[t+3]=v+1;triangles[t+4]=v+2;triangles[t+5]=v+3;
        }
        streaks=new Mesh{name="Капли над кампусом",vertices=cloudVertices,uv=corners,triangles=triangles};
        streaks.bounds=new Bounds(Vector3.zero,Vector3.one*500);
        streaks.UploadMeshData(true);
        cloud=Show(parent,streaks);
        // Flat ribbons in a vertical plane turn toward the camera. Narrow branches taper at their tips.
        var points=new System.Collections.Generic.List<Vector3>();
        var indices=new System.Collections.Generic.List<int>();
        void Fork(float width,params Vector2[] path){
            for(int j=0;j<path.Length;j++){
                var p=path[j];float w=width*(1-.83f*j/(path.Length-1));
                int v=points.Count;points.Add(new Vector3(p.x-w,p.y,0));points.Add(new Vector3(p.x+w,p.y,0));
                if(j>0){indices.Add(v-2);indices.Add(v);indices.Add(v-1);indices.Add(v-1);indices.Add(v);indices.Add(v+1);}
            }
        }
        Fork(.096f,new(-2.2f,12.8f),new(-1.51f,10.7f),new(-1.78f,9.37f),new(-.38f,7.36f),new(-.80f,7.19f),new(.39f,5.18f),new(.08f,4.49f),new(.81f,2.61f),new(.63f,2.16f),new(1.34f,.13f));
        Fork(.047f,new(-1.78f,9.37f),new(-2.52f,8.35f),new(-2.43f,7.76f),new(-3.06f,6.85f),new(-3.01f,6.48f));
        Fork(.038f,new(.39f,5.18f),new(1.28f,4.87f),new(1.36f,4.32f),new(2.15f,3.83f));
        branches=new Mesh{name="Зарница над дальним берегом"};
        branches.SetVertices(points);branches.SetTriangles(indices,0);branches.UploadMeshData(true);
        bolt=Show(parent,branches);
        bolt.GetComponent<MeshRenderer>().SetPropertyBlock(BoltProperties());
    }

    static MaterialPropertyBlock BoltProperties(){
        var block=new MaterialPropertyBlock();block.SetFloat("_Bolt",1);return block;
    }
    Transform Show(Transform parent,Mesh mesh)
    {
        var obj=new GameObject(mesh.name){layer=8};
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=ink;renderer.receiveShadows=false;renderer.shadowCastingMode=ShadowCastingMode.Off;
        obj.SetActive(false);return obj.transform;
    }

    internal float Tick(float rain,Camera camera)
    {
        float now=Time.unscaledTime;
        bool outside=(camera.cullingMask & (1<<8))!=0;
        if(rain>.46f && CampusClock.Raining){
            if(nextStrike<0)nextStrike=now+3+(float)weather.NextDouble()*4;
            if(now>=nextStrike){
                strikeTime=now;nextStrike=now+14+(float)weather.NextDouble()*15;
                thunderAt=now+1.5f+(float)weather.NextDouble()*2.2f;
                bolt.localPosition=new Vector3(-15+48*(float)weather.NextDouble(),-.33f,-19-14*(float)weather.NextDouble());
                bolt.localScale=new Vector3(weather.Next(2)==0?1:-1,.72f+(float)weather.NextDouble()*.28f,1);
            }
        }else nextStrike=-1;
        if(thunderAt>=0 && now>=thunderAt){
            CampusSound.Play("thunder",outside?.80f:.30f);thunderAt=-1;
        }
        float age=now-strikeTime;
        float flash=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.09f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.09f)/.46f)));
        bool drops=outside && rain>.012f;
        bool visibleBolt=outside && flash>.01f;
        if(cloud.gameObject.activeSelf!=drops)cloud.gameObject.SetActive(drops);
        if(bolt.gameObject.activeSelf!=visibleBolt)bolt.gameObject.SetActive(visibleBolt);
        if(drops || visibleBolt)ink.SetFloat("_RainTime",now%4096);
        if(visibleBolt)bolt.rotation=Quaternion.Euler(0,camera.transform.eulerAngles.y,0);
        return flash;
    }

    internal void Dispose()
    {
        Object.Destroy(streaks);Object.Destroy(branches);Object.Destroy(ink);
    }
}
