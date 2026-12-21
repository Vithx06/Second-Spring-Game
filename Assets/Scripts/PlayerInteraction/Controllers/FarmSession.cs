using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Wallet;
using System;
using System.Collections.Generic;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Time;
using SecondSpring.Domain.Animals;
using SecondSpring.Infrastructure;

namespace SecondSpring.UnityGame
{
    // Mỗi ván sở hữu một đồng hồ, một ví và một bộ dịch vụ riêng.
    public sealed class FarmSession : IDisposable, IFarmSession
    {
        public GameClock Clock { get; }
        public AnimalStore Store { get; }
        public WinConditionManager Conditions { get; }
        public AnimalController Animals { get; }
        public MinigameController Minigames { get; }
        public DailyOrderService Order { get; }
        public MainHouseFacade House { get; }

        AnimalPenRegistry IFarmSession.Pens => Animals.Registry;
        MinigameManager IFarmSession.Games => Minigames.Manager;
        int IFarmSession.Balance => Store.Balance;
        Dictionary<string, int> IFarmSession.CaptureItems() => Store.CaptureItems();
        bool IFarmSession.TryRestoreStore(int balance, Dictionary<string, int> items) =>
            Store.TryRestore(balance, items);

        public Inventory Inventory => Store.Inventory;
        public Wallet Wallet => Store.Wallet;
        public FarmingService Farming { get; }
        public ShopFacade Shop { get; }

        public FarmSession(GameClock clock, string[] ids, int goal = WinConditionManager.DefaultGoal,
            ISaveActions saves = null) : this(clock, ids, null, goal, saves) { }

        internal FarmSession(GameClock clock, string[] ids, IFarmingQuery plots, int goal,
            ISaveActions saves = null)
        {
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));

            Store = new AnimalStore();
            Conditions = new WinConditionManager(clock, Store, goal);
            Animals = new AnimalController(clock, Store);
            Minigames = new MinigameController(clock, Store);
            Conditions.Finished += Minigames.Manager.EndFarm;
            Farming = new FarmingService(clock, Inventory, ids);
            Shop = new ShopFacade(clock, Inventory, Wallet, Product.Shop, Animals.Purchases);
            Order = new DailyOrderService(Shop);
            House = new MainHouseFacade(plots ?? Farming, Animals.Registry, Store, clock, Conditions, saves);
        }

        public void Dispose()
        {
            Conditions.Finished -= Minigames.Manager.EndFarm;
            Shop.Dispose();
            Farming.Dispose();
            Conditions.Dispose();
            Minigames.Dispose();
            Animals.Dispose();
        }
    }
}
