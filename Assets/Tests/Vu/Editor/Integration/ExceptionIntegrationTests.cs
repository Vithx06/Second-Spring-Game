using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;
using SecondSpring.UnityGame;

namespace SecondSpring.Tests.Vu.Integration
{
    [Category("Vu"), Category("Integration")]
    public sealed class ExceptionIntegrationTests
    {
        private string _directory;
        private string SavePath => Path.Combine(_directory, "second-spring.json");

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SecondSpring-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (!Directory.Exists(_directory)) return;
            File.Delete(SavePath);
            Directory.Delete(_directory);
        }

        private sealed class UnavailableRepository : ISaveRepository
        {
            public bool Unavailable = true;
            public bool Exists() => Unavailable ? throw new UnauthorizedAccessException() : false;
            public SaveGame Read() => throw new AssertionException("Không được đọc bản lưu.");
            public bool Write(SaveGame game, bool overwrite = false) =>
                throw new AssertionException("Không được ghi bản lưu.");
        }

        [Test]
        public void FailedSaveProbeBlocksWritesAndReleasesLockForRetry()
        {
            var repository = new UnavailableRepository();
            using var sessions = new FarmSessionController(new GameClock(TestSettings.Standard), new[] { "A" }, repository);
            var saves = sessions.Saves;
            Assert.IsFalse(saves.HasSaveGame());
            Assert.IsNull(saves.GetSaveInfo());
            Assert.AreEqual(SaveResult.StorageError, saves.SaveWithResult());
            Assert.AreEqual(SaveResult.StorageError, saves.LoadWithResult());
            repository.Unavailable = false;
            Assert.AreEqual(SaveResult.Missing, saves.LoadWithResult());
        }

        [Test]
        public void DuplicatePlotIdsRejectLoadWithoutReplacingCurrentFarm()
        {
            var repository = new JsonSaveRepository(_directory);
            using var sessions = new FarmSessionController(new GameClock(TestSettings.Standard), new[] { "A", "B" }, repository);
            var farm = sessions.Current;
            Assert.AreEqual(SaveResult.Success, sessions.Saves.SaveWithResult());
            var data = repository.Read();
            data.Plots[1] = data.Plots[0];
            repository.Write(data, true);
            Assert.AreEqual(SaveResult.InvalidData, sessions.Saves.LoadWithResult());
            Assert.AreSame(farm, sessions.Current);
            Assert.AreEqual(SaveResult.Success, sessions.Saves.SaveWithResult(true));
            Assert.AreEqual(SaveResult.Success, sessions.Saves.LoadWithResult());
        }

        [Test]
        public void MissingCropRendererReportsPlotBeforeSessionStarts()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainFarm.unity");
            try
            {
                var view = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<PlantSystemView>(true)).Single();
                var plot = view.GetComponentInChildren<PlotIdentity>();
                UnityEngine.Object.DestroyImmediate(plot.transform.GetChild(0).GetComponent<SpriteRenderer>());
                var error = Assert.Throws<InvalidOperationException>(() => view.PreparePlots());
                StringAssert.Contains(plot.PlotId, error.Message);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void MissingPlantSpritesReportKeyBeforeSessionStarts()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainFarm.unity");
            try
            {
                var view = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<PlantSystemView>(true)).Single();
                var fields = new UnityEditor.SerializedObject(view);
                fields.FindProperty("_plotSprites").arraySize = 0;
                fields.ApplyModifiedPropertiesWithoutUndo();
                var error = Assert.Throws<InvalidOperationException>(() => view.PreparePlots());
                StringAssert.Contains("Soil_Tilling", error.Message);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
