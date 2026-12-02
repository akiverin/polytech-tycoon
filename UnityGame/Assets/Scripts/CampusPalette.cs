using System.Collections.Generic;
using UnityEngine;

internal enum CampusIcon { College, Sail, Staff, Guide, Calendar, Broom, Wallet, Sun, Room, Floors, Seats, Paint, Lab, Tree, Ball, Fish, Transit }

internal static class CampusPalette
{
    internal static readonly Color32 Navy=new(36,32,63,255), Teal=new(25,109,137,255), Paper=new(255,245,219,255),
        Peach=new(255,154,99,255), Mint=new(112,241,199,255), Violet=new(191,166,255,255), Sun=new(255,207,69,255), Line=new(218,215,196,255), Quiet=new(75,92,98,255);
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
        "....1..../..11111../111111111/..11111../....1..../11.....11/..11111../....1..../.........",
        ".111...../.1......./.1...111./.1...1.../.111.1.../.111.111./.1.1.111./.1.1.1.1./.....1.1.",
        ".111111../.1....1../.111111../......1../...1111../...1...../..111..../..111..../..111....",
        "...111.../...1.1.../...1.1.../..11.11../..1...1../.1111111./.1..1..1./.1111111./.........",
        "....1..../...111.../..11111../.1111111./..11111../...111.../....1..../....1..../...111...",
        "...111.../..1...1../.11...11./1..111..1/1..111..1/1.1...1.1/.11...11./..1...1../...111...",
        "........./........./..111..../.11.11..1/111111111/.11111..1/..111..../........./.........",
        "........./..11111../.1111111./.1..1..1./.1..1..1./.1111111./.11...11./.1111111./..1...1.."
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
    static void Cut(Rect r,Color color,int step){
        CampusUI.Fill(new Rect(r.x+step,r.y,r.width-2*step,r.height),color,0);
        CampusUI.Fill(new Rect(r.x,r.y+step,r.width,r.height-2*step),color,0);
    }
    public static void Tile(Rect r,Color color){
        Cut(r,new Color32(38,28,61,255),3);
        Rect inner=new Rect(r.x+2,r.y+2,r.width-4,r.height-5);
        Cut(inner,Color.Lerp(color,new Color32(51,32,78,255),.34f),2);
        inner.height-=3;
        Cut(inner,color,2);
        CampusUI.Fill(new Rect(inner.x+3,inner.y,inner.width-6,1),Color.Lerp(color,Color.white,.58f),0);
    }
    public static void Progress(Rect r,float fraction){
        CampusUI.Fill(r,Navy,0);
        float unit=(r.width-2)/10f;
        for(int i=0;i<10;i++)CampusUI.Fill(new Rect(r.x+1+i*unit,r.y+1,unit-1,r.height-2),i<Mathf.Clamp01(fraction)*10?Mint:new Color32(79,74,111,255),0);
    }
    public static void Coin(Rect r){
        Cut(r,new Color32(87,48,67,255),4);
        Cut(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color32(230,136,35,255),3);
        Cut(new Rect(r.x+3,r.y+2,r.width-7,r.height-7),Sun,2);
        CampusUI.Label(r,"₽",13,Navy,true,TextAnchor.MiddleCenter);
    }
    // Two-tone pixel objects sit on the dock at a fixed size even when the map zooms.
    static readonly string[] dockArt={
        "......gg......./......gyy....../.....vvv......./....vvvvv....../...vwwwwwv...../..vwwgggwwv..../.vvvvvvvvvvv.../...ywwwwwy...../...yckckcy...../...ywwwwwy...../...yckckcy...../...ywwkwwy...../..yyyyyyyyy..../.vvvvvvvvvvv...",
        ".......gg....../.......gyy...../......wk......./.....wwkc....../....wwpkcc...../...wwppkccc..../..wwpppkcccc.../.wpppppkccccc../.......k......./.yyyyyyyyyyyy../..pppppppppp.../...vvvvvvvv..../.cc..ccc..ccc../..cccccc.cc....",
        "....ggg......../...gyyyg..vv.../...gwyyg.vyyv../....yyy..vyyv../....pwp...yy.../...cccc..vwwv../..ccwccc.vvvv../..cwwwccvvvvvv./..ccwccc.vvvv../..cccccc..vvv../...kkkk...kkk../...kk.k...k.k../...kk.kk..kk.k./...............",
        ".............../..vvvv...vvvv../.vwwwwv.vyyyyv./.vwwwwwvyyyyyv./.vwwkkwvygkgyv./.vwwwwwvyyyyyv./.vwwkkwvygkgyv./.vwwwwwvyyyyyv./.vwwkkwvyyyyyv./.vwwwwwvyyyyyv./.vcccccvgppppv./..vvvvvvvvvvv../......vvv....../...............",
        "....k.....k..../..ggwgggggwgg../.gppwpppppwppg./.gpppppppppppg./.gwwwwwwwwwwwg./.gwccwccwccwwg./.gwccwccwccwwg./.gwwwwwwwwwwwg./.gwccwyywccwwg./.gwccwyywccwwg./.gwwwwwwwwwwwg./.ggggggggggggg./..vvvvvvvvvvv../..............."
    };
    static readonly Texture2D[] dockTextures=new Texture2D[5];
    static void DockIcon(Rect rect,CampusIcon key,Color accent){
        int i=(int)key;
        if(i>=dockArt.Length){Icon(rect,key,accent);return;}
        if(!dockTextures[i]){
            var rows=dockArt[i].Split('/');var tex=new Texture2D(15,14,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[210];
            for(int y=0;y<14;y++)for(int x=0;x<rows[y].Length && x<15;x++){
                char c=rows[y][x];
                colors[(13-y)*15+x]=c switch{'g'=>new Color32(167,103,54,255),'y'=>Sun,'w'=>Paper,'p'=>Peach,'c'=>Mint,'v'=>Violet,'k'=>Navy,_=>new Color32(0,0,0,0)};
            }
            tex.SetPixels32(colors);tex.Apply(false,true);dockTextures[i]=tex;
        }
        GUI.DrawTexture(rect,dockTextures[i],ScaleMode.ScaleToFit,true);
    }
    public static bool Nav(Rect r,CampusIcon icon,string label,Color accent,bool active=false){
        bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);float mid=r.center.x;
        var tile=new Rect(r.x+2,r.y+2,r.width-4,r.height-4);
        Color baseColor=Color.Lerp(new Color32(45,50,82,255),accent,r.Contains(Event.current.mousePosition)?.27f:.12f);
        CampusUI.Fill(tile,active?accent:baseColor,6);
        DockIcon(new Rect(mid-12,r.y+4,24,19),icon,active?Navy:accent);
        CampusUI.Label(new Rect(r.x,r.y+21,r.width,15),label,r.width<69?11:12,active?Navy:Paper,true,TextAnchor.MiddleCenter);
        return clicked;
    }
    public static void ModalBackground(float w,float h){CampusUI.Fill(new Rect(0,0,w,h),new Color(.06f,.085f,.14f,.57f),0);}
    public static void Header(float w,string title,string subtitle,CampusIcon icon,Color accent){
        CampusUI.Fill(new Rect(3,3,w-6,63),new Color32(40,42,72,255),8);
        CampusUI.Fill(new Rect(13,61,w-26,1),Color.Lerp(Navy,accent,.37f),0);
        Tile(new Rect(14,14,39,39),accent);Icon(new Rect(22,22,23,23),icon,Navy);
        CampusUI.Label(new Rect(64,8,w-108,31),title,w<295?18:22,Paper,true);
        CampusUI.Label(new Rect(64,39,w-108,18),subtitle,w<295?11:12,accent);
    }
}
