using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EgorLin.ControllersTree.Controllers;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerTreeTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public void RunAndHandle_StartChildren()
        {
            var root = new RunChildRootController(_factory);

            try
            {
                root.LaunchTree();

                var child = _factory.Created.OfType<SimpleChildController>().Single();
                var handler = _factory.Created.OfType<SimpleHandler>().Single();

                Assert.That(root.StartCount, Is.EqualTo(1));
                Assert.That(child.StartCount, Is.EqualTo(1));
                Assert.That(handler.StartCount, Is.EqualTo(1));
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void PassArg_SetsArgsOnControllersAndHandlers_IncludingContravariance()
        {
            var root = new RunArgRootController(_factory);

            try
            {
                root.LaunchTree();

                var argChild = _factory.Created.OfType<ArgChildController>().Single();
                var contraChild = _factory.Created.OfType<ContravariantArgController>().Single();
                var argHandler = _factory.Created.OfType<ArgHandler>().Single();

                Assert.That(argChild.StartCount, Is.EqualTo(1));
                Assert.That(argChild.SeenArg, Is.EqualTo(42));
                Assert.That(contraChild.SeenValue, Is.EqualTo(42));
                Assert.That(argHandler.StartCount, Is.EqualTo(1));
                Assert.That(argHandler.SeenValue, Is.EqualTo(42));
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void Run_ChildOnStartThrows_PropagatesAndDisposesChildWithoutCallingOnStop()
        {
            var root = new RunThrowingChildRootController(_factory);

            try
            {
                var exception = Assert.Throws<TestException>(() => root.LaunchTree());
                Assert.That(exception.Message, Is.EqualTo("start failure"));

                var child = _factory.Created.OfType<ThrowingOnStartController>().Single();
                Assert.That(child.StartCount, Is.EqualTo(1));
                Assert.That(child.StopCount, Is.EqualTo(1));
                Assert.That(child.DisposeCount, Is.EqualTo(1));
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void Dispose_IsIdempotent_AndDisposesChildrenExactlyOnce()
        {
            var root = new RunChildRootController(_factory);
            root.LaunchTree();

            var child = _factory.Created.OfType<SimpleChildController>().Single();
            var handler = _factory.Created.OfType<SimpleHandler>().Single();

            root.Dispose();
            Assert.DoesNotThrow(() => root.Dispose());
            Assert.That(child.DisposeCount, Is.EqualTo(1));
            Assert.That(handler.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void LaunchTree_DefaultCreatesCancelableToken_AndCancelsOnStopAndDispose()
        {
            var root = new RunChildRootController(_factory);

            try
            {
                root.LaunchTree();

                var child = _factory.Created.OfType<SimpleChildController>().Single();
                var handler = _factory.Created.OfType<SimpleHandler>().Single();

                Assert.That(root.ExposedToken.CanBeCanceled, Is.True);
                Assert.That(root.ExposedToken.IsCancellationRequested, Is.False);
                Assert.That(child.ExposedToken, Is.EqualTo(root.ExposedToken));
                Assert.That(handler.SeenToken, Is.EqualTo(root.ExposedToken));

                root.Stop();
                Assert.That(root.ExposedToken.IsCancellationRequested, Is.True);
                Assert.That(child.ExposedToken.IsCancellationRequested, Is.True);
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void LaunchTree_StartsRoot_AndSecondLaunchThrows()
        {
            var root = new EmptyRootController(_factory);

            try
            {
                Assert.DoesNotThrow(() => root.LaunchTree());
                Assert.That(root.StartCount, Is.EqualTo(1));
                Assert.Throws<InvalidOperationException>(() => root.LaunchTree());
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void FailedChild_WithThrowingOnDispose_PreservesBothExceptions()
        {
            var root = new RunThrowingBothRootController(_factory);

            try
            {
                var exception = Assert.Throws<AggregateException>(() => root.LaunchTree());
                var flattened = exception.Flatten();

                Assert.That(
                    flattened.InnerExceptions.Any(e => e is TestException && e.Message == "start failure"),
                    Is.True);
                Assert.That(
                    flattened.InnerExceptions.Any(e => e is TestException && e.Message == "dispose failure"),
                    Is.True);

                var child = _factory.Created.OfType<ThrowingOnStartAndDisposeController>().Single();
                Assert.That(child.DisposeCount, Is.EqualTo(1));

                Assert.DoesNotThrow(() => root.Dispose());
                Assert.That(child.DisposeCount, Is.EqualTo(1));
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void NullControllerFactory_ThrowsInvalidOperationException()
        {
            var root = new RunChildHostController(new NullControllerFactory());
            root.LaunchTree();

            try
            {
                Assert.Throws<InvalidOperationException>(() => root.TryRunSimpleChild());
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void UninitializedArgScope_ThrowsInvalidOperationException()
        {
            ControllerArgScope<int> controllerScope = default;
            CommandArgScope<int> commandScope = default;

            Assert.Throws<InvalidOperationException>(() => controllerScope.Run<ArgChildController>());
            Assert.Throws<InvalidOperationException>(() => commandScope.Execute<ArgCommand>());
        }

        [Test]
        public async Task Execute_DeferredCommand_UnblocksWhenRootDisposed()
        {
            var host = new ExecuteHostController(_factory);
            host.LaunchTree();

            var task = host.ExecuteDirect<DeferredCommand>();
            var child = _factory.Created.OfType<DeferredCommand>().Single();
            Assert.That(child.ExecuteCount, Is.EqualTo(1));

            host.Dispose();

            var cancelled = false;
            try
            {
                await task;
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }

            Assert.That(cancelled, Is.True);
            Assert.That(child.DisposeCount, Is.EqualTo(1));
        }
    }
}
