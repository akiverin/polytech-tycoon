using System.Collections.Generic;
using UnityEngine;

internal enum CampusIcon { College, Sail, Staff, Guide, Calendar, Broom, Wallet, Sun, Room, Floors }

internal static class CampusPalette
{
    internal static readonly Color32 Navy=new(37,45,73,255), Teal=new(27,107,104,255), Paper=new(255,249,230,255),
        Peach=new(251,170,126,255), Mint=new(133,222,193,255), Violet=new(194,175,241,255), Sun=new(255,211,113,255), Line=new(218,215,196,255), Quiet=new(75,92,98,255);
    static readonly string[] pixels={
        "....1..../...111.../..11111../.1111111./........./..1.1.1../..1.1.1../..1.1.1../.1111111.",
        "....1..../...11..../..111.1../.1111.11./11111.111/....1..../.1111111./..11111../.........",
        "...11..../...11.11./......11./..111..../.11111.1./.11111.11/.11111.11/........./.........",
        "........./111...111/1..1.1..1/1...1...1/1...1...1/1...1...1/111.1.111/...111.../....1....",
        "..1...1../.1111111./.1.....1./.1111111./.1.....1./.1.11..1./.1..1..1./.1111111./.........",
        "......11./.....11../....11.../...11..../..111..../.11111.../11111..../1.11...../.........",
        "........./..11111../.1.....1./111111111/1.......1/1....1111/1....1.11/1.......1/111111111",
        "....1..../.1..1..1./..1...1../...111.../11.111.11/...111.../..1...1../.1..1..1./....1....",
        ".1111111./.1.....1./.1.....1./.1...1.1./.1.....1./.1.....1./.1.....1./.1111111./.........",
        "....1..../..11111../111111111/..11111../....1..../11.....11/..11111../....1..../........."
    };
    static readonly Dictionary<CampusIcon,Texture2D> cache=new();
    public static void Icon(Rect r,CampusIcon key,Color color){
        if(!cache.TryGetValue(key,out var tex)){
            string[] rows=pixels[(int)key].Split('/');
            tex=new Texture2D(9,9,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var p=new Color32[81];for(int y=0;y<9;y++)for(int x=0;x<9;x++)if(rows[y][x]=='1')p[(8-y)*9+x]=new Color32(255,255,255,255);
            tex.SetPixels32(p);tex.Apply(false,true);cache[key]=tex;
        }
        GUI.DrawTexture(r,tex,ScaleMode.ScaleToFit,true,0,color,0,0);
    }
    public static bool Nav(Rect r,CampusIcon icon,string label,Color accent){
        bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);float mid=r.center.x;
        if(r.Contains(Event.current.mousePosition))CampusUI.Fill(r,new Color32(56,66,92,255),6);
        Icon(new Rect(mid-8,r.y+4,16,16),icon,accent);
        CampusUI.Label(new Rect(r.x,r.y+21,r.width,17),label,12,Paper,true,TextAnchor.MiddleCenter);
        return clicked;
    }
    public static void ModalBackground(float w,float h){CampusUI.Fill(new Rect(0,0,w,h),new Color(.06f,.085f,.14f,.57f),0);}
    public static void Header(float w,string title,string subtitle,CampusIcon icon,Color accent){
        CampusUI.Fill(new Rect(0,0,w,66),Navy,10);
        CampusUI.Fill(new Rect(13,14,39,39),accent,8);Icon(new Rect(21,22,23,23),icon,Navy);
        CampusUI.Label(new Rect(63,8,w-107,32),title,21,Paper,true);
        CampusUI.Label(new Rect(64,39,w-108,19),subtitle,12,accent);
    }
}
