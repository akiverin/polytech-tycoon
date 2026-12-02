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

    // Place four pairs against the northern classroom wall. Door positions vary on every floor.
    static readonly System.Collections.Generic.Dictionary<FloorPlan,float[]> loungeBays=new();
    internal static float LoungeBay(FloorPlan plan,int index)
    {
        if(!loungeBays.TryGetValue(plan,out var bays)){
            var xs=new System.Collections.Generic.List<float>(4);
            float limit=plan.building==1?13.19f:16.14f;
            for(float x=1.38f;x<=limit && xs.Count<4;x+=.13f){
                bool clear=true;
                foreach(var room in plan.rooms){
                    if(room.z<=0 || room.kind=="blank" || Mathf.Abs(room.x-x)>=1.37f)continue;
                    clear=false;break;
                }
                if(!clear)continue;
                xs.Add(x);x+=1.70f;
            }
            // The T-shaped floors also have room west of the lift if their east wing has many narrow doors.
            for(float x=-2.5f;x>=-16 && xs.Count<4;x-=.13f){
                if(System.Array.Exists(plan.rooms,r=>r.z>0 && r.kind!="blank" && Mathf.Abs(r.x-x)<1.37f))continue;
                xs.Add(x);x-=1.70f;
            }
            bays=xs.ToArray();loungeBays.Add(plan,bays);
        }
        return bays[Mathf.Clamp(index,0,bays.Length-1)];
    }
    public static Vector3 LoungeEntry(FloorPlan plan)=>new Vector3(.3f,.17f,-.21f);
    public static Vector3 LoungePlace(FloorPlan plan,int index)
    {
        int spot=Mathf.Clamp(index,0,7);
        float x=LoungeBay(plan,spot/2)+(spot%2==0?-.345f:.345f);
        // The sprites face into the aisle. Their projected knees sit just ahead of the deep sofa cushion.
        return new Vector3(x,spot<4?.20f:.17f,spot<4?.045f:.19f);
    }
    public static Vector3 LoungeTurn(FloorPlan plan,int index){
        var point=LoungePlace(plan,index);point.z=-.21f;return point;
    }
    public static Vector3 LoungeApproach(FloorPlan plan,int index){
        var point=LoungePlace(plan,index);point.z=-.055f;point.y=.17f;return point;
    }
    public static Bounds LoungeBounds(FloorPlan plan,int seats)
    {
        var bounds=new Bounds(LoungePlace(plan,0),Vector3.zero);
        for(int i=1;i<seats;i++)bounds.Encapsulate(LoungePlace(plan,i));
        return bounds;
    }
}
