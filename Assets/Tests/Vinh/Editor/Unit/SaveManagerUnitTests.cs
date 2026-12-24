using System.IO;
using NUnit.Framework;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Services;

namespace SecondSpring.Tests.Vinh.Unit
{
    [Category("Vinh"), Category("Unit")]
    public sealed class SaveManagerUnitTests
    {
        private sealed class MemoryRepository : ISaveRepository
        {
            public SaveGame Data;
            public bool FailWrite;
            public bool Exists() => Data != null;
            public SaveGame Read() => Data;
            public bool Write(SaveGame game, bool overwrite = false)
            {
                if (FailWrite) throw new IOException();
                Data = game;
                return true;
            }
        }

        [Test]
        public void OverwriteRequiresConfirmationBeforeCapturingState()
        {
            var previous = new SaveGame();
            var repository = new MemoryRepository { Data = previous };
            int captures = 0;
            var saves = new SaveManager(repository, TestSettings.Standard, () => true,
                () => { captures++; return new SaveGame(); }, (data, clock) => false);

            Assert.AreEqual(SaveResult.ConfirmationRequired, saves.SaveWithResult());
            Assert.AreSame(previous, repository.Data);
            Assert.AreEqual(0, captures);
            Assert.AreEqual(SaveResult.Success, saves.SaveWithResult(true));
            Assert.AreEqual(1, captures);
            Assert.AreNotSame(previous, repository.Data);
        }

        [Test]
        public void WriteErrorReleasesLockAndAllowsRetry()
        {
            var repository = new MemoryRepository { FailWrite = true };
            var saves = new SaveManager(repository, TestSettings.Standard, () => true, () => new SaveGame(), (data, clock) => false);
            Assert.AreEqual(SaveResult.StorageError, saves.SaveWithResult());
            Assert.IsFalse(saves.HasSaveGame());
            repository.FailWrite = false;
            Assert.AreEqual(SaveResult.Success, saves.SaveWithResult());
            Assert.IsTrue(saves.HasSaveGame());
        }
    }
}
