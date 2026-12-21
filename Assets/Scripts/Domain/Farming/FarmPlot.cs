using SecondSpring.Infrastructure.Persistence;
using System;

namespace SecondSpring.Domain.Farming
{
    public enum FarmPlotStatus { Untilled, Tilling, Ready, Seedling, Growing, Regrowing, Ripe, Residue, Rotten }

    public sealed class FarmPlot
    {
        // Mã cũ là tên ô trong cảnh. Không phụ thuộc vào thứ tự Unity duyệt các đối tượng.
        public string Id { get; }
        public Crop CurrentCrop { get; private set; }
        private FarmPlotStatus _soil;
        private CropSaveData _residue;
        public FarmPlotStatus Status => CurrentCrop == null ? _soil : (FarmPlotStatus)CurrentCrop.State;
        public float TillingTimeRemaining { get; private set; }

        public FarmPlot(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Thiếu mã ô đất.");
            Id = id;
        }

        public bool CanTill() => Status == FarmPlotStatus.Untilled || Status == FarmPlotStatus.Residue
            || Status == FarmPlotStatus.Rotten;
        public bool CanPlant() => Status == FarmPlotStatus.Ready;

        public bool StartTilling()
        {
            if (!CanTill()) return false;
            _residue = null;
            _soil = FarmPlotStatus.Tilling;
            TillingTimeRemaining = 1;
            return true;
        }

        public void UpdateTilling(float hours)
        {
            if (Status != FarmPlotStatus.Tilling || !(hours > 0)) return;
            // Bỏ sai số khi một giờ xới bị chia ở mốc chuyển giờ của đồng hồ.
            const float toleranceHours = 0.0000001f;
            TillingTimeRemaining -= hours;
            if (TillingTimeRemaining > toleranceHours) return;
            TillingTimeRemaining = 0;
            _soil = FarmPlotStatus.Ready;
        }

        public bool Plant(Crop crop)
        {
            if (!CanPlant() || crop == null) return false;
            CurrentCrop = crop;
            return true;
        }

        // Chỉ giữ dữ liệu gốc cây để đọc và ghi được bản lưu cũ.
        internal void RemoveCrop()
        {
            if (Status != FarmPlotStatus.Residue && Status != FarmPlotStatus.Rotten) return;
            if (CurrentCrop == null) return;
            _soil = Status;
            _residue = CurrentCrop.CaptureState();
            CurrentCrop = null;
        }

        public FarmPlotSaveData CaptureState() => new FarmPlotSaveData
        {
            Id = Id, Phase = (int)Status,
            Duration = CurrentCrop?.Duration ?? (Status == FarmPlotStatus.Tilling ? 1 : 0),
            HoursLeft = CurrentCrop?.HoursLeft ?? TillingTimeRemaining,
            Crop = CurrentCrop?.CaptureState() ?? _residue?.Copy()
        };

        internal bool RestoreState(FarmPlotSaveData data, Crop crop)
        {
            if (data.Id != Id || !Enum.IsDefined(typeof(FarmPlotStatus), data.Phase)) return false;
            var state = (FarmPlotStatus)data.Phase;
            if (state <= FarmPlotStatus.Ready)
            {
                bool tilling = state == FarmPlotStatus.Tilling;
                if (data.Crop != null || data.Duration != (tilling ? 1 : 0)
                    || !(data.HoursLeft >= 0 && data.HoursLeft <= data.Duration)
                    || (tilling && data.HoursLeft == 0)) return false;
                _soil = state;
                TillingTimeRemaining = data.HoursLeft;
                return true;
            }
            if (crop == null || !crop.RestoreState(data)) return false;
            CurrentCrop = crop;
            RemoveCrop();
            return true;
        }
    }
}
