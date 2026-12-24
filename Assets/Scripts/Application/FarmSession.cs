using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Wallet;
using System;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Time;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Trading;

namespace SecondSpring.Application
{
    // Mỗi ván sở hữu một đồng hồ, một ví và một bộ dịch vụ riêng.
    public sealed class FarmSession : IDisposable
    {
        public GameClock Clock { get; }
        public WeatherManager Weather { get; }
        public WinConditionManager Conditions { get; }
        public AnimalPenRegistry Pens { get; }
        public AnimalService Animals { get; }
        public MinigameManager Minigames { get; }
        public MainHouseFacade House { get; }

        public Inventory Inventory { get; } = new Inventory(ItemCatalog.Default);
        public Wallet Wallet { get; }
        public FarmingService Farming { get; }
        public ShopFacade Shop { get; }

        public FarmSession(GameClock clock, string[] ids, SaveManager saves = null)
        {
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));

            Wallet = new Wallet(clock.Settings.StartingMoney);
            Conditions = new WinConditionManager(clock, Wallet);
            Weather = new WeatherManager(clock);
            Pens = new AnimalPenRegistry(clock.Day);
            Animals = new AnimalService(clock, Pens, Inventory);
            var purchases = new AnimalPurchaseService(Pens, Wallet, clock);
            Minigames = new MinigameManager(clock, Inventory);
            Conditions.Finished += Minigames.EndFarm;
            Farming = new FarmingService(clock, Inventory, ids);
            Shop = new ShopFacade(clock, Inventory, Wallet, ShopCatalog.CreateDefault(ItemCatalog.Default), purchases);
            House = new MainHouseFacade(Farming, Pens, Wallet, Inventory, clock, Conditions, saves);
        }

        public void Dispose()
        {
            Conditions.Finished -= Minigames.EndFarm;
            Shop.Dispose();
            Weather.Dispose();
            Farming.Dispose();
            Conditions.Dispose();
            Minigames.Dispose();
            Animals.Dispose();
        }
    }
}
