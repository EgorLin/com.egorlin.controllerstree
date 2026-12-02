using System;
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerChildrenTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public void LaunchTree_DeepTree_DisposesChildrenBeforeParent()
        {
            var root = new TreeRootController(_factory);
            root.LaunchTree();

            var branches = _factory.Created.OfType<TreeBranchController>().ToList();
            var leaves = _factory.Created.OfType<TreeLeafController>().ToList();
            var handlers = _factory.Created.OfType<SimpleHandler>().ToList();

            Assert.That(branches, Has.Count.EqualTo(2));
            Assert.That(leaves, Has.Count.EqualTo(2));
            Assert.That(handlers, Has.Count.EqualTo(2));

            root.Dispose();

            Assert.That(root.Disposable.DisposeCount, Is.EqualTo(1));
            Assert.That(branches.All(b => b.StopCount == 1 && b.DisposeCount == 1 && b.Disposable.DisposeCount == 1), Is.True);
            Assert.That(leaves.All(l => l.StopCount == 1 && l.DisposeCount == 1 && l.Disposable.DisposeCount == 1), Is.True);
            Assert.That(handlers.All(h => h.StopCount == 1 && h.DisposeCount == 1), Is.True);
            Assert.That(root.Events, Is.EqualTo(new[] { "root:start", "root:stop", "root:dispose" }));
        }

        [Test]
        public void Run_FromNonRunningParent_ThrowsAndCreatesNoController()
        {
            var created = new RunChildHostController(_factory);
            Assert.Throws<InvalidOperationException>(() => created.TryRunSimpleChild());
            created.Dispose();

            var stopped = new RunChildHostController(_factory);
            stopped.LaunchTree();
            stopped.Stop();
            Assert.Throws<InvalidOperationException>(() => stopped.TryRunSimpleChild());
            stopped.Dispose();

            var disposed = new RunChildHostController(_factory);
            disposed.LaunchTree();
            disposed.Dispose();
            Assert.Throws<InvalidOperationException>(() => disposed.TryRunSimpleChild());

            Assert.That(_factory.Created, Is.Empty);
        }

        [Test]
        public void LaunchTree_WithPreCanceledToken_ThrowsAndDisposesRootWithoutOnStartOrOnStop()
        {
            using (var cancellationTokenSource = new CancellationTokenSource())
            {
                cancellationTokenSource.Cancel();
                var root = new EmptyRootController(_factory);

                try
                {
                    Assert.Throws<OperationCanceledException>(() => root.LaunchTree(cancellationTokenSource.Token));
                    Assert.That(root.StartCount, Is.EqualTo(0));
                    Assert.That(root.StopCount, Is.EqualTo(0));
                    Assert.That(root.DisposeCount, Is.EqualTo(1));
                    Assert.That(root.ToString(), Does.EndWith("Disposed"));
                }
                finally
                {
                    root.Dispose();
                }
            }
        }

        [Test]
        public void ParentCancellation_PropagatesToChild_AndDisposesTree()
        {
            using (var cancellationTokenSource = new CancellationTokenSource())
            {
                var root = new RunChildRootController(_factory);
                root.LaunchTree(cancellationTokenSource.Token);

                var child = _factory.Created.OfType<SimpleChildController>().Single();
                var handler = _factory.Created.OfType<SimpleHandler>().Single();

                Assert.That(child.ExposedToken.CanBeCanceled, Is.True);
                Assert.That(child.ExposedToken.IsCancellationRequested, Is.False);

                cancellationTokenSource.Cancel();

                Assert.That(child.ExposedToken.IsCancellationRequested, Is.True);
                Assert.That(root.StopCount, Is.EqualTo(1));
                Assert.That(root.DisposeCount, Is.EqualTo(1));
                Assert.That(child.StopCount, Is.EqualTo(1));
                Assert.That(child.DisposeCount, Is.EqualTo(1));
                Assert.That(handler.StopCount, Is.EqualTo(1));
                Assert.That(handler.DisposeCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void ChildExternalCancellation_StopsOnlyChild_NotParent()
        {
            var host = new RunChildHostController(_factory);
            host.LaunchTree();

            using (var childCts = new CancellationTokenSource())
            {
                try
                {
                    host.TryRunWithExternalToken(childCts.Token);
                    var child = _factory.Created.OfType<SimpleChildController>().Single();

                    Assert.That(child.StopCount, Is.EqualTo(0));
                    childCts.Cancel();

                    Assert.That(child.StopCount, Is.EqualTo(1));
                    Assert.That(host.StopCount, Is.EqualTo(0));
                }
                finally
                {
                    host.Dispose();
                }
            }
        }
    }
}
