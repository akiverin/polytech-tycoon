using System;
using UnityEngine;

[Serializable]
internal sealed class CampusEconomy
{
    static CampusEconomy data;
    internal static CampusEconomy Data => data ??= JsonUtility.FromJson<CampusEconomy>(
        Resources.Load<TextAsset>("Balance/CampusEconomy").text);

    public int startingCash, firstRoomPrice, secondRoomPrice, classroomPrice, lectureHallPrice, conferenceHallPrice;
    public int upperFloorPremium, expansionPremium;
    public int perimeterPrice, checkpointPrice, extraParkingPrice;
    public int firstWingFloorPrice, firstWingFloorStep, secondWingFloorPrice, secondWingFloorStep;
    public int baseTuition, interiorTuition, equipmentTuition, trainingTuition;
    public int earlyTuitionBonus, earlyTuitionLessons;
    public int profileBonusPercent, experienceBonusPercent, studioBonusPercent, departmentBonusPercent;
    public int mentoringTuition, practiceTuition;
    public int baseTeachingCost, teachingCostPerStudent, equipmentCost;
    public int payrollRecoveryPercent, milestoneGrantPercent;
    public int[] mealPrice, mealStockPrice, yachtFare, scholarshipRate, scholarshipCoverage;
    public int mealServiceSupplement, yachtTurnaroundSeconds, yachtDepartureOffset;
}
