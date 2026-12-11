using System.Collections.Generic;
using UnityEngine;

// Row-major cell order in CampusArt/enamel-icons. Each four rows share one illustration sheet.
internal enum CampusIcon
{
    College, Projects, Staff, Guide,
    Wallet, Tasks, Radio, Settings,
    Sail, Dock, Seats, Paint,
    Lab, Coin, Sun, Rain,
    Calendar, Broom, Room, Floors,
    Tree, Ball, Fish, Transit,
    Trophy, Cloud, Moon, Speed,
    Guard, Scholarship, Design, Feedback,
    Turnstile, Detector, Siren, Fire,
    Fence, Camera, Scanner, Graduate,
    Dining, Lounge, RaceCar, Art,
    Desks, Backpack, Headphones, Map,
    Upset, Tired, Calm, Happy,
    BusStop, Bus, Restroom, Star,
    Speaker, Graphics, PhotoCamera, Controller,
    Soup, Chalkboard, Coat, Robot
}

internal static class CampusPalette
{
    internal static readonly Color32 Navy=new(24,38,61,255), Teal=new(25,107,117,255), Paper=new(255,244,218,255),
        Peach=new(247,157,110,255), Mint=new(106,237,196,255), Violet=new(190,182,242,255), Sun=new(255,191,66,255),
        Line=new(214,216,201,255), Quiet=new(71,87,97,255);
    static readonly Color32 Edge=new(17,26,47,255), Cobalt=new(48,68,101,255);
    static Texture2D illustrations;

    public static void Icon(Rect r,CampusIcon key)
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(!illustrations)illustrations=Resources.Load<Texture2D>("CampusArt/enamel-icons");
        if(!illustrations)return;
        const int columns=4, rows=16;
        int cell=(int)key;
        var uv=new Rect((cell%columns)/(float)columns,1-(cell/columns+1)/(float)rows,1f/columns,1f/rows);
        float side=Mathf.Min(r.width,r.height);
        GUI.DrawTextureWithTexCoords(new Rect(r.center.x-side/2,r.center.y-side/2,side,side),illustrations,uv,true);
    }

    // A small nine-slice keeps the chamfer, glint and lower lip at the same pixel size on every panel.
    static readonly Dictionary<Color32,GUIStyle> enamel=new();
    static GUIStyle Enamel(Color32 color)
    {
        if(enamel.TryGetValue(color,out var style))return style;
        const int size=19;
        Color face=color;
        bool dark=face.grayscale<.49f;
        Color highlight=Color.Lerp(face,dark?new Color32(157,226,223,255):Paper,dark?.64f:.77f);
        Color lip=Color.Lerp(face,Edge,.48f);
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){
            filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            int horizontal=Mathf.Min(x,size-1-x),vertical=Mathf.Min(y,size-1-y);
            int corner=horizontal+vertical;
            Color pixel=face;
            if(corner<4)pixel=Color.clear;
            else if(horizontal==0 || vertical==0 || corner==4)pixel=Edge;
            else if(y>=size-3)pixel=lip;
            else if(y==1 || (x<5 && corner==5))pixel=highlight;
            else if(x==1)pixel=Color.Lerp(face,highlight,.55f);
            else if(horizontal==1 || y==size-4)pixel=Color.Lerp(face,lip,.55f);
            else if(y<5)pixel=Color.Lerp(face,highlight,.15f);
            pixels[(size-1-y)*size+x]=pixel;
        }
        texture.SetPixels32(pixels);texture.Apply(false,true);
        style=new GUIStyle {border=new RectOffset(6,6,6,6)};
        style.normal.background=texture;
        enamel.Add(color,style);
        return style;
    }

    public static void Tile(Rect r,Color color)
    {
        if(Event.current.type==EventType.Repaint)
            Enamel(color).Draw(r,GUIContent.none,false,false,false,false);
    }

    public static void Progress(Rect r,float fraction,int steps=10)
    {
        if(Event.current.type!=EventType.Repaint)return;
        CampusUI.Fill(r,Edge,1);
        float unit=(r.width-2)/steps;
        int lit=Mathf.CeilToInt(Mathf.Clamp01(fraction)*steps);
        for(int i=0;i<steps;i++){
            var bar=new Rect(r.x+1+i*unit,r.y+1,unit-1,r.height-2);
            CampusUI.Fill(bar,i<lit?Mint:Cobalt,0);
            if(i<lit && bar.height>=4)CampusUI.Fill(new Rect(bar.x,bar.y,bar.width,1),Paper,0);
        }
    }

    internal const float DockBottomSpace=57;
    internal static Rect DrawNavigationDock(float width,float height)
    {
        float w=Mathf.Min(504,width-12);
        var bar=new Rect((width-w)*.5f,height-DockBottomSpace,w,52);
        CampusUI.Fill(new Rect(bar.x+1,bar.y+3,w,48),new Color(.06f,.10f,.15f,.24f),11);
        Tile(bar,Navy);
        return bar;
    }

    internal static Rect DockCell(Rect bar,int index)
    {
        float step=(bar.width-8)/5;
        return new Rect(bar.x+4+step*index,bar.y+3,step,46);
    }

    public static bool Nav(Rect r,CampusIcon icon,string label,Color accent,bool active=false)
    {
        bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
        bool over=r.Contains(Event.current.mousePosition);
        Tile(new Rect(r.x+1,r.y,r.width-2,r.height),active?Sun:Color.Lerp(Cobalt,accent,over?.24f:.04f));
        float side=Mathf.Clamp(r.height-17,19,32);
        Icon(new Rect(r.center.x-side/2,r.y+1,side,side),icon);
        CampusUI.Label(new Rect(r.x+2,r.yMax-17,r.width-4,14),label,r.width<69?11:12,active?Navy:Paper,true,TextAnchor.MiddleCenter);
        return hit;
    }

    // Keep an entire touch target in the panel header, independent of the scrolling content.
    internal static bool CloseButton(Rect header)
    {
        float side = Mathf.Min(44, header.height - 4);
        var target = new Rect(header.xMax - side - 4, header.center.y - side / 2, side, side);
        return CampusUI.Button(target, "×", Teal, Paper, 21);
    }

    public static bool IconButton(Rect r,CampusIcon icon,string tooltip,Color body)
    {
        bool hit=GUI.Button(r,new GUIContent("",tooltip),GUIStyle.none);
        Tile(r,r.Contains(Event.current.mousePosition)?Color.Lerp(body,Paper,.14f):body);
        Icon(new Rect(r.x+4,r.y+2,r.width-8,r.height-7),icon);
        return hit;
    }

    public static void ModalBackground(float w,float h)=>CampusUI.Fill(new Rect(0,0,w,h),new Color(.045f,.075f,.13f,.57f),0);

    public static void Header(float w,string title,string subtitle,CampusIcon icon,Color accent)
    {
        Tile(new Rect(2,2,w-4,64),Navy);
        Icon(new Rect(12,10,44,44),icon);
        CampusUI.Label(new Rect(64,8,w-108,31),title,w<295?18:22,Paper,true);
        CampusUI.Label(new Rect(64,39,w-108,18),subtitle,w<295?11:12,accent);
    }
}
