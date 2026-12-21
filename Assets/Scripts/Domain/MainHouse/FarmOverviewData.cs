using System;

namespace SecondSpring.Domain.MainHouse
{
    // Ảnh chụp số liệu tại thời điểm xem nhà chính, không sửa được trạng thái nông trại.
    public readonly struct FarmOverviewData
    {
        public int Balance { get; }
        public int MoneyGoal { get; }
        public int CurrentDay { get; }
        public int MaxDay { get; }
        public int TotalPlotCount { get; }
        public int PlantedCropCount { get; }
        public int MatureCropCount { get; }
        public int TotalAnimalCount { get; }
        public int AdultAnimalCount { get; }
        public float MoneyProgress => Math.Min(1f, (float)Balance / MoneyGoal);

        // Ngày cuối cùng vẫn còn thời gian để hoàn thành mục tiêu.
        public int RemainingDays => Math.Max(0, MaxDay - CurrentDay + 1);

        public FarmOverviewData(int balance, int goal, int day, int maxDay,
            int plots, int planted, int mature, int animals, int adults)
        {
            Balance = balance;
            MoneyGoal = goal;
            CurrentDay = day;
            MaxDay = maxDay;
            TotalPlotCount = plots;
            PlantedCropCount = planted;
            MatureCropCount = mature;
            TotalAnimalCount = animals;
            AdultAnimalCount = adults;
        }
    }
}
