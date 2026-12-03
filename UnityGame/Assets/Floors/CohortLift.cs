using System.Collections.Generic;
using UnityEngine;

// A cutaway at the entrance scale. The rail, numbered landings, car and doors
// are separate so the passengers genuinely travel with the car between stops.
internal sealed class CohortLift
{
    internal static readonly Vector3 Origin = new Vector3(52, 0, 43);
    internal const float Storey = 2.3f;
    readonly GameObject shaft;
    readonly Transform car, leftDoor, rightDoor;
    readonly List<Mesh> meshes = new List<Mesh>();

    sealed class Panels
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();

        internal void Box(Vector3 center, Vector3 size, string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color tint);
            Vector3 a = center - size * .5f, b = center + size * .5f;
            Vector3 p = new Vector3(b.x,a.y,a.z), q = new Vector3(a.x,a.y,b.z);
            Vector3 up = Vector3.up * size.y;
            Vector3 corner = p + Vector3.forward * size.z;
            Face(a, p, p+up, a+up, tint*.90f);
            Face(p, corner, corner+up, p+up, tint*.72f);
            Face(corner, q, q+up, corner+up, tint*.82f);
            Face(q, a, a+up, q+up, tint*.77f);
            Face(a+up, p+up, corner+up, q+up, tint);
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int n=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i=0;i<4;i++) colors.Add(color);
            indices.Add(n); indices.Add(n+2); indices.Add(n+1);
            indices.Add(n); indices.Add(n+3); indices.Add(n+2);
        }

        // Only a car interior uses the illustrated atlas. The shaft and moving door
        // meshes stay untextured, and all four remain in their original draw batches.
        readonly List<Vector2> artUV=new();
        readonly List<Vector2> artMode=new();
        internal void Inlay(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool second,bool floor)
        {
            while(artUV.Count<vertices.Count){artUV.Add(Vector2.zero);artMode.Add(Vector2.zero);}
            Face(a,b,c,d,Color.white);
            Rect r=CampusFloorMesh.LiftArtUV(second,floor);
            artUV.Add(r.min);artUV.Add(new Vector2(r.xMax,r.yMin));
            artUV.Add(r.max);artUV.Add(new Vector2(r.xMin,r.yMax));
            for(int i=0;i<4;i++)artMode.Add(new Vector2(0,-4));
        }

        internal Transform Build(Transform parent, string name, Material material, List<Mesh> owned)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent,false);
            var mesh = new Mesh { name=name };
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            if(artUV.Count>0){mesh.SetUVs(0,artUV);mesh.SetUVs(1,artMode);}
            mesh.RecalculateBounds();
            owned.Add(mesh);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return obj.transform;
        }
    }

    internal CohortLift(Transform parent, Material material,int bank)
    {
        shaft = new GameObject("Лифт · разрез");
        shaft.transform.SetParent(parent,false);
        shaft.transform.position = Origin + Vector3.right * (bank==0?-1.03f:1.03f);
        shaft.transform.localScale = new Vector3(.61f,1,1);
        var structure = new Panels();
        structure.Box(new Vector3(0,3.15f,1.05f),new Vector3(3.35f,6.65f,.2f),"586E71");
        foreach(float x in new[]{-1.6f,1.6f})
        {
            structure.Box(new Vector3(x,3.2f,.85f),new Vector3(.14f,6.75f,.2f),"9EB7B2");
            structure.Box(new Vector3(x+.08f,3.2f,.71f),new Vector3(.045f,6.7f,.08f),"D4CDB0");
        }
        // An open landing runs in front of both cars at the entrance. Marks indicate where
        // four passengers should wait for each door, without hiding them behind railings.
        structure.Box(new Vector3(0,-.135f,-1.62f),new Vector3(3.38f,.17f,1.94f),"B9B2A0");
        structure.Box(new Vector3(0,-.042f,-1.00f),new Vector3(3.37f,.018f,.11f),"DAB46A");
        for(int row=0;row<2;row++)for(int col=0;col<2;col++)
            structure.Box(new Vector3(col==0?-.57f:.57f,-.044f,-1.48f-row*.53f),new Vector3(.42f,.016f,.038f),"6D9088");
        for(int level=0;level<3;level++)
        {
            float y=level*Storey;
            if(bank==0){
            structure.Box(new Vector3(-2.87f,y-.11f,-.2f),new Vector3(2.6f,.2f,2.25f),"B9AE98");
            structure.Box(new Vector3(-2.89f,y+.77f,.81f),new Vector3(2.57f,1.55f,.15f),"D9C9A8");
            structure.Box(new Vector3(-2.8f,y+.66f,.69f),new Vector3(2.58f,.12f,.1f),"7A9991");
            structure.Box(new Vector3(-2.05f,y+1.12f,.66f),new Vector3(.49f,.50f,.08f),"324F50");
            // Illuminated floor number in the same tiny bitmap grid as the campus signs.
            string[] digits={"010110010010111","110001010100111","110001010001110"};
            for(int j=0;j<15;j++)
                if(digits[level][j]=='1')
                    structure.Box(new Vector3(-2.12f+j%3*.065f,y+1.265f-j/3*.067f,.60f),new Vector3(.059f,.059f,.035f),"F4D084");
            }
        }
        structure.Build(shaft.transform,"Направляющие и этажные площадки",material,meshes);
        var cabin = new Panels();
        cabin.Box(new Vector3(0,-.02f,0),new Vector3(3.04f,.16f,1.9f),"B29A73");
        cabin.Box(new Vector3(0,.82f,.83f),new Vector3(3.01f,1.62f,.12f),"8EB0A8");
        cabin.Box(new Vector3(0,.82f,.73f),new Vector3(2.83f,.08f,.1f),"D6C597");
        // Open roof frame exposes the riders and printwork from the isometric camera.
        foreach(float z in new[]{-.63f,.86f}){
            cabin.Box(new Vector3(0,1.68f,z),new Vector3(3.13f,.13f,.17f),"526867");
            cabin.Box(new Vector3(0,1.752f,z),new Vector3(3.02f,.022f,.12f),"8FA69D");
        }
        foreach(float x in new[]{-1.48f,1.48f}){
            cabin.Box(new Vector3(x,1.68f,.115f),new Vector3(.17f,.13f,1.33f),"51656B");
            cabin.Box(new Vector3(x,1.752f,.115f),new Vector3(.105f,.018f,1.31f),"92A79B");
        }
        cabin.Box(new Vector3(0,1.59f,-.62f),new Vector3(1.7f,.045f,.055f),"F9DB91");
        foreach(float x in new[]{-1.49f,1.49f})
            cabin.Box(new Vector3(x,.79f,.24f),new Vector3(.09f,1.55f,1.05f),"738B85");
        // Amber/teal four-place identifier, visible at the boarding platform.
        for(int i=0;i<4;i++)cabin.Box(new Vector3(-.29f+i*.192f,1.71f,-.66f),new Vector3(.115f,.060f,.04f),bank==0?"F6CC77":"80DFCF");
        cabin.Box(new Vector3(0,1.227f,.753f),new Vector3(2.06f,.677f,.026f),"405862");
        cabin.Inlay(new Vector3(-.985f,.921f,.731f),new Vector3(.985f,.921f,.731f),
            new Vector3(.985f,1.538f,.731f),new Vector3(-.985f,1.538f,.731f),bank!=0,false);
        cabin.Inlay(new Vector3(-1.39f,.063f,-.87f),new Vector3(1.39f,.063f,-.87f),
            new Vector3(1.39f,.063f,.75f),new Vector3(-1.39f,.063f,.75f),bank!=0,true);
        car = cabin.Build(shaft.transform,"Кабина",material,meshes);
        var door=new Panels();
        foreach(float edge in new[]{-.47f,.47f})
            door.Box(new Vector3(edge,.76f,-.77f),new Vector3(.065f,1.53f,.065f),"B9C9BE");
        door.Box(new Vector3(0,1.49f,-.77f),new Vector3(1,.055f,.065f),"D2D1B9");
        door.Box(new Vector3(0,.23f,-.77f),new Vector3(1,.43f,.065f),"86A69C");
        door.Box(new Vector3(0,.49f,-.77f),new Vector3(1,.045f,.065f),"E6BF7B");
        leftDoor=door.Build(car,"Левая створка",material,meshes);
        rightDoor=door.Build(car,"Правая створка",material,meshes);
    }

    internal void Pose(float height,float opening)
    {
        car.localPosition = Vector3.up * height;
        float spread=Mathf.Lerp(.50f,1.17f,opening);
        leftDoor.localPosition=Vector3.left*spread;
        rightDoor.localPosition=Vector3.right*spread;
    }
    internal void Visible(bool value) => shaft.SetActive(value);
    internal void Dispose()
    {
        foreach(var mesh in meshes) Object.Destroy(mesh);
        Object.Destroy(shaft);
    }
}
