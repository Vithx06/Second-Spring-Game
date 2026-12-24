using System.Collections.Generic;
using Phase = SecondSpring.Domain.Farming.FarmPlotStatus;
using SecondSpring.Domain.Farming;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    internal sealed class PlantPlotView
    {
        public readonly BoxCollider2D Collider;
        public readonly SpriteRenderer Soil, Crop;
        private readonly FarmPlotController _controller;
        public FarmPlot Plot => _controller.Plot;
        private FarmPlot _lastPlot;
        private Phase _lastStatus;
        public bool NeedsRefresh => _lastPlot != Plot || _lastStatus != Plot.Status;
        private readonly Sprite _untilled;

        public PlantPlotView(PlotIdentity identity, PlantSystemController system)
        {
            Collider = identity.GetComponent<BoxCollider2D>();
            Soil = identity.GetComponent<SpriteRenderer>();
            _untilled = Soil.sprite;
            _controller = new FarmPlotController(identity.PlotId, system);
            Crop = identity.transform.GetChild(0).GetComponent<SpriteRenderer>();
        }

        public void Refresh(IReadOnlyDictionary<string, Sprite> sprites)
        {
            var plot = Plot;
            _lastPlot = plot;
            _lastStatus = plot.Status;
            if (plot.Status == Phase.Untilled)
            {
                Soil.sprite = _untilled;
                Crop.enabled = false;
                return;
            }
            string soil = plot.Status switch
            {
                Phase.Tilling => "Soil_Tilling",
                Phase.Residue => "Soil_Residue",
                Phase.Rotten => "Soil_Rotten",
                _ => plot.CurrentCrop?.Waterings > 0 ? "Soil_Watered" : "Soil_Ready"
            };
            Soil.sprite = sprites[soil];
            Crop.enabled = plot.CurrentCrop?.Growing == true || plot.Status == Phase.Ripe;
            if (!Crop.enabled) return;
            string stage = plot.Status == Phase.Seedling ? "_Stage1" :
                plot.Status == Phase.Ripe ? "_Ripe" : "_Stage2";
            Crop.sprite = sprites[plot.CurrentCrop.Definition.SpriteKey + stage];
        }

    }
}
