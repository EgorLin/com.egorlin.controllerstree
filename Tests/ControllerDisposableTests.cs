using System;
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerDisposableTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public void MultipleDisposables_DisposeInLifoOrderExactlyOnce()
        {
            var controller = new OrderedDisposablesController(_factory);
            controller.Initialize(null, CancellationToken.None, CancellationToken.None);
            controller.Start();

            controller.Dispose();

            Assert.That(controller.DisposeOrder, Is.EqualTo(new[] { "third", "second", "first" }));
            foreach (var disposable in controller.Disposables)
            {
                Assert.That(disposable.DisposeCount, Is.EqualTo(1));
            }

            controller.Dispose();

            Assert.That(controller.DisposeOrder, Is.EqualTo(new[] { "third", "second", "first" }));
            foreach (var disposable in controller.Disposables)
            {
                Assert.That(disposable.DisposeCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void AddDisposable_AfterDispose_DisposesImmediately()
        {
            var controller = new OrderedDisposablesController(_factory);
            controller.Dispose();

            var lateDisposable = controller.AddAfterDispose();

            Assert.That(lateDisposable.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.DisposeOrder, Is.EqualTo(new[] { "third", "second", "first" }));

            controller.Dispose();
            Assert.That(lateDisposable.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_OnStopAndDisposableThrow_AggregatesBoth()
        {
            var controller = new ThrowingOnStopAndDisposableController(_factory);
            controller.Initialize(null, CancellationToken.None, CancellationToken.None);
            controller.Start();

            var exception = Assert.Throws<AggregateException>(() => controller.Dispose());
            var flattened = exception.Flatten();

            Assert.That(flattened.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(
                flattened.InnerExceptions.Any(e => e is TestException && e.Message == "stop failure"),
                Is.True);
            Assert.That(
                flattened.InnerExceptions.Any(
                    e => e is InvalidOperationException && e.Message == "dispose failure"),
                Is.True);

            Assert.That(controller.StopCount, Is.EqualTo(1));
            Assert.That(controller.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.Disposable.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.ToString(), Does.EndWith("Disposed"));

            Assert.DoesNotThrow(() => controller.Dispose());
            Assert.That(controller.StopCount, Is.EqualTo(1));
            Assert.That(controller.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.Disposable.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void LaunchTree_OnStartAndDisposableThrow_PreservesBoth()
        {
            var root = new ThrowingOnStartWithDisposableRootController(_factory);

            var exception = Assert.Throws<AggregateException>(() => root.LaunchTree());
            var flattened = exception.Flatten();

            Assert.That(flattened.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(
                flattened.InnerExceptions.Any(e => e is TestException && e.Message == "start failure"),
                Is.True);
            Assert.That(
                flattened.InnerExceptions.Any(
                    e => e is InvalidOperationException && e.Message == "dispose failure"),
                Is.True);

            Assert.That(root.StartCount, Is.EqualTo(1));
            Assert.That(root.StopCount, Is.EqualTo(1));
            Assert.That(root.DisposeCount, Is.EqualTo(1));
            Assert.That(root.Disposable.DisposeCount, Is.EqualTo(1));
            Assert.That(root.ToString(), Does.EndWith("Disposed"));

            Assert.DoesNotThrow(() => root.Dispose());
            Assert.That(root.StopCount, Is.EqualTo(1));
            Assert.That(root.DisposeCount, Is.EqualTo(1));
            Assert.That(root.Disposable.DisposeCount, Is.EqualTo(1));
        }
    }
}
