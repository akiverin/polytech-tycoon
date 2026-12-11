using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

[Serializable] internal class FloorFootprint
{
    public float x, z, width, depth, yaw;
    public Vector3 Position => new Vector3(x, 0, z);
    public Quaternion Rotation => Quaternion.Euler(0, yaw, 0);
    public Vector3 Local(float dx, float y, float dz) => Position + Rotation * new Vector3(dx, y, dz);
}

[Serializable] internal sealed class CampusRoom : FloorFootprint
{
    public string id, shared, code, name, kind, hall, annex;
    public int bend;
    public string Key => string.IsNullOrEmpty(shared) ? id : shared;
    public bool VerticalAccess => kind=="lift" || kind=="stairs";
    public bool Accessible => kind != "blank" && kind != "lobby";
    public bool IsHall => !string.IsNullOrEmpty(hall);
    public string Label => kind == "class" ? code : kind == "wc" ? "WC" : name;
}

[Serializable] internal sealed class FloorPlan
{
    public int building, level;
    public FloorFootprint[] slabs;
    public CampusRoom[] rooms;
}

[Serializable] internal sealed class CampusPlans
{
    public FloorPlan[] floors;
    static CampusPlans catalog;
    internal static CampusPlans Load() => catalog ??= JsonUtility.FromJson<CampusPlans>(
        Resources.Load<TextAsset>("Plans/CampusFloors").text);
}

internal enum RoomUpgrade { Seats, Interior, Equipment, Service, Menu }

[Serializable] internal sealed class RoomProgress
{
    public string id, kind;
    public int capacity, interior, equipment, service, menu, food, mains, sweets, served;
    public long receipts;
    public int instructor = -1;
    public bool lectureHall;
    public int Seats => lectureHall?AcademicState.HallSize:4+2*capacity;
    internal int Enrolment => lectureHall?AcademicState.HallSize:AcademicState.GroupSize;
    public int DiningSeats => capacity==2 ? 8 : 2+2*capacity;
    public float ServeSeconds => service==2 ? .85f : service==1 ? 1.65f : 2.8f;
    public int NextDish => sweets>0 ? 2 : mains>0 ? 1 : 0;
    public int DishPrice(int tier) => CampusEconomy.Data.mealPrice[tier] + CampusEconomy.Data.mealServiceSupplement*service;
    public int MealPrice => DishPrice(NextDish);
    public int Portions(int tier) => tier==2 ? sweets : tier==1 ? mains : food-mains-sweets;
    public int Served => served;
    public static int SupplyPrice(int tier) => CampusEconomy.Data.mealStockPrice[tier];
}

[Serializable] internal sealed class TeacherProgress
{
    public int faculty, grade, lessons, elective;
    public bool automatic;
}

[Serializable] internal sealed partial class AcademicState
{
    public const string FirstRoom = "1-3-301";
    public const int GroupSize = 8, HallSize = 16, StaffLevel = 2;
    public static readonly string[] Faculty=ExpandFaculty(new[]{"Е. Волкова","И. Левин","М. Королёва","А. Орлов","В. Фомина","Д. Зорин","Л. Громова","К. Власов"},true);
    public static readonly string[] Disciplines=ExpandFaculty(new[]{"Гуманитарные науки","Информатика","Дизайн среды","Инженерия","Издательское дело","Медиатехнологии","Архитектура","Робототехника"},false);
    public static readonly string[] MealNames = {"Суп и хлеб","Комплексный обед","Обед с десертом"};
    public static readonly string[] FloorNames = {
        "", "Вестибюль", "Учебный блок", "Учебный блок", "Школа дизайна",
        "Учебные мастерские", "Медиалаборатории", "Библиотека", "Инженерный центр"
    };
    static readonly int[] UnlockLessons = {0, 2, 3, 0, 4, 5, 6, 7, 8};
    public const int RubleScale = 100;
    public const int MaxUpgrade = 2;
    public int version=4, lessons, attended, yachtLevel;
    public int diningSession, diningMask, pendingMeals, diningRevenue, diningServed;
    public string diningRoom;
    public List<TeacherProgress> staff = new List<TeacherProgress> {new TeacherProgress {faculty=0}};
    public long money;
    public string assigned;
    public List<RoomProgress> rooms = new List<RoomProgress>();

    public string Role => lessons >= 10 ? "Ректор" : lessons >= 5 ? "Проректор" : "Заместитель ректора";
    public int Teachers => staff.Count;
    public TeacherProgress Teacher(int index)
    {
        foreach(var member in staff)if(member.faculty==index)return member;
        return null;
    }
    public bool CanAutoTeach(RoomProgress room) => room!=null && room.instructor>=0 &&
        Teacher(room.instructor)!=null && room.id==assigned && diningMask==0;
    public static int HireLevel(int index) => index<3 ? StaffLevel : 1+index/2;
    public static int HirePrice(int index) => 140000 + index*65000;
    public static int TrainPrice(TeacherProgress t) => t.grade>=2 ? -1 : t.grade==0 ? 145000 : 310000;

    public bool Hire(int index)
    {
        if(DepartmentMode || index<0 || index>=BaseFacultyCount || ActivitySkillRequirement(CampusSkill.Faculty)!=null ||
            !PurchaseLevel(HireLevel(index)) || Teacher(index)!=null || !CanAfford(HirePrice(index)))return false;
        Spend(CashLine.Personnel,HirePrice(index));staff.Add(new TeacherProgress {faculty=index});FillTeachingPosts();Save();return true;
    }
    public bool Train(int index)
    {
        var t=Teacher(index);if(t==null || !PurchaseLevel(StaffLevel))return false;
        int cost=TrainPrice(t);if(!CanAfford(cost))return false;
        Spend(CashLine.Personnel,cost);t.grade++;if(t.grade==2)t.automatic=true;Save();return true;
    }
    public void SetAuto(int index,bool on)
    {
        var t=Teacher(index);if(t==null || t.grade<2)return;
        t.automatic=on;Save();
    }
    internal const int YachtMaxLevel=4;
    public int YachtUpgradePrice => yachtLevel switch {0=>360000,1=>800000,2=>1600000,3=>7800000,_=>-1};
    internal bool YachtAutomated=>yachtLevel>=YachtMaxLevel;
    public int YachtIncome => CampusEconomy.Data.yachtFare[Mathf.Clamp(yachtLevel,0,YachtMaxLevel)];
    internal const int FleetLimit=4;
    public int extraYachts;
    public double[] yachtReturns, nextAutomaticYacht;
    internal int FleetSize=>yachtLevel==0?0:1+Mathf.Clamp(extraYachts,0,FleetLimit-1);
    internal int HullPrice=>FleetSize==0 || FleetSize>=FleetLimit?-1:1200000*FleetSize;
    internal bool BuyHull()
    {
        int cost=HullPrice;
        if(cost<0 || !Spend(CashLine.Construction,cost))return false;
        extraYachts++;Save();return true;
    }
    internal double ReturnAt(int hull)=>yachtReturns!=null && hull>=0 && hull<yachtReturns.Length?yachtReturns[hull]:0;

    internal bool AnyYachtAtSea()
    {
        for(int i=0;i<FleetSize;i++)if(ReturnAt(i)>0)return true;
        return false;
    }

    internal bool DispatchYachtAutomatically(int hull)
    {
        if(!YachtAutomated || CampusClock.Hour<8.5f || CampusClock.Hour>20.75f)return false;
        return DispatchYacht(hull);
    }
    internal double YachtWait(int hull)
    {
        double ready=nextAutomaticYacht!=null && hull>=0 && hull<nextAutomaticYacht.Length?nextAutomaticYacht[hull]:0;
        return Math.Max(0,ready-CampusClock.OpenSeconds);
    }

    internal bool DispatchYacht(int hull)
    {
        if(hull<0 || hull>=FleetSize || CampusClock.Raining || ReturnAt(hull)>0 || YachtWait(hull)>0)return false;
        if(yachtReturns==null || yachtReturns.Length!=FleetLimit)Array.Resize(ref yachtReturns,FleetLimit);
        yachtReturns[hull]=CampusClock.OpenSeconds+CampusMarina.TripDuration;
        if(nextAutomaticYacht==null || nextAutomaticYacht.Length!=FleetLimit)Array.Resize(ref nextAutomaticYacht,FleetLimit);
        nextAutomaticYacht[hull]=CampusClock.OpenSeconds+CampusEconomy.Data.yachtTurnaroundSeconds+
            CampusEconomy.Data.yachtDepartureOffset*hull;
        Save();return true;
    }
    internal int SettleYacht(int hull)
    {
        double due=ReturnAt(hull);
        if(due<=0 || (!CampusClock.Raining && due>CampusClock.OpenSeconds))return 0;
        yachtReturns[hull]=0;
        // A tab may resume in the rain after the boat already completed a dry trip.
        if(CampusClock.RainAt(Math.Min(due,CampusClock.OpenSeconds))){Save();return 0;}
        return CreditSailing();
    }
    public bool UpgradeYacht()
    {
        int cost=YachtUpgradePrice;
        if(VenueRequirement(CampusVenue.Marina)!=null || !CanAfford(cost) || AnyYachtAtSea())return false;
        Spend(CashLine.Construction,cost);yachtLevel++;Save();return true;
    }
    public int CompleteSailing()
    {
        return CampusClock.Raining?0:CreditSailing();
    }
    int CreditSailing()
    {
        int income=YachtIncome;if(income>0){sailingJoy=Math.Min(100,sailingJoy+6+3*yachtLevel);Receive(CashLine.Marina,income);Save();}return income;
    }

    public int ownedFloors;
    public static int Threshold(int building,int floor)=>building==1?(floor<=3?0:4+(floor-4)*3):10+(floor-1)*3;
    public static int FloorPrice(int building,int floor)
    {
        var balance=CampusEconomy.Data;
        return building==1?balance.firstWingFloorPrice+(floor-4)*balance.firstWingFloorStep:
            balance.secondWingFloorPrice+(floor-1)*balance.secondWingFloorStep;
    }
    static int FloorBit(int building,int floor)=>1<<((building-1)*8+floor-1);
    public bool FloorOpen(int building,int floor)=>building>=1 && building<=2 && floor>=1 && floor<=(building==1?8:4)
        && ((building==1 && floor<=3) || (ownedFloors&FloorBit(building,floor))!=0);
    public bool Available(FloorPlan plan)=>plan!=null && FloorOpen(plan.building,plan.level);
    internal bool FloorCanExpand(int building,int floor)=>unlimitedBudget || lessons>=Threshold(building,floor);
    public bool BuyFloor(int building,int floor){
        if(building<1 || building>2 || floor<1 || floor>(building==1?8:4) || FloorOpen(building,floor) || !FloorCanExpand(building,floor))return false;
        if(!Spend(CashLine.Construction,FloorPrice(building,floor)))return false;
        ownedFloors|=FloorBit(building,floor);Save();return true;
    }
    void RestoreOwnedFloors(){
        foreach(var room in rooms){
            var parts=room.id?.Split('-');
            if(parts?.Length>=2 && int.TryParse(parts[0],out int b) && int.TryParse(parts[1],out int f) && b>=1 && b<=2 && f>=1 && f<=(b==1?8:4))ownedFloors|=FloorBit(b,f);
        }
    }
    public void FillTeachingPosts()
    {
        // Old prototype saves sometimes assigned the same teacher to several rooms.
        // Preserve the class already in progress, then the two first-year classrooms.
        var order=new List<RoomProgress>();
        void Prioritize(RoomProgress room){
            if(room!=null && room.kind=="class" && !order.Contains(room))order.Add(room);
        }
        Prioritize(Get(manualRoom));Prioritize(Get(FirstRoom));Prioritize(Get(SecondRoom));
        foreach(var room in rooms)Prioritize(room);
        var occupied=new HashSet<int>();
        foreach(var room in order)
            if(Teacher(room.instructor)==null || !occupied.Add(room.instructor))room.instructor=-1;
        foreach(var room in order){
            if(room.instructor>=0)continue;
            var free=staff.Find(t=>!occupied.Contains(t.faculty));
            free??=CreateTeacher(occupied);
            room.instructor=free.faculty;
            occupied.Add(free.faculty);
        }
        var active=Get(assigned);
        if(active==null || Teacher(active.instructor)==null)assigned=order.Find(r=>r.instructor>=0)?.id;
        UpdateDepartments();
    }
    public RoomProgress Get(string id)
    {
        foreach(var room in rooms)if(room.id==id)return room;
        return null;
    }

    public bool revenueImported;
    public int sailingJoy;
    public long earnedRevenue;
    int BaseHappiness=>40+(Cleanliness-100)/3+sailingJoy+CorridorHappiness+SanitationComfort+ParkComfort+RecreationComfort+SecurityComfort+ClinicComfort;
    public int Happiness=>Math.Clamp(BaseHappiness+ScholarshipHappiness,0,100);
    public int Education{get{int n=0;foreach(var teacher in staff)n+=Stars(teacher.faculty)+teacher.grade;return n;}}
    public int StudyGroups=>ClassroomCount;

    internal int SoloAttendance(RoomProgress room)
    {
        int present = GroupSize - TransitLateCount(0, manualStart);
        return Mathf.Min(Mathf.Min(GroupSize - attended, present), room.Seats);
    }
    public bool Restock(RoomProgress room,int recipe)
    {
        if(room==null || room.kind!="canteen" || recipe<0 || recipe>room.menu || room.food>int.MaxValue-16 ||
            ActivitySkillRequirement(recipe==0?CampusSkill.Canteen:CampusSkill.CanteenMenu)!=null)return false;
        int cost=RoomProgress.SupplyPrice(recipe);if(!CanAfford(cost))return false;
        Spend(CashLine.Food,cost);room.food+=16;
        if(recipe==1)room.mains+=16;
        if(recipe==2)room.sweets+=16;
        Save();return true;
    }
    public int ServeMeal(int session,int studentIndex)
    {
        if(session!=diningSession || studentIndex<0 || studentIndex>=GroupSize)return 0;
        int bit=1<<studentIndex;
        if((pendingMeals&bit)==0)return 0;
        var counter=Get(diningRoom);
        pendingMeals &= ~bit;
        int income=0;
        if(counter!=null && counter.food>0){
            int dish=counter.NextDish;income=counter.DishPrice(dish);
            counter.food--;counter.served++;
            if(dish==2){counter.sweets--;dessertsServed++;}
            else if(dish==1)counter.mains--;
            counter.receipts+=income;diningRevenue+=income;diningServed++;Receive(CashLine.Meals,income);
            DropLitter(1,3,1);
        }
        Save();return income;
    }
    public void DeclineMeal(int session,int studentIndex)
    {
        if(session!=diningSession || studentIndex<0 || studentIndex>=GroupSize)return;
        int bit=1<<studentIndex;if((pendingMeals&bit)==0)return;
        pendingMeals &= ~bit;Save();
    }
    public void EndDining(int session)
    {
        if(session!=diningSession || (diningMask==0 && legacyRestMask==0))return;
        ClearDining();Save();
    }
    void ClearDining()
    {
        pendingMeals=0;diningMask=0;legacyRestMask=0;diningRevenue=0;diningServed=0;diningRoom="";
    }

    public int OpenPrice(FloorPlan plan, CampusRoom room)=>OpenPrice(plan,room,ClassroomCount);

    int OpenPrice(FloorPlan plan, CampusRoom room,int classroomCount)
    {
        if (!Available(plan) || !room.Accessible || (room.VerticalAccess || room.kind=="security" || room.kind=="clinic") || Get(room.Key) != null) return -1;
        var balance=CampusEconomy.Data;
        if (room.Key == FirstRoom) return balance.firstRoomPrice;
        if (!CampusPurchasesReady) return -1;
        if (room.Key == SecondRoom) return balance.secondRoomPrice;
        if (room.IsHall)
            return (room.hall=="conference"?balance.conferenceHallPrice:balance.lectureHallPrice)+ClassroomExpansionPremium(plan,classroomCount);
        var studio=CampusStudios.For(room.Key);
        if(studio!=null)return studio.Ready(this)?studio.Price+ClassroomExpansionPremium(plan,classroomCount):-1;
        switch (room.kind)
        {
            case "wc": return 650 * RubleScale;
            case "class": return balance.classroomPrice+ClassroomExpansionPremium(plan,classroomCount);
            case "library": return 4200 * RubleScale;
            case "canteen": return ActivitySkillRequirement(CampusSkill.Canteen)==null?320000:-1;
            default: return 1800 * RubleScale;
        }
    }

    int ClassroomExpansionPremium(FloorPlan plan,int classroomCount)
    {
        var balance=CampusEconomy.Data;
        return Math.Max(0,plan.level-3)*balance.upperFloorPremium+
            Math.Max(0,classroomCount-2)*balance.expansionPremium;
    }

    public bool Open(FloorPlan plan, CampusRoom room)
    {
        int cost = OpenPrice(plan, room);
        if (!CanAfford(cost)) return false;
        Spend(CashLine.Construction,cost);
        AddRoom(room);
        FillTeachingPosts();
        Save();
        return true;
    }

    void AddRoom(CampusRoom room)=>rooms.Add(new RoomProgress {
        id=room.Key,kind=room.kind,food=room.kind=="canteen"?16:0,lectureHall=room.IsHall
    });

    public static int Tier(RoomProgress r,RoomUpgrade upgrade)
    {
        switch(upgrade){
            case RoomUpgrade.Seats:return r.capacity;
            case RoomUpgrade.Interior:return r.interior;
            case RoomUpgrade.Equipment:return r.equipment;
            case RoomUpgrade.Service:return r.service;
            default:return r.menu;
        }
    }
    public static int UpgradePrice(RoomProgress r,RoomUpgrade upgrade)
    {
        int tier=Tier(r,upgrade);
        if(tier>=MaxUpgrade)return -1;
        switch(upgrade)
        {
            case RoomUpgrade.Seats:
                if(r.lectureHall)return -1;
                if(r.kind=="canteen")return tier==0?280000:690000;
                return r.kind=="class" ? 150000+75000*tier : -1;
            case RoomUpgrade.Interior:
                if(r.kind=="canteen")return -1;
                return r.kind=="wc"?45000+25000*tier:100000+60000*tier;
            case RoomUpgrade.Equipment:
                if(r.kind=="canteen")return -1;
                return (r.kind=="class"?175000:110000)+105000*tier;
            case RoomUpgrade.Service:return r.kind=="canteen" ? (tier==0?320000:780000) : -1;
            case RoomUpgrade.Menu:return r.kind=="canteen" ? (tier==0?460000:1040000) : -1;
            default:return -1;
        }
    }
    internal string RoomUpgradeSkillRequirement(RoomProgress room,RoomUpgrade upgrade)
    {
        if(room.kind!="canteen")return null;
        return upgrade switch {
            RoomUpgrade.Menu=>ActivitySkillRequirement(CampusSkill.CanteenMenu),
            RoomUpgrade.Service or RoomUpgrade.Seats=>ActivitySkillRequirement(CampusSkill.CanteenService),
            _=>null
        };
    }

    public bool Upgrade(RoomProgress r,RoomUpgrade upgrade)
    {
        if(RoomUpgradeSkillRequirement(r,upgrade)!=null)return false;
        int cost=UpgradePrice(r,upgrade);
        if(!CanAfford(cost))return false;
        Spend(CashLine.Construction,cost);
        RaiseRoomTier(r,upgrade);
        Save();return true;
    }

    static void RaiseRoomTier(RoomProgress r,RoomUpgrade upgrade)
    {
        switch(upgrade){
            case RoomUpgrade.Seats:r.capacity++;break;
            case RoomUpgrade.Interior:r.interior++;break;
            case RoomUpgrade.Equipment:r.equipment++;break;
            case RoomUpgrade.Service:r.service++;break;
            case RoomUpgrade.Menu:
                r.menu++;
                int samples=Math.Min(8,int.MaxValue-r.food);
                r.food+=samples;
                if(r.menu==1)r.mains+=samples;else r.sweets+=samples;
                break;
        }
    }

    public static bool ScheduledRoom(RoomProgress room)=>room?.kind=="class";

    public string AssignmentHold(RoomProgress target,int instructor)
    {
        var current=rooms.Find(r=>r.kind=="class" && r.instructor==instructor);
        if(current==target)return "";
        if(DepartmentMode)return "Назначает кафедра";
        if(!string.IsNullOrEmpty(manualRoom) && (current?.id==manualRoom || target?.id==manualRoom))
            return "После пары в "+SlotTime(manualEnd);
        if(timetableEnabled && timetableStage==1 && (ScheduledRoom(current) || ScheduledRoom(target)))
            return "После пары в "+SlotTime(timetableStart+TimetableLessonMinutes);
        if(timetableEnabled && ScheduledRoom(current) && target?.instructor<0)
            return "Сначала наймите педагога на замену";
        return "";
    }

    public void Assign(RoomProgress room, int instructor)
    {
        if(room==null || room.kind!="class" || Teacher(instructor)==null || AssignmentHold(room,instructor).Length!=0)return;
        var previous=rooms.Find(r=>r.kind=="class" && r.instructor==instructor);
        if(previous!=null && previous!=room)previous.instructor=room.instructor;
        room.instructor=instructor;
        if(!timetableEnabled && string.IsNullOrEmpty(manualRoom))assigned=room.id;
        Save();
    }

    public string Teach(RoomProgress room)
    {
        if (Teacher(room.instructor)==null || diningMask!=0 || legacyRestMask!=0) return "";
        assigned = room.id;
        soloNextBell=SoloBell(SlotForArrival(manualEnd));
        int count = SoloAttendance(room);
        int revenue = count * Tuition(room);
        int teachingCost = LessonOperatingCost(count,room.equipment);
        ReceiveTuition(revenue,teachingCost);
        RecordTeaching(room,count);
        if(manualEnd%1440<GroupEndMinute(0) && room.id.StartsWith("1-3-",StringComparison.Ordinal) && Get("1-3-service")!=null){
            diningMask=SplitFirstBreak(count,attended);pendingMeals=diningMask;diningSession=lessons;
            diningRevenue=0;diningServed=0;diningRoom="1-3-service";
        }
        attended = (attended + count) % GroupSize;
        Save();
        return "Пара · " + count + " студ. · +" + Math.Max(0,revenue-teachingCost).ToString("N0") + " ₽";
    }

    const string SaveKey = "polytech.unity.academic.1";
    internal const int ManualSaveCount = 3;
    internal const int AutosaveSlot = 0;
    public bool hasSavedClock;
    public double savedClock;
    public long savedUtcTicks;
    public string saveName;
    internal long SavedBalance => version == 1 ? money * RubleScale : money;

    static string KeyForSlot(int slot) => slot == AutosaveSlot ? SaveKey : SaveKey + ".slot." + slot;

    internal int ProgressRevision { get; private set; }

    internal void Save(int slot = AutosaveSlot, string slotName = null)
    {
        ProgressRevision++;
        if(!CampusSession.HasGame)return;
        RecordUniversityProgress();
        hasSavedClock=true;
        savedClock=CampusClock.OpenSeconds;
        savedUtcTicks=DateTime.UtcNow.Ticks;
        var previousName = saveName;
        try
        {
            saveName = slot == AutosaveSlot ? null : NormalizeSaveName(slotName);
            PlayerPrefs.SetString(KeyForSlot(slot), JsonUtility.ToJson(this));
            CampusPreferences.Save();
        }
        finally { saveName = previousName; }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern string ReadCampusPrototypeSave();
#endif

    bool RestoreLectureHalls()
    {
        bool changed=false;
        foreach(var floor in CampusPlans.Load().floors)
            foreach(var hall in floor.rooms){
                if(!hall.IsHall)continue;
                var existing=Get(hall.Key);
                var annex=string.IsNullOrEmpty(hall.annex)?null:Get(hall.annex);
                if(annex!=null){
                    changed=true;
                    if(existing==null){
                        annex.id=hall.Key;
                        existing=annex;
                    }else{
                        existing.interior=Math.Max(existing.interior,annex.interior);
                        existing.equipment=Math.Max(existing.equipment,annex.equipment);
                        if(existing.instructor<0)existing.instructor=annex.instructor;
                        rooms.Remove(annex);
                    }
                    if(assigned==hall.annex)assigned=hall.Key;
                    if(manualRoom==hall.annex)manualRoom=hall.Key;
                    if(campusLunchRoom==hall.annex)campusLunchRoom=hall.Key;
                    var pending=activeLessons?.Find(item=>item.room==hall.annex);
                    if(pending!=null){
                        var current=activeLessons.Find(item=>item.room==hall.Key);
                        if(current==null){pending.room=hall.Key;pending.teacher=existing.instructor;}
                        else {
                            current.attendance=Math.Min(HallSize,current.attendance+pending.attendance);
                            activeLessons.Remove(pending);
                        }
                    }
                }
                if(existing!=null && !existing.lectureHall){existing.lectureHall=true;changed=true;}
            }
        return changed;
    }

    internal static AcademicState ReadSave(int slot)
    {
        string json = PlayerPrefs.GetString(KeyForSlot(slot), "");
#if UNITY_WEBGL && !UNITY_EDITOR
        if (slot == AutosaveSlot && string.IsNullOrEmpty(json)) json = ReadCampusPrototypeSave();
#endif
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var state = JsonUtility.FromJson<AcademicState>(json);
                if (state != null && (state.version >= 1 && state.version <= 4) && state.rooms != null && state.money >= 0 &&
                    state.lessons >= 0 && state.attended >= 0 && state.attended < GroupSize)
                {
                    state.saveName = slot == AutosaveSlot ? null : NormalizeSaveName(state.saveName);
                    return state;
                }
            }
            catch (ArgumentException) { }
        }
        return null;
    }

    internal void Restore()
    {
        if(version==1) {
            money=SavedBalance;
            var plans=CampusPlans.Load();
            foreach(var p in plans.floors)foreach(var room in p.rooms){
                var record=Get(room.Key);
                if(record!=null)record.kind=room.kind;
            }
            version=2;
        }
        if(version<3){
            staff=new List<TeacherProgress>{new TeacherProgress {faculty=0}};
            if(lessons>=5 || rooms.Exists(r=>r.instructor==1))staff.Add(new TeacherProgress {faculty=1});
            foreach(var r in rooms)if(r.kind=="canteen"){r.service=Math.Min(MaxUpgrade,r.interior);r.food=16;}
            version=3;
        }
        staff??=new List<TeacherProgress>{new TeacherProgress {faculty=0}};
        RestoreLectureHalls();
        RestoreOwnedFloors();FillTeachingPosts();
        if(version<4){RestoreLessonRoster();version=4;}
        if(!revenueImported){
            if(earnedRevenue==0 && ledger!=null)
                foreach(var day in ledger)earnedRevenue+=day.tuition+day.meals+day.marina+day.engineering;
            revenueImported=true;
        }
        if(ledger!=null)foreach(var day in ledger)RecordIncomeStreams(day);
        RestoreUniversityLevel();
        RestoreSkills();
        // A legacy save can point at a removed classroom with no one left to teach it.
        if(!string.IsNullOrEmpty(manualRoom) && (Get(manualRoom)?.instructor??-1)<0)
            manualRoom="";
        if(timetableEnabled && !TimetableRunning)PauseGroups();
    }
}
