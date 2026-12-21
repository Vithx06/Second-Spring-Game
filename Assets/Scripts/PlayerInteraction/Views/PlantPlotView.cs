using System.Collections.Generic;
using UnityEngine;
using Phase = SecondSpring.UnityGame.PlantPlotView.PlotPreview.Phase;

namespace SecondSpring.UnityGame
{
    internal sealed class PlantPlotView
    {
        public readonly BoxCollider2D Collider;
        public readonly SpriteRenderer Soil, Crop;
        public readonly PlotPreview Preview = new PlotPreview();

        public PlantPlotView(BoxCollider2D collider)
        {
            Collider = collider;
            Soil = collider.GetComponent<SpriteRenderer>();
            Crop = collider.transform.GetChild(0).GetComponent<SpriteRenderer>();
        }

        public void Refresh(IReadOnlyDictionary<string, Sprite> sprites)
        {
            var plot = Preview;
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

        // Dữ liệu tạm của từng ô đất để xem trước giao diện. Các thao tác ở đây không làm thay đổi kho.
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
