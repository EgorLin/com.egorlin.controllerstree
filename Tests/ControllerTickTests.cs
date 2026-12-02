using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerTickTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public void TickTree_TicksOnlyRunningTickables_AndStopsAfterStopOrDispose()
        {
            var root = new TickRootController(_factory);

            root.TickTree(); // No-op before launch

            root.LaunchTree();
            root.SpawnTickableController();
            root.SpawnTickableHandler();

            var tickController = _factory.Created.OfType<TickableController>().Single();
            var tickHandler = _factory.Created.OfType<TickableHandler>().Single();

            root.TickTree();
            root.TickTree();

            Assert.That(tickController.TickCount, Is.EqualTo(2));
            Assert.That(tickHandler.TickCount, Is.EqualTo(2));

            root.Stop();
            root.TickTree();

            Assert.That(tickController.TickCount, Is.EqualTo(2));
            Assert.That(tickHandler.TickCount, Is.EqualTo(2));

            root.Dispose();
            root.TickTree();

            Assert.That(tickController.TickCount, Is.EqualTo(2));
            Assert.That(tickHandler.TickCount, Is.EqualTo(2));
        }

        [Test]
        public void TickTree_IsSafeWhenOnTickSpawnsOrStopsTickables()
        {
            var root = new TickRootController(_factory);
            root.LaunchTree();

            try
            {
                root.SpawnSpawningOnTick();
                root.TickTree();

                var spawner = _factory.Created.OfType<SpawningOnTickController>().Single();
                var spawnedController = _factory.Created.OfType<TickableController>().Single();
                var spawnedHandler = _factory.Created.OfType<TickableHandler>().Single();

                Assert.That(spawner.TickCount, Is.EqualTo(1));
                Assert.That(spawnedController.TickCount, Is.EqualTo(0));
                Assert.That(spawnedHandler.TickCount, Is.EqualTo(0));

                root.TickTree();

                Assert.That(spawner.TickCount, Is.EqualTo(2));
                Assert.That(spawnedController.TickCount, Is.EqualTo(1));
                Assert.That(spawnedHandler.TickCount, Is.EqualTo(1));
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void TickTree_SkipsSiblingStoppedDuringTick()
        {
            var root = new TickRootController(_factory);
            root.LaunchTree();

            using (var siblingCts = new CancellationTokenSource())
            {
                try
                {
                    root.SpawnCancelSiblingOnTick();
                    var canceler = _factory.Created.OfType<CancelSiblingOnTickController>().Single();
                    canceler.SiblingCts = siblingCts;

                    var method = typeof(TickRootController).GetMethod("Run",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    method.MakeGenericMethod(typeof(TickableController)).Invoke(root, new object[] { siblingCts.Token });

                    var tickable = _factory.Created.OfType<TickableController>().Single();
                    root.TickTree();

                    Assert.That(tickable.StopCount, Is.EqualTo(1));
                    Assert.That(tickable.TickCount, Is.EqualTo(0));
                }
                finally
                {
                    root.Dispose();
                }
            }
        }
    }
}
