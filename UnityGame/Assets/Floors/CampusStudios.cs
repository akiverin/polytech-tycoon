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
    internal string OpeningRequirement(AcademicState state)
    {
        if(!state.CampusPurchasesReady)return "Сначала откройте 1301";
        string locked=state.ActivitySkillRequirement(CampusSkill.Workshops);
        if(locked!=null || state.unlimitedBudget)return locked;
        return MeetsSpecialization(state)?null:Requirement;
    }

    public bool Ready(AcademicState state)=>OpeningRequirement(state)==null;

    bool MeetsSpecialization(AcademicState state)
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

    // Fit each bay between doorways and keep an open lane along the lift lobby.
    static readonly System.Collections.Generic.Dictionary<FloorPlan,float[]> loungeBays=new();
    internal static float LoungeBay(FloorPlan plan,int index)
    {
        if(!loungeBays.TryGetValue(plan,out var bays)){
            int count=AcademicState.MaxLoungeSeats/2;
            var xs=new System.Collections.Generic.List<float>(count);
            float limit=plan.building==1?13.19f:16.14f;
            for(int direction=1;direction>=-1 && xs.Count<count;direction-=2){
                if(direction<0 && plan.building==1)break;
                for(float step=1.58f;step<=limit && xs.Count<count;step+=.10f){
                    float x=direction*step;
                    if(System.Array.Exists(plan.rooms,r=>r.kind!="blank" && r.z>.3f &&
                        Mathf.Abs(r.x-x)<(r.IsHall?1.55f:1.04f)))continue;
                    xs.Add(x);step+=1.61f;
                }
            }
            bays=xs.ToArray();loungeBays.Add(plan,bays);
        }
        return bays[Mathf.Clamp(index,0,bays.Length-1)];
    }
    public static Vector3 LoungeEntry(FloorPlan plan)=>new Vector3(.3f,.17f,-.21f);
    public static Vector3 LoungePlace(FloorPlan plan,int index)
    {
        int spot=Mathf.Clamp(index,0,AcademicState.MaxLoungeSeats-1);
        float x=LoungeBay(plan,spot/2)+(spot%2==0?-.345f:.345f);
        // The sprites face into the aisle. Their projected knees sit just ahead of the deep sofa cushion.
        return new Vector3(x,spot<4?.20f:.17f,spot<4?.045f:.19f);
    }
    internal static Vector3 LoungeFacing(FloorPlan plan,int index)=>index<4?Vector3.back:Vector3.forward;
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
