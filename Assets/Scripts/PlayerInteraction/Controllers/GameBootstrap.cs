using System;
using SecondSpring.Application.Data;
using SecondSpring.Infrastructure.Configuration;
using SecondSpring.Infrastructure.Persistence;
using UnityEngine;

namespace SecondSpring.UnityGame
{
    // Một phiên cho mỗi cảnh. Chỉ ghép lại các giao diện khi tải thành công.
    [DefaultExecutionOrder(-150), DisallowMultipleComponent]
    [RequireComponent(typeof(GameClockController), typeof(FarmHud), typeof(BuildingMenuView))]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameConfig _config;
        private GameClockController _clock;
        private FarmHud _hud;
        private RainView _rain;
        private BuildingMenuView _menu;
        private FarmSessionController _sessions;

        private void Awake()
        {
            _clock = GetComponent<GameClockController>();
            _hud = GetComponent<FarmHud>();
            _rain = gameObject.AddComponent<RainView>();
            _menu = GetComponent<BuildingMenuView>();
            try
            {
                if (_config == null) throw new InvalidOperationException("Chưa gắn GameConfig.");
                if (_menu.Plots == null) throw new InvalidOperationException("Chưa gắn hệ thống ô đất.");
                var ids = _menu.Plots.PreparePlots();
                _clock.Initialize(_config.CreateSettings());
                var repository = new JsonSaveRepository(UnityEngine.Application.persistentDataPath);
                _sessions = new FarmSessionController(_clock.Clock, ids, repository);
            }
            catch (Exception error) when (error is ArgumentException || error is InvalidOperationException)
            {
                _menu.enabled = false;
                Debug.LogError($"Không thể khởi tạo nông trại. {error.Message}", this);
                return;
            }

            _menu.Initialize(_hud, _clock, _sessions, Load);
            BindViews();
        }

        private void BindViews()
        {
            var farm = _sessions.Current;
            _hud.Bind(farm.Wallet, farm.Weather);
            _rain.Bind(farm.Weather);
            _menu.Plots.Bind(farm.Farming, farm.Inventory, _hud, _clock);
            foreach (var target in _menu.Targets)
            {
                switch (target)
                {
                    case AnimalPenView pen:
                        pen.Bind(_sessions.Animals);
                        break;
                    case ShopView shop:
                        shop.Bind(farm.Shop, farm.Inventory, farm.Pens);
                        break;
                    case InventoryView inventory:
                        inventory.Bind(farm.Inventory, _sessions.Minigames);
                        break;
                    case MainHouseView house:
                        house.Bind(farm.House, _hud, Save);
                        break;
                }
            }
        }

        private SaveResult Save(bool overwrite) =>
            RunStorage(() => _sessions.Current.House.SaveWithResult(overwrite));

        private SaveResult Load()
        {
            var result = RunStorage(_sessions.Saves.LoadWithResult);
            if (result == SaveResult.Success) BindViews();
            return result;
        }

        private SaveResult RunStorage(Func<SaveResult> action)
        {
            bool paused = _clock.Paused;
            _clock.Paused = true;
            try { return action(); }
            finally
            {
                _clock.ResumeAfterStorage(_sessions.Current.Clock);
                _clock.Paused = paused;
            }
        }

        private void OnDestroy() => _sessions?.Dispose();
    }
}
