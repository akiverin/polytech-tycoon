using System;
using System.Collections.Generic;
using UnityEngine;

internal static class CampusBenches
{
    static readonly float[] Centres={-8,-1,8,16,-16};
    static readonly float[] Shoreline={-6.02f,-6.23f,-5.24f,-4.57f,-3.69f};
    static readonly float[] Tangents={-.10f,.089f,.125f,.015f,-.08f};
    internal static int Count=>Centres.Length;
    internal static Vector3 Seat(int i)=>new(Centres[i],.32f,Shoreline[i]);
    static Quaternion Turn(int i)=>Quaternion.Euler(0,-Mathf.Atan(Tangents[i])*Mathf.Rad2Deg,0);
    internal static Vector3 Facing(int i)=>Turn(i)*Vector3.forward;

    internal static int[] RemoveBakedSeats(int surface,Vector3[] vertices,int[] triangles)
    {
        if(surface!=7 && surface!=9)return triangles;
        var oldSeat=Array.ConvertAll(vertices,p=>
            p.y>.019f && p.y<.927f && Mathf.Abs(p.z+5.8f)<.344f ?
            Array.FindIndex(Centres,x=>Mathf.Abs(p.x-x)<.895f) : -1);
        var result=new List<int>(triangles.Length);
        for(int i=0;i<triangles.Length;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if(oldSeat[a]>=0 && oldSeat[a]==oldSeat[b] && oldSeat[b]==oldSeat[c])continue;
            result.Add(a);result.Add(b);result.Add(c);
        }
        return result.ToArray();
    }

    internal static void Build(Transform parent,Shader shader)
    {
        var ink=new Material(shader);
        for(int i=0;i<Count;i++){
            var bench=new CampusPropMesh();
            foreach(float side in new[]{-.60f,.60f}){
                bench.Box(side,.035f,.0f,.19f,.095f,.58f,"474B43");
                bench.Box(side,.245f,.189f,.100f,.425f,.085f,"3A514F");
                bench.Box(side,.435f,-.229f,.103f,.81f,.087f,"3A514F");
                bench.Box(side,.398f,0,.129f,.068f,.50f,"61736A");
                bench.Box(side,.65f,.033f,.08f,.062f,.43f,"62766B");
                bench.Box(side,.53f,.204f,.063f,.26f,.059f,"405551");
            }
            for(int j=0;j<4;j++)bench.Box(0,.448f,-.177f+.115f*j,1.77f,.068f,.101f,j%2==0?"CE9B68":"BB8553");
            for(int j=0;j<3;j++){
                bench.Box(0,.614f+.106f*j,-.225f,1.77f,.083f,.067f,j%2==0?"C48957":"A77550");
                foreach(float side in new[]{-.60f,.60f})bench.Box(side,.62f+.106f*j,-.185f,.035f,.035f,.013f,"D4B382");
            }
            var position=Seat(i);
            position.y=-.018f;
            var installed=bench.Build(parent,"Скамейка вдоль дорожки",ink,position);
            installed.localRotation=Turn(i);
        }
    }
}
