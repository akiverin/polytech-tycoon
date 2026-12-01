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
    public string id, shared, code, name, kind;
    public string Key => string.IsNullOrEmpty(shared) ? id : shared;
    public bool Accessible => kind != "blank";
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
}

[Serializable] internal sealed class RoomProgress
{
    public string id;
    public int capacity, interior;
    public int instructor = -1;
    public int Seats => 4 + 2 * capacity;
}

[Serializable] internal sealed class AcademicState
{
    public const string FirstRoom = "1-3-301";
    public const int GroupSize = 8;
    public static readonly string[] Faculty = { "Е. Волкова", "И. Левин" };
    public static readonly string[] FloorNames = {
        "", "Вестибюль", "Учебный блок", "Учебный блок", "Школа дизайна",
        "Учебные мастерские", "Медиалаборатории", "Библиотека", "Инженерный центр"
    };
    static readonly int[] UnlockLessons = {0, 2, 3, 0, 4, 5, 6, 7, 8};
    public int version = 1, money = 12400, lessons, attended;
    public string assigned;
    public List<RoomProgress> rooms = new List<RoomProgress>();

    public string Role => lessons >= 10 ? "Ректор" : lessons >= 5 ? "Проректор" : "Заместитель ректора";
    public int Teachers => lessons >= 5 ? 2 : 1;
    public static int Threshold(int building, int floor) => Mathf.Max(building == 2 ? 10 : 0, UnlockLessons[floor]);
    public bool Available(FloorPlan plan) => lessons >= Threshold(plan.building, plan.level);
    public RoomProgress Get(string id) => rooms.Find(r => r.id == id);

    public int OpenPrice(FloorPlan plan, CampusRoom room)
    {
        if (!Available(plan) || !room.Accessible || room.kind == "lift" || Get(room.Key) != null) return -1;
        if (room.Key == FirstRoom) return 2400;
        if (Get(FirstRoom) == null) return -1;
        switch (room.kind)
        {
            case "wc": return 650;
            case "class": return 2600;
            case "library": return 4200;
            default: return 1800;
        }
    }

    public bool Open(FloorPlan plan, CampusRoom room)
    {
        int cost = OpenPrice(plan, room);
        if (cost < 0 || money < cost) return false;
        money -= cost;
        rooms.Add(new RoomProgress {id = room.Key});
        Save();
        return true;
    }

    public static int UpgradePrice(RoomProgress room, bool seats)
    {
        int level = seats ? room.capacity : room.interior;
        return level >= 2 ? -1 : seats ? 1500 + 750 * level : 1000 + 600 * level;
    }

    public bool Upgrade(RoomProgress room, bool seats)
    {
        int cost = UpgradePrice(room, seats);
        if (cost < 0 || money < cost) return false;
        money -= cost;
        if (seats) room.capacity++; else room.interior++;
        Save();
        return true;
    }

    public void Assign(RoomProgress room, int instructor)
    {
        if (instructor < 0 || instructor >= Teachers) return;
        foreach (var other in rooms)
            if (other.instructor == instructor) other.instructor = -1;
        room.instructor = instructor;
        assigned = room.id;
        Save();
    }

    public string Teach(RoomProgress room)
    {
        if (room.instructor < 0) return "";
        assigned = room.id;
        int count = Mathf.Min(GroupSize - attended, room.Seats);
        int income = count * (300 + 50 * room.interior);
        money += income;
        lessons++;
        attended = (attended + count) % GroupSize;
        Save();
        return count + " студ. прошли пару   +" + income.ToString("N0") + " ₽";
    }

    const string SaveKey = "polytech.unity.academic.1";
    void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern string ReadCampusPrototypeSave();
#endif
    public static AcademicState Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrEmpty(json)) json = ReadCampusPrototypeSave();
#endif
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var state = JsonUtility.FromJson<AcademicState>(json);
                if (state != null && state.version == 1 && state.rooms != null && state.money >= 0 &&
                    state.lessons >= 0 && state.attended >= 0 && state.attended < GroupSize) return state;
            }
            catch (ArgumentException) { }
        }
        return new AcademicState();
    }
}
