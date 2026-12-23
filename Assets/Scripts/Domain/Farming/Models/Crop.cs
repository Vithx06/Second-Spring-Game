using System;

namespace SecondSpring.Domain.Farming
{
    // Giữ mã giai đoạn từ bản lưu đầu tiên, kể cả tàn dư sau khi thu hoạch.
    public enum CropState { Seedling = 3, Growing, Regrowing, Ripe, Residue, Rotten }

    public abstract class Crop
    {
        public CropDefinition Definition { get; }
        public CropState State { get; private set; }
        public FertilizerType Fertilizer { get; private set; }
        public int Waterings { get; private set; }
        public int Yield { get; private set; }
        public int HarvestCount { get; protected set; }
        public float HoursLeft { get; private set; }
        public float DryHours { get; private set; }
        public float Duration { get; private set; }
        public bool Growing => State == CropState.Seedling || State == CropState.Growing || State == CropState.Regrowing;
        private float _nextStageFactor = 1;
        private bool _droughtLoss;

        protected Crop(CropDefinition definition, HarvestType type)
        {
            if (definition == null || definition.HarvestType != type)
                throw new ArgumentException("Giống cây không đúng loại thu hoạch.");
            Definition = definition;
            Begin(CropState.Seedling);
        }

        public CropSaveData CaptureState() => new CropSaveData
        {
            Species = Definition.SpriteKey, Waterings = Waterings, DryHours = DryHours,
            Fertilizer = (int)Fertilizer, NextStageFactor = _nextStageFactor,
            DroughtLoss = _droughtLoss, Yield = Yield, HarvestCount = HarvestCount
        };

        internal bool RestoreState(FarmPlotSaveData data)
        {
            var crop = data.Crop;
            var state = (CropState)data.Phase;
            if (!Enum.IsDefined(typeof(CropState), state) || crop == null
                || !IsValidHarvestCount(state, crop.HarvestCount)
                || !Enum.IsDefined(typeof(FertilizerType), crop.Fertilizer)
                || crop.Waterings < 0 || crop.Waterings > 4 || !(crop.DryHours >= 0 && crop.DryHours < 24)
                || (crop.NextStageFactor != 1 && crop.NextStageFactor != .75f)
                || (crop.NextStageFactor != 1 && crop.Fertilizer != (int)FertilizerType.Speed)
                || (state == CropState.Regrowing && Definition.RegrowthDuration == 0)) return false;

            float duration = Definition.GetStageDuration(state) * (state == CropState.Growing ? crop.NextStageFactor : 1);
            if (data.Duration != duration || !(data.HoursLeft >= 0 && data.HoursLeft <= duration)
                || (duration > 0 && data.HoursLeft == 0)) return false;

            State = state;
            if (!Growing && (crop.Waterings != 0 || crop.DryHours != 0)) return false;
            _nextStageFactor = crop.NextStageFactor;
            _droughtLoss = crop.DroughtLoss;
            Fertilizer = (FertilizerType)crop.Fertilizer;
            // Bản lưu cũ có thể đã làm tròn xuống tại 0,5. Không đổi lứa đã chốt.
            if (state == CropState.Ripe ? Math.Abs(crop.Yield - RawYield) > .5f : crop.Yield != 0) return false;
            Duration = duration;
            HoursLeft = data.HoursLeft;
            Waterings = crop.Waterings;
            DryHours = crop.DryHours;
            Yield = crop.Yield;
            HarvestCount = crop.HarvestCount;
            return true;
        }

        protected virtual bool IsValidHarvestCount(CropState state, int count) => count == 0;

        private float RawYield => Definition.BaseYield *
            (1 + (Fertilizer == FertilizerType.Yield ? .5f : 0) - (_droughtLoss ? .25f : 0));

        public int CalculateYield() => (int)Math.Floor(RawYield + .5f);

        private void Begin(CropState state)
        {
            State = state;
            Duration = HoursLeft = Definition.GetStageDuration(state) *
                (state == CropState.Growing ? _nextStageFactor : 1);
            DryHours = 0;
            Waterings = 0;
            Yield = state == CropState.Ripe ? CalculateYield() : 0;
        }

        public bool Water()
        {
            if (!Growing) return false;
            DryHours = 0;
            if (++Waterings >= 5) Begin(CropState.Rotten);
            return true;
        }

        public bool CanFertilize() => Growing && Fertilizer == FertilizerType.None;
        public bool Fertilize(FertilizerDefinition definition)
        {
            if (!CanFertilize() || definition == null) return false;
            Fertilizer = definition.Type;
            HoursLeft *= definition.TimeMultiplier;
            // Nếu còn ở giai đoạn đầu, giảm cả thời gian của giai đoạn thứ hai.
            if (State == CropState.Seedling) _nextStageFactor = definition.TimeMultiplier;
            return true;
        }

        public bool CanHarvest() => State == CropState.Ripe;
        public abstract bool Harvest();
        protected void MarkHarvested() => Begin(CropState.Residue);
        protected void BeginRegrowth() => Begin(CropState.Regrowing);

        public void UpdateGrowth(float hours)
        {
            if (!(hours > 0) || float.IsInfinity(hours)) return;
            if (Growing && Waterings == 0)
            {
                DryHours += hours;
                if (DryHours >= Definition.DroughtPenaltyThreshold) _droughtLoss = true;
                if (DryHours >= Definition.DroughtDeathThreshold) Begin(CropState.Rotten);
                return;
            }
            if (HoursLeft <= 0) return;
            HoursLeft -= hours;
            if (HoursLeft > 0) return;

            // Chuyển phần giờ còn dư sang giai đoạn mới, kể cả lúc chạy nhanh.
            float overflow = -HoursLeft;
            switch (State)
            {
                case CropState.Seedling: Begin(CropState.Growing); break;
                case CropState.Growing:
                case CropState.Regrowing: Begin(CropState.Ripe); break;
                case CropState.Ripe: Begin(CropState.Rotten); break;
            }
            if (overflow > 0) UpdateGrowth(overflow);
        }
    }

    public sealed class SingleHarvestCrop : Crop
    {
        public SingleHarvestCrop(CropDefinition definition) : base(definition, HarvestType.Single) { }
        public override bool Harvest()
        {
            if (!CanHarvest()) return false;
            MarkHarvested();
            return true;
        }
    }

    public sealed class RegrowingCrop : Crop
    {
        public const int MaxHarvestCount = 3;

        public RegrowingCrop(CropDefinition definition) : base(definition, HarvestType.Regrowing) { }

        protected override bool IsValidHarvestCount(CropState state, int count) => state switch
        {
            CropState.Seedling or CropState.Growing => count == 0,
            CropState.Residue => count == MaxHarvestCount,
            // Bản lưu cũ chưa đếm lượt, kể cả khi cây đang tái sinh.
            _ => count >= 0 && count < MaxHarvestCount
        };

        public override bool Harvest()
        {
            if (!CanHarvest()) return false;
            HarvestCount++;
            if (HarvestCount >= MaxHarvestCount) MarkHarvested();
            else BeginRegrowth();
            return true;
        }
    }
}
