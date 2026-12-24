using System.Collections.Generic;
using System;
using SecondSpring.Domain.Animals;

namespace SecondSpring.Application.Data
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
        public int ItemCount { get; }
        public IReadOnlyDictionary<AnimalType, int> AnimalCounts { get; }
        public IReadOnlyDictionary<AnimalType, int> AdultCounts { get; }
        public IReadOnlyDictionary<AnimalType, int> PenCapacities { get; }
        public float MoneyProgress { get; }

        // Ngày cuối cùng vẫn còn thời gian để hoàn thành mục tiêu.
        public int RemainingDays { get; }

        public FarmOverviewData(int balance, int goal, int day, int maxDay,
            int plots, int planted, int mature, int animals, int adults, int itemCount, float progress, int remaining,
            IReadOnlyDictionary<AnimalType, int> counts, IReadOnlyDictionary<AnimalType, int> adultCounts,
            IReadOnlyDictionary<AnimalType, int> capacities)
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
            ItemCount = itemCount;
            MoneyProgress = progress;
            RemainingDays = remaining;
            AnimalCounts = counts;
            AdultCounts = adultCounts;
            PenCapacities = capacities;
        }
    }
}
