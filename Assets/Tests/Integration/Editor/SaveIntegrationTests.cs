using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Tests
{
    public sealed class SaveIntegrationTests
    {
        private string _directory;
        private JsonSaveRepository _repository;
        private SaveManager _manager;
        private SaveGame _snapshot;
        private SaveGame _loaded;
        private bool _allowed;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SecondSpring-" + Guid.NewGuid().ToString("N"));
            _repository = new JsonSaveRepository(_directory);
            _allowed = true;
            _loaded = null;
            var clock = new GameClock();
            clock.SetSpeed(5);
            clock.Advance(1.12345);
            _snapshot = new SaveGame
            {
                Clock = GameClockSaveData.Capture(clock),
                Balance = 1000,
                InventoryItems = new Dictionary<string, int> { ["FishFeed"] = 49 }
            };
            _manager = new SaveManager(_repository, () => _allowed, () => _snapshot,
                data => { _loaded = data; return true; });
        }

        [TearDown]
        public void TearDown()
        {
            if (!Directory.Exists(_directory)) return;
            File.Delete(Path.Combine(_directory, "second-spring.json"));
            Directory.Delete(_directory);
        }

        [Test]
        public void JsonPreservesSpeedFractionalSecondsAndContents()
        {
            Assert.AreEqual(SaveResult.Success, _manager.SaveGame());
            Assert.AreEqual(SaveResult.Success, _manager.LoadGame());
            var clock = _loaded.Clock.Restore();
            Assert.AreEqual(5, clock.SpeedMultiplier);
            Assert.AreEqual(_snapshot.Clock.ElapsedSeconds, clock.ElapsedSeconds, 1e-8);
            Assert.AreEqual(49, _loaded.InventoryItems["FishFeed"]);
            Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        }

        [Test]
        public void ReplacementNeedsExplicitConfirmation()
        {
            Assert.AreEqual(SaveResult.Success, _manager.SaveGame());
            _snapshot.Balance = 10;
            Assert.AreEqual(SaveResult.ConfirmationRequired, _manager.SaveGame());
            Assert.AreEqual(1000, _repository.Read().Balance);
            Assert.AreEqual(SaveResult.Success, _manager.SaveGame(true));
            Assert.AreEqual(10, _repository.Read().Balance);
            Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        }

        [Test]
        public void MissingCorruptAndBlockedSavesDoNotApplyState()
        {
            Assert.AreEqual(SaveResult.Missing, _manager.LoadGame());
            Assert.AreEqual(SaveResult.Success, _manager.SaveGame());
            _allowed = false;
            Assert.AreEqual(SaveResult.Blocked, _manager.SaveGame(true));
            Assert.AreEqual(SaveResult.Blocked, _manager.LoadGame());
            _allowed = true;
            File.WriteAllText(Directory.GetFiles(_directory)[0], "{");
            Assert.AreEqual(SaveResult.InvalidData, _manager.LoadGame());
            Assert.IsNull(_loaded);
            Assert.AreEqual(SaveResult.Success, _manager.SaveGame(true));
        }

        [Test]
        public void FailedWritePreservesLastGoodFile()
        {
            Assert.AreEqual(SaveResult.Success, _manager.SaveGame());
            _snapshot.Balance = 50;
            _snapshot.DailyOrder = new DailyOrderSaveData { Item = new string('x', 4200000) };
            Assert.AreEqual(SaveResult.InvalidData, _manager.SaveGame(true));
            Assert.AreEqual(1000, _repository.Read().Balance);
            Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        }

        [Test]
        public void InvalidClockCannotBeRestored()
        {
            _snapshot.Clock.CurrentHour = 24;
            Assert.IsNull(_snapshot.Clock.Restore());
            _snapshot.Clock.CurrentHour = 7;
            _snapshot.Clock.ElapsedSeconds = double.NaN;
            Assert.IsNull(_snapshot.Clock.Restore());
        }
    }
}
