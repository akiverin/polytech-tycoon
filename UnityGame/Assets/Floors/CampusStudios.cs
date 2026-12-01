using UnityEngine;

internal enum StudioCraft { Models, Print, Sound, Cinema, Robotics }

internal sealed class CampusStudio
{
    public readonly StudioCraft Craft;
    public readonly string Id,Name,Requirement,EquipmentName,InteriorName;
    public readonly int Price,Premium;
    public CampusStudio(StudioCraft craft,string id,string name,string requirement,string equipment,
        string interior,int price,int premium)
    {
        Craft=craft;Id=id;Name=name;Requirement=requirement;EquipmentName=equipment;
        InteriorName=interior;Price=price;Premium=premium;
    }
    public bool Ready(AcademicState state)
    {
        switch(Craft){
            case StudioCraft.Models: return state.lessons>=10;
            case StudioCraft.Print: return state.Get(CampusStudios.ModelRoom)!=null;
            case StudioCraft.Sound: return state.Level>=3;
            case StudioCraft.Cinema: return (state.Get(CampusStudios.SoundRoom)?.equipment??0)>=1;
            case StudioCraft.Robotics: return state.Level>=4 && state.staff.Exists(t=>t.grade>=1);
            default:return false;
        }
    }
}

internal static class CampusStudios
{
    public const string ModelRoom="2-3-1307", SoundRoom="2-3-1313";
    public static readonly CampusStudio[] All={
        new(StudioCraft.Models,ModelRoom,"Макетная","Провести 10 пар","Модели и резка","Чертёжные места",360000,8000),
        new(StudioCraft.Print,"2-2-1207","Типография","Открыть макетную 1307","Печатная линия","Отделка цеха",550000,12000),
        new(StudioCraft.Sound,SoundRoom,"Студия звука","Университет 3 уровня","Пульт и мониторы","Акустика",690000,16000),
        new(StudioCraft.Cinema,"2-4-1407","Кинопавильон","Оснащение студии звука 1313 — 2/3","Камеры и свет","Декорации",940000,23000),
        new(StudioCraft.Robotics,"2-4-1417","Робототехника","Уровень 4 и один обученный преподаватель","Роботы и датчики","Испытательный стенд",1280000,30000)
    };
    public static CampusStudio For(string id)
    {
        for(int i=0;i<All.Length;i++)if(All[i].Id==id)return All[i];
        return null;
    }

    // Window seats are off the end of the east corridor. The central line and lift doors stay free.
    public static float LoungeEdge(FloorPlan plan)=>plan.building==1?14:17;
    public static Vector3 LoungeEntry(FloorPlan plan)=>new Vector3(LoungeEdge(plan),.17f,0);
    public static Vector3 LoungePlace(FloorPlan plan,int index)
    {
        int spot=Mathf.Clamp(index,0,7);
        float x=spot<4 ? (spot%2==0?1.39f:2.08f) : (spot%2==0?.64f:3.03f);
        float z=spot<4 ? (spot<2?2.16f:-2.16f) : (spot<6?1.02f:-1.02f);
        return new Vector3(LoungeEdge(plan)+x,.17f,z);
    }
    public static Vector3 LoungeTurn(FloorPlan plan,int index)
    {
        var p=LoungePlace(plan,index);p.z=0;return p;
    }
    public static Vector3 LoungeApproach(FloorPlan plan,int index)
    {
        var p=LoungePlace(plan,index);p.z-=Mathf.Sign(p.z)*.43f;return p;
    }
}
