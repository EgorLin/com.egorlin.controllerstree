using System;
using System.Threading;
using EgorLin.ControllersTree.Controllers;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerLifecycleTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public void Initialize_FromNonCreatedState_Throws()
        {
            var controller = new RecordingController(_factory);

            controller.Initialize(null, CancellationToken.None, CancellationToken.None);
            Assert.Throws<InvalidOperationException>(
                () => controller.Initialize(null, CancellationToken.None, CancellationToken.None));

            controller.Start();
            Assert.Throws<InvalidOperationException>(
                () => controller.Initialize(null, CancellationToken.None, CancellationToken.None));

            controller.Stop();
            Assert.Throws<InvalidOperationException>(
                () => controller.Initialize(null, CancellationToken.None, CancellationToken.None));

            controller.Dispose();
            Assert.Throws<InvalidOperationException>(
                () => controller.Initialize(null, CancellationToken.None, CancellationToken.None));

            Assert.That(controller.StartCount, Is.EqualTo(1));
            Assert.That(controller.StopCount, Is.EqualTo(1));
            Assert.That(controller.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void Start_BeforeInitialize_AndTwice_Throws()
        {
            var controller = new RecordingController(_factory);

            Assert.Throws<InvalidOperationException>(() => controller.Start());
            Assert.That(controller.StartCount, Is.EqualTo(0));

            controller.Initialize(null, CancellationToken.None, CancellationToken.None);
            Assert.DoesNotThrow(() => controller.Start());
            Assert.That(controller.StartCount, Is.EqualTo(1));

            Assert.Throws<InvalidOperationException>(() => controller.Start());
            Assert.That(controller.StartCount, Is.EqualTo(1));

            controller.Dispose();
        }

        [Test]
        public void Stop_FromCreatedAndInitialized_DoesNotCallOnStop()
        {
            var created = new RecordingController(_factory);
            created.Stop();
            Assert.That(created.StopCount, Is.EqualTo(0));
            Assert.That(created.ToString(), Does.EndWith("Stopped"));
            created.Dispose();
            Assert.That(created.StopCount, Is.EqualTo(0));
            Assert.That(created.DisposeCount, Is.EqualTo(1));

            var initialized = new RecordingController(_factory);
            initialized.Initialize(null, CancellationToken.None, CancellationToken.None);
            initialized.Stop();
            Assert.That(initialized.StopCount, Is.EqualTo(0));
            Assert.That(initialized.ToString(), Does.EndWith("Stopped"));
            initialized.Dispose();
            Assert.That(initialized.StopCount, Is.EqualTo(0));
            Assert.That(initialized.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_FromEveryState_CallsOnDisposeOnce_AndOnStopOnlyWhenRunning()
        {
            var created = new RecordingController(_factory);
            AssertDisposedOnce(created, expectedStopCount: 0);

            var initialized = new RecordingController(_factory);
            initialized.Initialize(null, CancellationToken.None, CancellationToken.None);
            AssertDisposedOnce(initialized, expectedStopCount: 0);

            var running = new RecordingController(_factory);
            running.Initialize(null, CancellationToken.None, CancellationToken.None);
            running.Start();
            AssertDisposedOnce(running, expectedStopCount: 1);

            var stopped = new RecordingController(_factory);
            stopped.Initialize(null, CancellationToken.None, CancellationToken.None);
            stopped.Start();
            stopped.Stop();
            Assert.That(stopped.StopCount, Is.EqualTo(1));
            AssertDisposedOnce(stopped, expectedStopCount: 1);
        }

        [Test]
        public void Callbacks_RunInOrderAndExactlyOnce()
        {
            var stopped = new OrderLogController(_factory);
            stopped.Initialize(null, CancellationToken.None, CancellationToken.None);
            stopped.Start();
            stopped.Stop();
            stopped.Dispose();

            Assert.That(stopped.Log, Is.EqualTo(new[] { "start", "stop", "dispose" }));

            stopped.Dispose();
            Assert.That(stopped.Log, Is.EqualTo(new[] { "start", "stop", "dispose" }));

            var disposedWhileRunning = new OrderLogController(_factory);
            disposedWhileRunning.Initialize(null, CancellationToken.None, CancellationToken.None);
            disposedWhileRunning.Start();
            disposedWhileRunning.Dispose();

            Assert.That(disposedWhileRunning.Log, Is.EqualTo(new[] { "start", "stop", "dispose" }));
        }

        [Test]
        public void NameAndToString_FollowContract()
        {
            var controller = new EmptyRootController(_factory);
            var expectedName = nameof(EmptyRootController);

            Assert.That(controller.Name, Is.EqualTo(expectedName));
            Assert.That(controller.ToString(), Is.EqualTo($"{expectedName} : Created"));

            controller.Initialize(null, CancellationToken.None, CancellationToken.None);
            Assert.That(controller.ToString(), Is.EqualTo($"{expectedName} : Initialized"));

            controller.Start();
            Assert.That(controller.ToString(), Is.EqualTo(expectedName));

            controller.Stop();
            Assert.That(controller.ToString(), Is.EqualTo($"{expectedName} : Stopped"));

            controller.Dispose();
            Assert.That(controller.Name, Is.EqualTo(expectedName));
            Assert.That(controller.ToString(), Is.EqualTo($"{expectedName} : Disposed"));
        }

        [Test]
        public void Initialize_WithPreCanceledToken_ThrowsAndDoesNotCallOnStop()
        {
            using (var cancellationTokenSource = new CancellationTokenSource())
            {
                cancellationTokenSource.Cancel();
                var controller = new RecordingController(_factory);

                try
                {
                    var exception = Assert.Throws<OperationCanceledException>(
                        () => controller.Initialize(null, cancellationTokenSource.Token, CancellationToken.None));

                    Assert.That(exception.CancellationToken.IsCancellationRequested, Is.True);
                    Assert.That(controller.StartCount, Is.EqualTo(0));
                    Assert.That(controller.DisposeCount, Is.EqualTo(0));

                    controller.Dispose();

                    Assert.That(controller.StopCount, Is.EqualTo(0));
                    Assert.That(controller.DisposeCount, Is.EqualTo(1));
                    Assert.That(controller.ToString(), Does.EndWith("Disposed"));
                }
                finally
                {
                    controller.Dispose();
                }
            }
        }

        [Test]
        public void Stop_ReentrancyAndSpawningDuringOnStop_AreGuarded()
        {
            var root = new ReentrantStopController(_factory);
            root.LaunchTree();

            root.Stop();

            Assert.That(root.StopCount, Is.EqualTo(1));
            Assert.That(root.SpawnDuringStopThrew, Is.True);
            Assert.That(_factory.Created, Is.Empty);
            Assert.That(root.ToString(), Does.EndWith("Stopped"));

            root.Dispose();
            Assert.That(root.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void Stop_DisposeCalledInsideOnStop_PreservesDisposedState()
        {
            var root = new DisposeInOnStopRootController(_factory);
            root.LaunchTree();

            root.Stop();

            Assert.That(root.StopCount, Is.EqualTo(1));
            Assert.That(root.DisposeCount, Is.EqualTo(1));
            Assert.That(root.ToString(), Does.EndWith("Disposed"));
        }

        private static void AssertDisposedOnce(RecordingController controller, int expectedStopCount)
        {
            controller.Dispose();

            Assert.That(controller.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.StopCount, Is.EqualTo(expectedStopCount));
            Assert.That(controller.ToString(), Does.EndWith("Disposed"));

            Assert.DoesNotThrow(() => controller.Dispose());
            Assert.That(controller.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.StopCount, Is.EqualTo(expectedStopCount));
        }
    }
}
