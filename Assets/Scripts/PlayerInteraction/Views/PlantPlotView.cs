using System.Collections.Generic;
using SecondSpring.Infrastructure.Persistence;
using UnityEngine;
using Phase = SecondSpring.UnityGame.PlantPlotView.PlotPreview.Phase;

namespace SecondSpring.UnityGame
{
    internal sealed class PlantPlotView
    {
        public readonly BoxCollider2D Collider;
        public readonly SpriteRenderer Soil, Crop;
        public PlotPreview Preview { get; set; } = new PlotPreview();
        private readonly Sprite _untilled;

        public PlantPlotView(BoxCollider2D collider)
        {
            Collider = collider;
            Soil = collider.GetComponent<SpriteRenderer>();
            _untilled = Soil.sprite;
            Crop = collider.transform.GetChild(0).GetComponent<SpriteRenderer>();
        }

        public void Refresh(IReadOnlyDictionary<string, Sprite> sprites)
        {
            var plot = Preview;
            if (plot.State == Phase.Untilled)
            {
                Soil.sprite = _untilled;
                Crop.enabled = false;
                return;
            }
            string soil = plot.State switch
            {
                Phase.Tilling => "Soil_Tilling",
                Phase.Residue => "Soil_Residue",
                Phase.Rotten => "Soil_Rotten",
                _ => plot.Waterings > 0 ? "Soil_Watered" : "Soil_Ready"
            };
            Soil.sprite = sprites[soil];
            Crop.enabled = plot.Growing || plot.State == Phase.Ripe;
            if (!Crop.enabled) return;
            string stage = plot.State == Phase.Seedling ? "_Stage1" :
                plot.State == Phase.Ripe ? "_Ripe" : "_Stage2";
            Crop.sprite = sprites[plot.Plant.SpriteKey + stage];
        }

        // Trạng thái ô đất hiện được lưu theo tên ô trong cảnh.
        internal sealed class PlotPreview
        {
            public enum Phase { Untilled, Tilling, Ready, Seedling, Growing, Regrowing, Ripe, Residue, Rotten }
            public enum Boost { None, Yield, Speed }

            internal sealed class Seed
            {
                public readonly string Name, SpriteKey;
                public readonly int StageHours, RegrowthHours, BaseYield;

                public Seed(string name, string spriteKey, int days, int baseYield, int regrowthDays = 0)
                {
                    Name = name;
                    SpriteKey = spriteKey;
                    StageHours = days * 24;
                    BaseYield = baseYield;
                    RegrowthHours = regrowthDays * 24;
                }
            }

            public static readonly Seed[] Seeds =
            {
                new Seed("Lúa", "Rice", 1, 3), new Seed("Ngô", "Corn", 2, 3),
                new Seed("Mía", "Sugarcane", 2, 3), new Seed("Dâu tây", "Strawberry", 2, 3, 1),
                new Seed("Táo", "Apple", 4, 4, 2), new Seed("Cam", "Orange", 5, 4, 2),
                new Seed("Hoa hồng", "Rose", 2, 2), new Seed("Hoa lan", "Orchid", 3, 2)
            };

            public Phase State { get; private set; }
            public Seed Plant { get; private set; }
            public Boost Fertilizer { get; private set; }
            public int Waterings { get; private set; }
            public int Yield { get; private set; }
            public float HoursLeft { get; private set; }
            public float DryHours { get; private set; }
            public bool Growing => State == Phase.Seedling || State == Phase.Growing || State == Phase.Regrowing;
            public bool CanTill => State == Phase.Untilled || State == Phase.Residue || State == Phase.Rotten;
            public float Progress => _duration > 0 ? Mathf.Clamp01(1 - HoursLeft / _duration) : 0;

            private float _duration;
            private float _nextStageFactor = 1;
            private bool _droughtLoss;

            public FarmPlotSaveData Capture(string id) => new FarmPlotSaveData
            {
                Id = id, Phase = (int)State, Duration = _duration, HoursLeft = HoursLeft,
                Crop = Plant == null ? null : new CropSaveData
                {
                    Species = Plant.SpriteKey, Waterings = Waterings, DryHours = DryHours,
                    Fertilizer = (int)Fertilizer, NextStageFactor = _nextStageFactor,
                    DroughtLoss = _droughtLoss, Yield = Yield
                }
            };

            // Khôi phục trực tiếp sản lượng đã chốt. Gọi Begin sẽ làm tròn ngẫu nhiên lại.
            public static PlotPreview Restore(FarmPlotSaveData data)
            {
                if (!System.Enum.IsDefined(typeof(Phase), data.Phase)
                    || !(data.Duration >= 0 && data.Duration <= 120)
                    || !(data.HoursLeft >= 0 && data.HoursLeft <= data.Duration)) return null;

                var plot = new PlotPreview
                {
                    State = (Phase)data.Phase, HoursLeft = data.HoursLeft, _duration = data.Duration
                };
                var crop = data.Crop;
                if (plot.State <= Phase.Ready)
                {
                    bool tilling = plot.State == Phase.Tilling;
                    if (crop != null || data.Duration != (tilling ? 1 : 0) || (tilling && data.HoursLeft == 0))
                        return null;
                    return plot;
                }

                if (crop == null || !System.Enum.IsDefined(typeof(Boost), crop.Fertilizer)
                    || crop.Waterings < 0 || crop.Waterings > 4 || !(crop.DryHours >= 0 && crop.DryHours < 24)
                    || (crop.NextStageFactor != 1 && crop.NextStageFactor != .75f)) return null;

                var plant = System.Array.Find(Seeds, p => p.SpriteKey == crop.Species);
                if (plant == null || (plot.State == Phase.Regrowing && plant.RegrowthHours == 0)) return null;
                float expectedDuration = plot.State switch
                {
                    Phase.Seedling => plant.StageHours,
                    Phase.Growing => plant.StageHours * crop.NextStageFactor,
                    Phase.Regrowing => plant.RegrowthHours,
                    Phase.Ripe => 48,
                    _ => 0
                };
                if (data.Duration != expectedDuration || (expectedDuration > 0 && data.HoursLeft == 0)
                    || (crop.NextStageFactor != 1 && crop.Fertilizer != (int)Boost.Speed)
                    || (!plot.Growing && (crop.Waterings != 0 || crop.DryHours != 0))) return null;

                if (plot.State == Phase.Ripe)
                {
                    float amount = plant.BaseYield * (1 + (crop.Fertilizer == (int)Boost.Yield ? .5f : 0)
                        - (crop.DroughtLoss ? .25f : 0));
                    if (System.Math.Abs(crop.Yield - amount) > .5f) return null;
                }
                else if (crop.Yield != 0) return null;

                plot.Plant = plant;
                plot.Waterings = crop.Waterings;
                plot.DryHours = crop.DryHours;
                plot.Fertilizer = (Boost)crop.Fertilizer;
                plot._nextStageFactor = crop.NextStageFactor;
                plot._droughtLoss = crop.DroughtLoss;
                plot.Yield = crop.Yield;
                return plot;
            }

            private void Begin(Phase state, float hours = 0)
            {
                State = state;
                _duration = HoursLeft = hours;
                DryHours = 0;
                Waterings = 0;
                Yield = 0;
                if (state == Phase.Ripe)
                {
                    // Chỉ làm tròn một lần mỗi đợt thu hoạch để kết quả giữ nguyên khi mở lại bảng.
                    float factor = 1 + (Fertilizer == Boost.Yield ? .5f : 0) - (_droughtLoss ? .25f : 0);
                    float amount = Plant.BaseYield * factor;
                    Yield = Mathf.FloorToInt(amount);
                    float fraction = amount - Yield;
                    if (fraction > .5f || (fraction == .5f && Random.value < .5f)) Yield++;
                }
            }

            public void Till()
            {
                if (!CanTill) return;
                Plant = null;
                Fertilizer = Boost.None;
                _nextStageFactor = 1;
                _droughtLoss = false;
                Begin(Phase.Tilling, 1);
            }

            public void Sow(Seed seed)
            {
                if (State != Phase.Ready) return;
                Plant = seed;
                Begin(Phase.Seedling, seed.StageHours);
            }

            public void Water()
            {
                if (!Growing) return;
                DryHours = 0;
                if (++Waterings >= 5) Begin(Phase.Rotten);
            }

            public void Fertilize(Boost boost)
            {
                if (!Growing || Fertilizer != Boost.None) return;
                Fertilizer = boost;
                if (boost != Boost.Speed) return;
                HoursLeft *= .75f;
                if (State == Phase.Seedling) _nextStageFactor = .75f;
            }

            public void Harvest()
            {
                if (State != Phase.Ripe) return;
                if (Plant.RegrowthHours > 0) Begin(Phase.Regrowing, Plant.RegrowthHours);
                else Begin(Phase.Residue);
            }

            public void Advance(float hours)
            {
                if (Growing && Waterings == 0)
                {
                    DryHours += hours;
                    if (DryHours >= 12) _droughtLoss = true;
                    if (DryHours >= 24) Begin(Phase.Rotten);
                    return;
                }

                if (HoursLeft <= 0) return;
                HoursLeft -= hours;
                if (HoursLeft > 0) return;

                float overflow = -HoursLeft;
                switch (State)
                {
                    case Phase.Tilling: Begin(Phase.Ready); break;
                    case Phase.Seedling: Begin(Phase.Growing, Plant.StageHours * _nextStageFactor); break;
                    case Phase.Growing:
                    case Phase.Regrowing: Begin(Phase.Ripe, 48); break;
                    case Phase.Ripe: Begin(Phase.Rotten); break;
                }
                if (overflow > 0) Advance(overflow);
            }
        }
    }
}
