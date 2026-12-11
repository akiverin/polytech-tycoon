using UnityEngine;

public sealed partial class CampusFloors
{
    static readonly Color MapBack = new Color32(27,45,63,255), MapLine = new Color32(104,128,141,255);
    Texture2D skillPanorama;
    CampusSkill selectedSkill = CampusSkill.Canteen;
    Vector2 skillScroll;

    // Breadth is measured in leaf nodes, so adding a specialisation moves its
    // siblings together with their descendants and keeps the connectors apart.
    readonly float[] skillBreadth = new float[CampusSkillTree.Nodes.Length];
    readonly int[] skillDepth = new int[CampusSkillTree.Nodes.Length];
    readonly Rect[] skillCards = new Rect[CampusSkillTree.Nodes.Length];
    int skillLeaves, skillTiers;
    internal void OpenSkills() => Desk(DeskTab.Skills);
    internal bool ViewingSkills => desk == DeskTab.Skills;
    internal bool ViewingFinances => desk == DeskTab.Finance;
    internal void CloseStudyDesk() { if (ViewingSkills || ViewingFinances) desk = DeskTab.Closed; }

    static (string label, CampusIcon icon) Station(CampusSkill skill) => skill switch
    {
        CampusSkill.Rectorate      => ("Ректорат", CampusIcon.College),
        CampusSkill.Canteen        => ("Столовая", CampusIcon.Dining),
        CampusSkill.CanteenService => ("Раздача", CampusIcon.Soup),
        CampusSkill.CanteenMenu    => ("Меню", CampusIcon.Guide),
        CampusSkill.Clinic         => ("Медпункт", CampusIcon.Calm),
        CampusSkill.Cleaning       => ("Уборка", CampusIcon.Broom),
        CampusSkill.Faculty        => ("Кадры", CampusIcon.Staff),
        CampusSkill.Transit        => ("Остановки", CampusIcon.BusStop),
        CampusSkill.Bus            => ("Автобусы", CampusIcon.Bus),
        CampusSkill.Tram           => ("Трамваи", CampusIcon.Transit),
        CampusSkill.Parking        => ("Парковка", CampusIcon.RaceCar),
        CampusSkill.Guards         => ("Охрана", CampusIcon.Guard),
        CampusSkill.Security       => ("Ограда и КПП", CampusIcon.Fence),
        CampusSkill.Park           => ("Парк", CampusIcon.Tree),
        CampusSkill.Sport          => ("Спорт", CampusIcon.Ball),
        CampusSkill.Engineering    => ("Полигон", CampusIcon.Lab),
        CampusSkill.Fishing        => ("Рыбалка", CampusIcon.Fish),
        CampusSkill.Marina         => ("Яхт-клуб", CampusIcon.Sail),
        CampusSkill.Workshops      => ("Мастерские", CampusIcon.Design),
        _ => (skill.ToString(), CampusIcon.Star)
    };

    static Color BranchInk(CampusSkill branch) => branch switch
    {
        CampusSkill.Canteen => new Color32(255,191,129,255),
        CampusSkill.Transit => new Color32(163,202,255,255),
        CampusSkill.Park => CampusPalette.Mint,
        _ => CampusPalette.Sun
    };

    void MeasureSkill(CampusSkill id,int depth)
    {
        int firstLeaf=skillLeaves;
        skillDepth[(int)id]=depth;
        skillTiers=Mathf.Max(skillTiers,depth+1);
        foreach (var child in CampusSkillTree.Nodes)
            if (child.Prerequisite==id) MeasureSkill(child.Id,depth+1);
        if(firstLeaf==skillLeaves)skillLeaves++;
        skillBreadth[(int)id]=(firstLeaf+skillLeaves)*.5f;
    }

    bool OnSelectedSkillPath(CampusSkill id)
    {
        for(CampusSkill? cursor=selectedSkill;cursor.HasValue;cursor=CampusSkillTree.Nodes[(int)cursor.Value].Prerequisite)
            if(cursor.Value==id)return true;
        return false;
    }

    static void SkillLine(Vector2 a,Vector2 b,Color ink)
    {
        Fill(new Rect(Mathf.Min(a.x,b.x)-1,Mathf.Min(a.y,b.y)-1,Mathf.Abs(b.x-a.x)+2,Mathf.Abs(b.y-a.y)+2),ink);
    }

    void DrawSkillLinks(bool sideward,bool highlighted)
    {
        foreach(var node in CampusSkillTree.Nodes)
        {
            if(!node.Prerequisite.HasValue || OnSelectedSkillPath(node.Id)!=highlighted)continue;
            CampusSkill parent=node.Prerequisite.Value;
            Rect from=skillCards[(int)parent], to=skillCards[(int)node.Id];
            Color ink=highlighted?CampusPalette.Sun:State.HasSkill(parent)?BranchInk(node.Branch):MapLine;
            if(sideward)
            {
                var a=new Vector2(from.xMax,from.center.y);var b=new Vector2(to.x,to.center.y);
                float mid=from.xMax+(to.x-from.xMax)*.48f;
                SkillLine(a,new Vector2(mid,a.y),ink);SkillLine(new Vector2(mid,a.y),new Vector2(mid,b.y),ink);SkillLine(new Vector2(mid,b.y),b,ink);
            }
            else
            {
                var a=new Vector2(from.center.x,from.yMax);var b=new Vector2(to.center.x,to.y);
                float mid=(a.y+b.y)*.5f;
                SkillLine(a,new Vector2(a.x,mid),ink);SkillLine(new Vector2(a.x,mid),new Vector2(b.x,mid),ink);SkillLine(new Vector2(b.x,mid),b,ink);
            }
        }
    }

    void DrawStudyMap(float w,float h,bool sideward)
    {
        Fill(new Rect(0,0,w,h),MapBack,4);
        float lane=(sideward?h-12:w-12)/skillLeaves;
        float tier=(sideward?w-8:h-8)/skillTiers;
        foreach(var node in CampusSkillTree.Nodes)
        {
            int id=(int)node.Id;
            float across=6+skillBreadth[id]*lane, along=4+(skillDepth[id]+.5f)*tier;
            float cardW=sideward?Mathf.Min(103,tier-11):Mathf.Min(130,lane-5);
            float cardH=sideward?Mathf.Min(lane-4,46):Mathf.Min(46,tier-15);
            skillCards[id]=new Rect((sideward?along:across)-cardW*.5f,(sideward?across:along)-cardH*.5f,cardW,cardH);
        }
        DrawSkillLinks(sideward,false);
        DrawSkillLinks(sideward,true);
        foreach(var node in CampusSkillTree.Nodes)
        {
            Rect card=skillCards[(int)node.Id];
            bool known=State.HasSkill(node.Id), selected=selectedSkill==node.Id;
            bool available=!node.Prerequisite.HasValue || State.HasSkill(node.Prerequisite.Value);
            Color accent=BranchInk(node.Branch);
            Fill(card,selected?CampusPalette.Sun:known?accent:available?CampusPalette.Paper:MapLine,3);
            int rim=selected?2:1;
            var inner=new Rect(card.x+rim,card.y+rim,card.width-2*rim,card.height-2*rim);
            Fill(inner,known?Color.Lerp(MapBack,accent,.22f):
                card.Contains(Event.current.mousePosition)?new Color32(61,82,102,255):MapBack,2);
            var station=Station(node.Id);
            float side=card.height-19;
            CampusPalette.Icon(new Rect(card.center.x-side/2,card.y+2,side,side),station.icon);
            string caption=node.Id==CampusSkill.Security && card.width<91?"КПП":station.label;
            Label(new Rect(card.x+1,card.yMax-18,card.width-2,16),caption,card.width<75?10:12,true,true,
                available?Cream:new Color32(186,201,205,255));
            if(known)Label(new Rect(card.xMax-15,card.y+1,13,14),"✓",11,true,true,accent);
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){selectedSkill=node.Id;CampusSound.Play("tap");}
        }
    }

    void DrawSkillTree()
    {
        if(skillLeaves==0)MeasureSkill(CampusSkill.Rectorate,0);
        CampusPalette.ModalBackground(Width,Height);
        float w=Mathf.Min(948,Width-12);
        bool sideward=w<650;
        float header=sideward?72:87, details=sideward?152:107;
        float graph=sideward?skillLeaves*47+12:skillTiers*65+8;
        float h=Mathf.Min(header+graph+details+29,Height-14);
        GUI.BeginGroup(new Rect((Width-w)/2,(Height-h)/2,w,h+3));
        Plate(new Rect(0,0,w,h),Cream);
        Fill(new Rect(2,2,w-4,header-2),Navy,4);
        if(!skillPanorama)skillPanorama=Resources.Load<Texture2D>("CampusArt/skill-panorama");
        float artStart=sideward?w*.63f:w*.43f;
        if(skillPanorama)
        {
            var art=new Rect(artStart,3,w-artStart-3,header-5);
            GUI.DrawTexture(art,skillPanorama,ScaleMode.ScaleAndCrop);
            for(int i=0;i<24;i++){Color fade=Navy;fade.a=1-i/24f;Fill(new Rect(art.x+i*2,art.y,2,art.height),fade);}
        }
        Label(new Rect(16,6,w*.6f,19),"УНИВЕРСИТЕТ  /  РАЗВИТИЕ",10,true,false,CampusPalette.Mint);
        Label(new Rect(15,sideward?21:23,w-70,sideward?26:32),"Дерево навыков",sideward?21:26,true,false,Cream);
        Label(new Rect(16,sideward?46:55,w-58,22),"Очки навыков: "+State.SkillPoints+"    ·    Ур. "+State.Level,sideward?12:14,true,false,CampusPalette.Sun);
        if(CampusPalette.CloseButton(new Rect(0,0,w,header))){Desk(DeskTab.Closed);GUI.EndGroup();return;}

        float inner=w-20;
        var view=new Rect(10,header+7,inner,h-header-details-22);
        var original=GUI.skin;
        GUI.skin=DeskScrollSkin(original);
        float cw=inner-(graph>view.height?14:0);
        skillScroll=GUI.BeginScrollView(view,skillScroll,new Rect(0,0,cw,graph),false,false);
        DrawStudyMap(cw,graph,sideward);
        GUI.EndScrollView();GUI.skin=original;
        DrawSkillDetail(new Rect(10,h-details-7,inner,details),sideward);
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
            Label(new Rect(box.x+12,box.y+38,copyWidth,40),node.Description,compact?13:14,false,false,Navy,true);
            bool known=State.HasSkill(node.Id);
            string reason=State.SkillRequirement(node.Id);
            string detail=node.Id==CampusSkill.Rectorate?"Первое очко можно вложить в любую из трёх служб.":known?"Навык изучен. Оснащение оплачивается из бюджета.":
                reason??"После изучения объект можно оплатить из бюджета.";
            Label(new Rect(box.x+12,box.y+(compact?78:75),copyWidth,compact?30:28),detail,12,true,false,Slate,true);
            var action=new Rect(compact?box.x+11:box.xMax-actionWidth-12,compact?box.yMax-38:box.center.y-20,actionWidth,33);
            if(Button(action,known?"Изучено":"Изучить · 1 очко",true,!known && reason==null))
            {
                State.BuySkill(node.Id);
                CampusSound.Play("tap");
            }
            break;
        }
    }
}
