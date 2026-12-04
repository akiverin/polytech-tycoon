using System.Collections.Generic;
using UnityEngine;

public sealed partial class CampusStudentCards
{
    readonly List<StudentReport> reports=new(7);
    StudentReport? mapReport;
    int reportTab,reportFrame=-1;
    StudentConcern? lastConcern;
    bool profilePage;
    GUIStyle sentence;

    void ResetReportCard()
    {
        profileScroll=Vector2.zero;reports.Clear();reportFrame=-1;reportTab=0;profilePage=false;lastConcern=null;mapReport=null;
    }

    void UpdateReports(CampusActor person,FloorPlan plan,int seed)
    {
        if(reportFrame==Time.frameCount)return;
        reportFrame=Time.frameCount;
        CampusStudentFeedback.Collect(reports,floors.GameState,person,plan,seed);
        if(reports.Count==0){reportTab=0;lastConcern=null;return;}
        reportTab=Mathf.Min(reportTab,reports.Count-1);
        for(int i=0;i<reports.Count;i++){
            if(reports[i].Concern!=lastConcern)continue;
            reportTab=i;break;
        }
        lastConcern=reports[reportTab].Concern;
    }

    void StepReport(int direction)
    {
        reportTab=(reportTab+direction+reports.Count)%reports.Count;
        lastConcern=reports[reportTab].Concern;
        CampusSound.Play("tap");
    }

    GUIStyle SentenceStyle(int size)
    {
        sentence??=new GUIStyle(GUI.skin.label){font=CampusWorld.Typeface,wordWrap=true,
            clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
        sentence.fontSize=size;
        return sentence;
    }

    float ReportCardHeight(float width)
    {
        if(profilePage)return 286;
        float quotation=SentenceStyle(14).CalcHeight(new GUIContent(reports[reportTab].Quote),width-30);
        return 246+Mathf.Max(22,Mathf.Ceil(quotation));
    }

    void Wrap(Rect area,string value,int size,Color color)
    {
        var style=SentenceStyle(size);
        style.alignment=TextAnchor.UpperLeft;style.normal.textColor=color;
        GUI.Label(area,value,style);
    }

    static Rect StudentSafeRect(float scale)
    {
        var area=Screen.safeArea;
        return new Rect(area.x/scale,(Screen.height-area.yMax)/scale,area.width/scale,area.height/scale);
    }

    static Rect Docked(Rect safe,float width,float height,float bottom)
    {
        bool side=safe.width>=560 && safe.width>safe.height*1.08f;
        return new Rect(side?safe.xMax-width-12:safe.center.x-width*.5f,safe.yMax-height-bottom,width,height);
    }

    void DrawReportTabs(float width,float y)
    {
        float half=(width-30)*.5f;
        if(CampusUI.Button(new Rect(12,y,half,32),"Ситуации · "+reports.Count,
            profilePage?CampusUI.Soft:CampusPalette.Teal,profilePage?CampusUI.Ink:CampusPalette.Paper,13))profilePage=false;
        if(CampusUI.Button(new Rect(18+half,y,half,32),"О студенте",
            profilePage?CampusPalette.Teal:CampusUI.Soft,profilePage?CampusPalette.Paper:CampusUI.Ink,13))profilePage=true;
        if(half>=142){
            CampusPalette.Icon(new Rect(17,y+5,21,21),CampusIcon.Feedback);
            CampusPalette.Icon(new Rect(23+half,y+5,21,21),CampusIcon.Backpack);
        }
    }

    void DrawStudentReport(float width,float top,float bottom,bool compact)
    {
        var report=reports[reportTab];
        bool multiple=reports.Count>1;
        float titleSpace=multiple?122:50;
        CampusUI.Fill(new Rect(12,top,width-24,28),new Color32(246,227,184,255),5);
        CampusPalette.Icon(new Rect(14,top+2,24,24),report.Icon);
        CampusUI.Label(new Rect(41,top,width-titleSpace,27),report.Title,14,CampusUI.Ink,true);
        if(multiple){
            if(CampusUI.Button(new Rect(width-90,top+1,26,26),"‹",CampusUI.Cream,CampusUI.Ink,19))StepReport(-1);
            CampusUI.Label(new Rect(width-62,top+1,22,25),$"{reportTab+1}/{reports.Count}",10,CampusUI.Ink,true,TextAnchor.MiddleCenter);
            if(CampusUI.Button(new Rect(width-38,top+1,26,26),"›",CampusUI.Cream,CampusUI.Ink,19))StepReport(1);
        }
        float buttonHeight=compact?33:37;
        float action=bottom-buttonHeight-2;
        float place=compact?action:action-20;
        float body=top+33;
        Wrap(new Rect(14,body,width-28,Mathf.Max(16,place-body)),"«"+report.Quote+"»",compact?12:14,CampusUI.Ink);
        if(!compact)CampusUI.Label(new Rect(14,place,width-28,17),report.Place,12,CampusUI.Green,true);
        if(CampusUI.Button(new Rect(12,action,width-24,buttonHeight),report.Action==StudentFollowUp.Scholarships?
            "К стипендиям":"Показать на карте",CampusPalette.Mint,CampusPalette.Navy,14)){
            Close();
            if(report.Action==StudentFollowUp.Scholarships)floors.OpenReportAction(report);
            else {floors.CenterStudentReport(report);mapReport=report;CampusSound.Play("tap");}
        }
        CampusPalette.Icon(new Rect(20,action+5,23,23),report.Action==StudentFollowUp.Scholarships?CampusIcon.Scholarship:CampusIcon.Map);
    }

    bool ReportVisible=>mapReport.HasValue && floors && !Opened && floors.IsShowing(mapReport.Value) &&
        !floors.ManagementVisible && !CampusOptions.Blocked && !CampusServices.Blocked && !CampusTasks.Blocked &&
        !CampusTransitPanel.Blocked && !CampusProjects.Blocked;

    Rect ReportPanel(float scale)
    {
        var safe=StudentSafeRect(scale);
        return Docked(safe,Mathf.Min(safe.width-16,410),108,61);
    }

    internal static bool OverReport(Vector2 point)
    {
        if(!instance || !instance.ReportVisible)return false;
        float s=CampusOptions.InterfaceScale;
        return instance.ReportPanel(s).Contains(new Vector2(point.x/s,(Screen.height-point.y)/s));
    }

    void DrawReportMap()
    {
        if(!ReportVisible)return;
        var report=mapReport.Value;
        float scale=CampusOptions.InterfaceScale;
        var matrix=GUI.matrix;var depth=GUI.depth;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-25;
        var panel=ReportPanel(scale);
        var world=GetComponent<CampusWorld>();
        var pointOnMap=report.Building==0?report.Point:new CampusFloorSpace(report.Building,report.Floor).WorldPoint(report.Point);
        var screen=world.Cam.WorldToScreenPoint(pointOnMap);
        var safe=StudentSafeRect(scale);
        var point=new Vector2(screen.x/scale,(Screen.height-screen.y)/scale);
        if(screen.z>0 && safe.Contains(point) && !panel.Contains(point)){
            var pin=new Rect(point.x-15,point.y-40,30,30);
            CampusUI.Fill(new Rect(point.x-5,point.y-13,10,7),CampusUI.Ink,0);
            CampusUI.Fill(new Rect(point.x-2,point.y-7,4,7),CampusUI.Ink,0);
            CampusPalette.Tile(pin,CampusPalette.Sun);
            CampusPalette.Icon(new Rect(pin.x+2,pin.y+1,26,26),report.Icon);
        }
        CampusPalette.Tile(panel,CampusUI.Cream);
        GUI.BeginGroup(panel);
        CampusPalette.Icon(new Rect(8,5,24,24),report.Icon);
        CampusUI.Label(new Rect(34,5,panel.width-85,24),report.Place,14,CampusUI.Ink,true);
        if(CampusUI.Button(new Rect(panel.width-39,7,30,28),"×",CampusPalette.Navy,CampusPalette.Paper,19))mapReport=null;
        Wrap(new Rect(13,35,panel.width-26,33),report.Recommendation,13,CampusUI.Ink);
        var caption=report.Action switch {
            StudentFollowUp.Cleaning=>"Управление уборкой",StudentFollowUp.Transport=>"Транспорт кампуса",
            StudentFollowUp.Security=>"Управление охраной",_=>"Открыть карточку места"
        };
        if(CampusUI.Button(new Rect(11,70,panel.width-22,31),caption,CampusPalette.Mint,CampusPalette.Navy,13)){
            mapReport=null;floors.OpenReportAction(report);
        }
        GUI.EndGroup();GUI.matrix=matrix;GUI.depth=depth;
    }
}
