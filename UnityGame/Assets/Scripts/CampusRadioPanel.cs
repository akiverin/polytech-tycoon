using System.Runtime.InteropServices;
using UnityEngine;

internal sealed class CampusRadioPanel
{
    static readonly Color Night=new Color32(28,48,61,255), Panel=new Color32(245,244,232,255),
        Dim=new Color32(77,98,99,255), Tint=new Color32(230,238,228,255), Mint=new Color32(161,226,194,255);
    const float Margin=15, Row=42;
    const string NameField="CampusPlaylistName";
    bool library=true, naming, creating, deletePending, focusName;
    int page;
    string editingId, draft;
    TouchScreenKeyboard nameKeyboard;
    GUIStyle input;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void CampusRadioShowName(float x,float y,float width,float height,
        float screenWidth,float screenHeight,int limit,string value);
    [DllImport("__Internal")] static extern string CampusRadioReadName();
    [DllImport("__Internal")] static extern void CampusRadioHideName();
    bool webFieldOpen, restoreKeyboardCapture;
    Rect webFieldBounds;
    Vector2Int webFieldScreen;
#endif

    CampusRadioState State=>CampusSound.Radio;
    CampusRadioList Editing=>State.Find(editingId);

    internal void Close()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if(webFieldOpen)
        {
            CampusRadioHideName();
            WebGLInput.captureAllKeyboardInput=restoreKeyboardCapture;
            webFieldOpen=false;
        }
#endif
        if(nameKeyboard!=null)nameKeyboard.active=false;
        nameKeyboard=null;
        naming=deletePending=false;
    }

    internal void PollKeyboard()
    {
        if(nameKeyboard==null)return;
        if(nameKeyboard.status==TouchScreenKeyboard.Status.Visible)
        {
            draft=nameKeyboard.text;
            return;
        }
        if(nameKeyboard.status==TouchScreenKeyboard.Status.Done && !string.IsNullOrEmpty(nameKeyboard.text))
            draft=nameKeyboard.text;
        nameKeyboard=null;
    }

    internal bool Draw(float screenWidth, float screenHeight)
    {
        CampusUI.Fill(new Rect(0,0,screenWidth,screenHeight),new Color(.035f,.09f,.11f,.68f),0);
        float width=Mathf.Min(screenWidth-18,564), height=Mathf.Min(screenHeight-18,752);
        var modal=new Rect((screenWidth-width)*.5f,(screenHeight-height)*.5f,width,height);
        CampusUI.Fill(new Rect(modal.x,modal.y+5,width,height),new Color(.02f,.10f,.12f,.6f),16);
        CampusPalette.Tile(modal,CampusPalette.Paper);
        GUI.BeginGroup(modal);
        float inner=width-2*Margin;
        CampusPalette.Icon(new Rect(Margin,9,30,30),CampusIcon.Radio);
        CampusUI.Label(new Rect(Margin+37,7,width-136,38),"Радио кампуса",24,CampusUI.Ink,true);
        bool close=Button(new Rect(width-80,9,65,33),"‹ Назад",Tint,CampusUI.Ink,12);
        var body=new Rect(Margin,51,inner,height-51);
        GUI.BeginGroup(body);
        bool compact=height<420;
        float playerHeight=compact?99:129;
        DrawPlayer(inner,playerHeight,compact);
        DrawCatalog(inner,playerHeight+10,height-51,modal.position+body.position,CampusViewport.Safe.width/screenWidth);
        GUI.EndGroup();
        GUI.EndGroup();
        return close;
    }

    void DrawPlayer(float width, float height, bool compact)
    {
        CampusUI.Fill(new Rect(0,0,width,height),Night,11);
        var track=CampusRadioLibrary.Get(CampusSound.SelectedTrack);
        float controlsY=height-42;
        CampusUI.Label(new Rect(12,5,width-24,28),track.Title,width<325?17:20,CampusUI.Cream,true);
        CampusUI.Label(new Rect(12,31,width-24,19),CampusSound.Failed?"Трек недоступен":CampusSound.Loading?"Загружаем трек…":track.Artist+" · "+State.SourceName,12,Mint);
        if(!compact)
        {
            float duration=CampusSound.Duration, position=CampusSound.Position;
            CampusUI.Label(new Rect(12,54,34,20),Clock(position),11,CampusUI.Cream);
            CampusUI.Label(new Rect(width-46,54,34,20),duration>0?Clock(duration):"–:––",11,CampusUI.Cream,false,TextAnchor.MiddleRight);
            SeekRail(new Rect(47,54,width-94,20),position,duration);
        }
        float slot=Mathf.Min(133,(width-119)*.5f), transport=(width-(slot+91))*.5f;
        if(Button(new Rect(transport,controlsY,41,33),"‹",new Color32(61,89,95,255),CampusUI.Cream,22))CampusSound.Skip(-1);
        if(Button(new Rect(transport+45,controlsY,slot,33),CampusSound.Failed?"Повторить":State.paused?"Играть":"Пауза",Mint,Night,13))CampusSound.PauseOrResume();
        if(Button(new Rect(transport+50+slot,controlsY,41,33),"›",new Color32(61,89,95,255),CampusUI.Cream,22))CampusSound.Skip(1);
    }

    static string Clock(float seconds) => (int)(seconds/60)+":"+((int)seconds%60).ToString("00");

    static void SeekRail(Rect rect, float position, float duration)
    {
        var ev=Event.current;
        int id=GUIUtility.GetControlID(FocusType.Passive,rect);
        if(duration>0)
        {
            switch(ev.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if(!rect.Contains(ev.mousePosition))break;
                    GUIUtility.hotControl=id;
                    goto case EventType.MouseDrag;
                case EventType.MouseDrag:
                    if(GUIUtility.hotControl!=id)break;
                    position=Mathf.InverseLerp(rect.x,rect.xMax,ev.mousePosition.x)*duration;
                    CampusSound.Seek(position);
                    ev.Use();
                    break;
                case EventType.MouseUp:
                    if(GUIUtility.hotControl==id){GUIUtility.hotControl=0;ev.Use();}
                    break;
            }
        }
        float width=duration<=0?0:rect.width*Mathf.Clamp01(position/duration);
        CampusUI.Fill(new Rect(rect.x,rect.y+8,rect.width,4),new Color32(75,101,110,255),2);
        if(width>0)CampusUI.Fill(new Rect(rect.x,rect.y+8,width,4),Mint,2);
        CampusUI.Fill(new Rect(rect.x+width-4,rect.y+6,8,8),Mint,4);
    }

    void DrawCatalog(float width, float y, float bottom, Vector2 bodyOrigin, float scale)
    {
        float half=(width-5)*.5f;
        if(Button(new Rect(0,y,half,33),"Библиотека",library?CampusUI.Green:Tint,library?CampusUI.Cream:CampusUI.Ink))
            ChangeTab(true);
        if(Button(new Rect(half+5,y,half,33),"Мои плейлисты",library?Tint:CampusUI.Green,library?CampusUI.Ink:CampusUI.Cream))
            ChangeTab(false);
        y+=40;
        var list=Editing;
        if(naming)
        {
            DrawName(width,y,bodyOrigin,scale);
            return;
        }
        if(library)
        {
            if(list!=null)
            {
                CampusUI.Label(new Rect(0,y,width-89,31),"В плейлист «"+list.name+"»",13,CampusUI.Green,true);
                if(Button(new Rect(width-87,y,87,31),"Готово",Tint,CampusUI.Ink))ChangeTab(false);
            }
            else
            {
                CampusUI.Label(new Rect(0,y,width-116,31),CampusRadioLibrary.Tracks.Length+" треков",13,Dim,true);
                if(Button(new Rect(width-113,y,113,31),"Включить радио",Tint,CampusUI.Ink,12))CampusSound.PlayMusic(null);
            }
            y+=36;
            int count=CampusRadioLibrary.Tracks.Length;
            var rows=Rows(width,y,bottom,count);
            for(int index=rows.start;index<rows.end;index++,y+=Row)
                DrawTrack(width,y,CampusRadioLibrary.Tracks[index],list,-1);
            return;
        }
        if(list==null)
        {
            if(Button(new Rect(0,y,width,34),"+ Новый плейлист",CampusUI.Gold,CampusUI.Ink,14,State.lists.Count<CampusRadioState.ListLimit))
                BeginName(null);
            y+=39;
            if(State.lists.Count==0)
                CampusUI.Label(new Rect(4,y,width-8,34),"Соберите подборку из любимых треков.",13,Dim);
            var rows=Rows(width,y,bottom,State.lists.Count);
            for(int index=rows.start;index<rows.end;index++,y+=Row)
            {
                var item=State.lists[index];
                bool active=State.ActiveList==item;
                CampusUI.Fill(new Rect(0,y,width,39),active?Mint:Tint,7);
                CampusUI.Label(new Rect(9,y,width-138,21),item.name,14,CampusUI.Ink,true);
                CampusUI.Label(new Rect(9,y+19,width-136,18),item.tracks.Count+" треков",12,Dim);
                if(Button(new Rect(width-119,y+4,72,31),"Открыть",Panel,CampusUI.Ink,12))Open(item);
                if(Button(new Rect(width-43,y+4,39,31),"",Night,CampusUI.Cream,14,item.tracks.Count>0))CampusSound.PlayMusic(item);
                PlayMark(width-27,y+13,item.tracks.Count>0?CampusUI.Cream:Dim,false);
            }
            return;
        }
        CampusUI.Label(new Rect(0,y,width-109,31),list.name,16,CampusUI.Ink,true);
        if(Button(new Rect(width-104,y,104,31),"‹ Плейлисты",Tint,CampusUI.Ink,12))Open(null);
        y+=36;
        if(deletePending)
        {
            float confirm=(width-5)*.61f;
            if(Button(new Rect(0,y,confirm,33),"Удалить плейлист",CampusUI.Gold,CampusUI.Ink,13))
            {
                State.Delete(list);
                Open(null);
            }
            if(Button(new Rect(confirm+5,y,width-confirm-5,33),"Отмена",Tint,CampusUI.Ink,12))deletePending=false;
            return;
        }
        float third=(width-10)/3;
        if(Button(new Rect(0,y,third,33),"+ Треки",CampusUI.Green,CampusUI.Cream))ChangeTab(true);
        if(Button(new Rect(third+5,y,third,33),"Имя",Tint,CampusUI.Ink))BeginName(list);
        if(Button(new Rect(2*(third+5),y,third,33),"Удалить",Tint,CampusUI.Ink))deletePending=true;
        y+=38;
        if(list.tracks.Count==0)
            CampusUI.Label(new Rect(4,y,width-8,34),"Добавьте треки из библиотеки.",13,Dim);
        var contents=Rows(width,y,bottom,list.tracks.Count);
        // Editing can change the number of rows during MouseUp.
        for(int index=contents.start;index<contents.end && index<list.tracks.Count;index++,y+=Row)
            DrawTrack(width,y,CampusRadioLibrary.Get(list.tracks[index]),list,index);
    }

    void DrawTrack(float width, float y, CampusRadioLibrary.Track track, CampusRadioList list, int index)
    {
        bool editing=index>=0, adding=list!=null && !editing;
        bool selected=track.Id==CampusSound.SelectedTrack;
        CampusUI.Fill(new Rect(0,y,width,39),selected?Mint:Tint,7);
        float actions=editing?97:adding?73:39;
        float titleWidth=width-39-actions;
        if(GUI.Button(new Rect(6,y+3,width-actions-8,33),GUIContent.none,GUIStyle.none))
        {
            if(selected && !State.paused && !CampusSound.Failed)CampusSound.PauseOrResume();
            else CampusSound.PlayMusic(editing?list:null,track.Id);
            CampusSound.Play("tap");
        }
        PlayMark(13,y+13,CampusUI.Green,selected && !State.paused);
        CampusUI.Label(new Rect(32,y,titleWidth,21),track.Title,13,CampusUI.Ink,true);
        CampusUI.Label(new Rect(32,y+19,titleWidth,18),track.Artist+(editing?"":" · "+track.License),11,Dim);
        if(editing)
        {
            bool canRaise=index>0, canLower=index+1<list.tracks.Count;
            if(Button(new Rect(width-94,y+4,27,31),"",Panel,CampusUI.Ink,15,canRaise))State.Move(list,index,index-1);
            MoveMark(width-84,y+13,canRaise?CampusUI.Ink:Color.Lerp(Dim,Panel,.6f),true);
            if(Button(new Rect(width-65,y+4,27,31),"",Panel,CampusUI.Ink,15,canLower))State.Move(list,index,index+1);
            MoveMark(width-55,y+13,canLower?CampusUI.Ink:Color.Lerp(Dim,Panel,.6f),false);
            if(Button(new Rect(width-36,y+4,32,31),"−",Panel,CampusUI.Ink,17))State.ToggleTrack(list,track.Id);
        }
        else
        {
            if(Button(new Rect(width-actions+3,y+4,31,31),"i",Panel,CampusUI.Ink,15))Application.OpenURL(track.Source);
            if(adding)
            {
                bool included=list.tracks.Contains(track.Id);
                if(Button(new Rect(width-35,y+4,31,31),included?"−":"+",included?CampusUI.Green:Panel,included?CampusUI.Cream:CampusUI.Ink,16))
                    State.ToggleTrack(list,track.Id);
            }
        }
    }

    (int start,int end) Rows(float width, float y, float bottom, int count)
    {
        float available=bottom-y-11;
        int size=Mathf.Max(1,Mathf.FloorToInt(available/Row));
        bool paginate=count>size;
        if(paginate)size=Mathf.Max(1,Mathf.FloorToInt((available-34)/Row));
        int pages=Mathf.Max(1,Mathf.CeilToInt((float)count/size));
        page=Mathf.Clamp(page,0,pages-1);
        if(paginate)
        {
            float footer=Mathf.Max(y+Row,bottom-39);
            var bounds=new Rect(0,y,width,footer-y);
            if(Event.current.type==EventType.ScrollWheel && bounds.Contains(Event.current.mousePosition))
            {
                page=Mathf.Clamp(page+(Event.current.delta.y>0?1:-1),0,pages-1);
                Event.current.Use();
            }
            if(Button(new Rect(0,footer,51,29),"‹",Tint,CampusUI.Ink,21,page>0))page--;
            if(Button(new Rect(width-51,footer,51,29),"›",Tint,CampusUI.Ink,21,page+1<pages))page++;
            CampusUI.Label(new Rect(53,footer,width-106,29),$"{page+1} / {pages}",12,Dim,true,TextAnchor.MiddleCenter);
        }
        return (page*size,Mathf.Min(count,(page+1)*size));
    }

    void DrawName(float width, float y, Vector2 bodyOrigin, float scale)
    {
        CampusUI.Label(new Rect(0,y,width,25),creating?"Новый плейлист":"Название плейлиста",15,CampusUI.Ink,true);
        var field=new Rect(0,y+29,width,39);
#if UNITY_WEBGL && !UNITY_EDITOR
        bool nativeField=Input.touchSupported;
#else
        bool nativeField=Input.touchSupported && TouchScreenKeyboard.isSupported;
#endif
        var ev=Event.current;
        bool submit=!nativeField && ev.type==EventType.KeyDown && (ev.keyCode==KeyCode.Return || ev.keyCode==KeyCode.KeypadEnter);
        if(submit)ev.Use();
        CampusUI.Fill(field,Tint,7);
        if(nativeField)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(ev.type==EventType.Repaint)ShowWebNameField(CampusViewport.CanvasBounds(field,bodyOrigin,scale));
#else
            CampusUI.Label(new Rect(9,y+29,width-18,39),string.IsNullOrEmpty(draft)?"Название":draft,
                15,string.IsNullOrEmpty(draft)?Dim:CampusUI.Ink);
            if(ev.rawType==EventType.MouseUp && field.Contains(ev.mousePosition) && nameKeyboard==null)
                nameKeyboard=TouchScreenKeyboard.Open(draft,TouchScreenKeyboardType.Default,
                    autocorrection:false,multiline:false,secure:false,alert:false,textPlaceholder:"Название",characterLimit:CampusRadioState.NameLimit);
#endif
        }
        else
        {
            if(input==null)
            {
                input=new GUIStyle(GUI.skin.textField){font=CampusWorld.Typeface,fontSize=15,padding=new RectOffset(9,9,8,6)};
                input.normal.textColor=input.focused.textColor=CampusUI.Ink;
                input.normal.background=input.hover.background=input.focused.background=null;
            }
            GUI.SetNextControlName(NameField);
            Color previousCursor=GUI.skin.settings.cursorColor;
            GUI.skin.settings.cursorColor=CampusUI.Green;
            draft=GUI.TextField(field,draft,CampusRadioState.NameLimit,input);
            GUI.skin.settings.cursorColor=previousCursor;
            if(focusName && ev.type==EventType.Repaint)
            {
                GUI.FocusControl(NameField);
                focusName=false;
            }
        }
        float half=(width-5)*.5f;
        if(Button(new Rect(0,y+76,half,35),"Отмена",Tint,CampusUI.Ink))Close();
        if(Button(new Rect(half+5,y+76,half,35),creating?"Создать":"Сохранить",CampusUI.Gold,CampusUI.Ink) || submit)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(webFieldOpen)draft=CampusRadioReadName()??draft;
#endif
            if(creating)Open(State.Create(draft));
            else if(Editing!=null)State.Rename(Editing,draft);
            Close();
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    void ShowWebNameField(Rect bounds)
    {
        var screen=new Vector2Int(Screen.width,Screen.height);
        if(webFieldOpen && bounds==webFieldBounds && screen==webFieldScreen)return;
        if(!webFieldOpen)
        {
            restoreKeyboardCapture=WebGLInput.captureAllKeyboardInput;
            WebGLInput.captureAllKeyboardInput=false;
        }
        CampusRadioShowName(bounds.x,bounds.y,bounds.width,bounds.height,screen.x,screen.y,CampusRadioState.NameLimit,draft);
        webFieldOpen=true;
        webFieldBounds=bounds;
        webFieldScreen=screen;
    }
#endif

    void BeginName(CampusRadioList list)
    {
        creating=list==null;
        draft=list?.name??"";
        naming=focusName=true;
    }

    void Open(CampusRadioList list)
    {
        editingId=list?.id;
        page=0;
        deletePending=false;
    }

    void ChangeTab(bool showLibrary)
    {
        if(library==showLibrary)return;
        library=showLibrary;
        page=0;
        deletePending=false;
        Close();
    }

    static void MoveMark(float x, float y, Color color, bool up)
    {
        float head=up?y:y+12;
        float sign=up?1:-1;
        CampusUI.Fill(new Rect(x+3,y+1,2,12),color,0);
        CampusUI.Fill(new Rect(x+1,head+sign*2,6,2),color,0);
        CampusUI.Fill(new Rect(x-1,head+sign*4,10,2),color,0);
    }

    static void PlayMark(float x, float y, Color color, bool playing)
    {
        if(playing)
        {
            CampusUI.Fill(new Rect(x,y,3,12),color,0);
            CampusUI.Fill(new Rect(x+6,y,3,12),color,0);
            return;
        }
        for(int i=0;i<5;i++)CampusUI.Fill(new Rect(x+i*2,y+i,2,12-i*2),color,0);
    }

    static bool Button(Rect rect, string text, Color fill, Color ink, int size=13, bool enabled=true)
    {
        bool previous=GUI.enabled;
        GUI.enabled=previous && enabled;
        bool hit=GUI.Button(rect,GUIContent.none,GUIStyle.none);
        GUI.enabled=previous;
        if(!enabled)fill=Color.Lerp(fill,Panel,.58f);
        else if(rect.Contains(Event.current.mousePosition))fill=Color.Lerp(fill,ink,.12f);
        CampusPalette.Tile(rect,fill);
        CampusUI.Label(rect,text,size,enabled?ink:Dim,true,TextAnchor.MiddleCenter);
        if(hit)CampusSound.Play("tap");
        return hit;
    }
}
