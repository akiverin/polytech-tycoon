using UnityEngine;

public sealed partial class CampusFloors
{
    static readonly CampusSkill[] StudyBranches = { CampusSkill.Canteen, CampusSkill.Transit, CampusSkill.Park };
    static readonly string[] BranchNames = { "Питание", "Транспорт", "Парк" };
    static readonly Color32[] BranchColors = { new(255,183,120,255), new(166,201,255,255), new(116,225,182,255) };
    static readonly Color MapBack = new Color32(27,45,63,255), MapLine = new Color32(100,126,139,255);
    Texture2D skillPanorama;
    CampusSkill selectedSkill = CampusSkill.Canteen;
    int studyBranch;
    Vector2 skillScroll;

    internal void OpenSkills() => Desk(DeskTab.Skills);
    internal bool ViewingSkills => desk == DeskTab.Skills;
    internal bool ViewingFinances => desk == DeskTab.Finance;
    internal void CloseStudyDesk() { if (ViewingSkills || ViewingFinances) desk = DeskTab.Closed; }

    static (string label, CampusIcon icon, int rank, int fork) Station(CampusSkill skill) => skill switch
    {
        CampusSkill.Canteen        => ("Столовая", CampusIcon.Dining, 0, 0),
        CampusSkill.CanteenService => ("Обслуживание", CampusIcon.Soup, 1, -1),
        CampusSkill.Clinic         => ("Медпункт", CampusIcon.Calm, 1, 1),
        CampusSkill.CanteenMenu    => ("Меню", CampusIcon.Guide, 2, 0),
        CampusSkill.Transit        => ("Остановки", CampusIcon.BusStop, 0, 0),
        CampusSkill.Bus            => ("Автобус", CampusIcon.Bus, 1, -1),
        CampusSkill.Tram           => ("Трамвай", CampusIcon.Transit, 2, -1),
        CampusSkill.Parking        => ("Парковка", CampusIcon.RaceCar, 1, 1),
        CampusSkill.Security       => ("Охрана", CampusIcon.Guard, 2, 1),
        CampusSkill.Park           => ("Парк", CampusIcon.Tree, 0, 0),
        CampusSkill.Sport          => ("Спорт", CampusIcon.Ball, 1, -1),
        CampusSkill.Engineering    => ("Инженерия", CampusIcon.Lab, 2, -1),
        CampusSkill.Fishing        => ("Рыбалка", CampusIcon.Fish, 1, 1),
        CampusSkill.Marina         => ("Причал", CampusIcon.Sail, 2, 1),
        _ => (skill.ToString(), CampusIcon.Star, 0, 0)
    };

    static Rect StationRect(Rect area, CampusSkill skill, bool compact)
    {
        var station = Station(skill);
        float w = Mathf.Min(134, area.width*.46f);
        float x = area.center.x + station.fork*area.width*.245f;
        return new Rect(x-w/2, area.y+(compact?5:29)+station.rank*55, w, 41);
    }

    void DrawStudyBranch(Rect area, int index, bool compact)
    {
        var branch = StudyBranches[index];
        Color accent = BranchColors[index];
        Fill(area, MapBack, 5);
        if (!compact) Label(new Rect(area.x,area.y,area.width,26),BranchNames[index],13,true,true,accent);
        foreach (var node in CampusSkillTree.Nodes)
        {
            if (node.Branch != branch || !node.Prerequisite.HasValue) continue;
            var child = StationRect(area,node.Id,compact);
            var parent = StationRect(area,node.Prerequisite.Value,compact);
            Color line = State.HasSkill(node.Prerequisite.Value) ? accent : MapLine;
            float mid = parent.yMax+5;
            Fill(new Rect(parent.center.x-1,parent.yMax,2,mid-parent.yMax+1),line);
            Fill(new Rect(Mathf.Min(parent.center.x,child.center.x)-1,mid,Mathf.Abs(child.center.x-parent.center.x)+2,2),line);
            Fill(new Rect(child.center.x-1,mid,2,child.y-mid),line);
        }
        foreach (var node in CampusSkillTree.Nodes)
        {
            if (node.Branch != branch) continue;
            Rect card = StationRect(area,node.Id,compact);
            bool studied = State.HasSkill(node.Id), selected = selectedSkill == node.Id;
            bool available = node.Prerequisite == null || State.HasSkill(node.Prerequisite.Value);
            bool hover = card.Contains(Event.current.mousePosition);
            Fill(card, selected ? CampusPalette.Sun : studied ? accent : available ? MapLine : new Color32(69,88,103,255),3);
            Color body = studied ? Color.Lerp(MapBack,accent,.24f) : hover ? new Color32(59,79,97,255) : MapBack;
            int rim = selected ? 2 : 1;
            Fill(new Rect(card.x+rim,card.y+rim,card.width-2*rim,card.height-2*rim),body,2);
            var station = Station(node.Id);
            CampusPalette.Icon(new Rect(card.center.x-10,card.y+2,20,20),station.icon);
            Label(new Rect(card.x+2,card.y+22,card.width-4,17),station.label,card.width<98?10:12,true,true,
                available || studied ? Cream : new Color32(183,198,200,255));
            if (studied) Label(new Rect(card.xMax-17,card.y+1,15,16),"✓",13,true,true,accent);
            if (GUI.Button(card,GUIContent.none,GUIStyle.none))
            {
                selectedSkill=node.Id;studyBranch=index;CampusSound.Play("tap");
            }
        }
    }

    void DrawSkillTree()
    {
        CampusPalette.ModalBackground(Width,Height);
        float w=Mathf.Min(916,Width-12);
        bool compact=w<650;
        float h=Mathf.Min(compact?479:426,Height-14);
        float header=compact?75:100;
        GUI.BeginGroup(new Rect((Width-w)/2,(Height-h)/2,w,h+3));
        Plate(new Rect(0,0,w,h),Cream);
        Fill(new Rect(2,2,w-4,header-2),Navy,4);
        if(!skillPanorama)skillPanorama=Resources.Load<Texture2D>("CampusArt/skill-panorama");
        float artStart=compact?w*.63f:w*.43f;
        if(skillPanorama)
        {
            var art=new Rect(artStart,3,w-artStart-3,header-5);
            GUI.DrawTexture(art,skillPanorama,ScaleMode.ScaleAndCrop);
            for (int i=0;i<24;i++) { Color fade=Navy;fade.a=1-i/24f;Fill(new Rect(art.x+i*2,art.y,2,art.height),fade); }
        }
        Label(new Rect(16,6,w*.6f,19),"УНИВЕРСИТЕТ  /  РАЗВИТИЕ",10,true,false,CampusPalette.Mint);
        Label(new Rect(15,compact?22:25,w-70,compact?26:35),"Дерево навыков",compact?21:28,true,false,Cream);
        Label(new Rect(16,compact?49:64,w-71,20),"Очки навыков: "+State.SkillPoints+"    ·    Ур. "+State.Level,compact?12:14,true,false,CampusPalette.Sun);
        if(Button(new Rect(w-40,9,30,30),"×")){Desk(DeskTab.Closed);GUI.EndGroup();return;}

        float inner=w-20;
        float branchBar=compact?39:0;
        float graphHeight=compact?166:186;
        float detailHeight=compact?167:112;
        float content=branchBar+graphHeight+8+detailHeight+7;
        var view=new Rect(10,header+7,inner,h-header-14);
        var original=GUI.skin;
        GUI.skin=DeskScrollSkin(original);
        float cw=inner-(content>view.height?14:0);
        skillScroll=GUI.BeginScrollView(view,skillScroll,new Rect(0,0,cw,content),false,false);
        if(compact)
        {
            float tab=cw/3;
            for(int i=0;i<StudyBranches.Length;i++)
                if(Button(new Rect(i*tab,0,tab-2,33),BranchNames[i],i==studyBranch))
                {
                    if(studyBranch!=i)selectedSkill=StudyBranches[i];
                    studyBranch=i;
                }
            // The branch selectors carry the headings on small screens.
            DrawStudyBranch(new Rect(0,branchBar,cw,graphHeight),studyBranch,true);
        }
        else
        {
            float col=(cw-12)/3;
            for(int i=0;i<StudyBranches.Length;i++) DrawStudyBranch(new Rect(i*(col+6),0,col,graphHeight),i,false);
        }
        DrawSkillDetail(new Rect(0,branchBar+graphHeight+7,cw,detailHeight),compact);
        GUI.EndScrollView();
        GUI.skin=original;
        GUI.EndGroup();
    }

    void DrawSkillDetail(Rect box,bool compact)
    {
        foreach(var node in CampusSkillTree.Nodes)
        {
            if(node.Id!=selectedSkill)continue;
            Fill(box,new Color32(233,231,211,255),5);
            float actionWidth=compact?box.width-22:187;
            float copyWidth=compact?box.width-24:box.width-actionWidth-37;
            CampusPalette.Icon(new Rect(box.x+11,box.y+9,27,27),Station(node.Id).icon);
            Label(new Rect(box.x+43,box.y+5,copyWidth-32,32),node.Title,compact?17:19,true);
            Label(new Rect(box.x+12,box.y+38,copyWidth,compact?49:40),node.Description,compact?13:14,false,false,Navy,true);
            bool known=State.HasSkill(node.Id);
            string reason=State.SkillRequirement(node.Id);
            string detail=known?"Навык изучен. Оснащение оплачивается из бюджета.":
                reason??"После изучения объект можно оплатить из бюджета.";
            Label(new Rect(box.x+12,box.y+(compact?86:78),copyWidth,compact?33:28),detail,12,true,false,Slate,true);
            var action=new Rect(compact?box.x+11:box.xMax-actionWidth-12,compact?box.yMax-43:box.center.y-20,actionWidth,36);
            if(Button(action,known?"Изучено":"Изучить · 1 очко",true,!known && reason==null))
            {
                State.BuySkill(node.Id);
                CampusSound.Play("tap");
            }
            break;
        }
    }
}
