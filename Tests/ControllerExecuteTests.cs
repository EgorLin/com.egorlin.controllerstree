using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerExecuteTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public async Task Execute_LeafAndCompositeCommands_CompleteAndDisposeOnce()
        {
            var host = new ExecuteHostController(_factory);
            host.LaunchTree();

            try
            {
                await host.ExecuteDirect<SyncCommand>();
                await host.ExecuteArgDirect<ArgCommand, int>(77);
                var result = await host.ExecuteResultDirect<ResultCommand, int>();
                var argResult = await host.ExecuteArgResultDirect<ArgResultCommand, ITestBaseArg, int>(new TestDerivedArg(10));

                Assert.That(result, Is.EqualTo(123));
                Assert.That(argResult, Is.EqualTo(20));

                await host.ExecuteDirect<CompositeVoidCommand>();
                var compositeResult = await host.ExecuteArgResultDirect<CompositeArgResultCommand, ITestBaseArg, int>(
                    new TestDerivedArg(15));

                Assert.That(compositeResult, Is.EqualTo(153));
                Assert.That(_factory.Created.OfType<SyncCommand>().All(c => c.DisposeCount == 1), Is.True);
                Assert.That(_factory.Created.OfType<ArgCommand>().All(c => c.DisposeCount == 1), Is.True);
                Assert.That(_factory.Created.OfType<CompositeVoidCommand>().Single().DisposeCount, Is.EqualTo(1));
                Assert.That(_factory.Created.OfType<CompositeArgResultCommand>().Single().DisposeCount, Is.EqualTo(1));
            }
            finally
            {
                host.Dispose();
            }
        }

        [Test]
        public void Execute_PropagatesFailure_AndDisposesOnce()
        {
            var host = new ExecuteHostController(_factory);
            host.LaunchTree();

            try
            {
                var exception = Assert.ThrowsAsync<TestException>(
                    async () => await host.ExecuteDirect<FailingCommand>());

                Assert.That(exception.Message, Is.EqualTo("execute failure"));
                var child = _factory.Created.OfType<FailingCommand>().Single();
                Assert.That(child.DisposeCount, Is.EqualTo(1));
            }
            finally
            {
                host.Dispose();
            }
        }

        [Test]
        public void Execute_FromNonRunningParent_ThrowsAndCreatesNoCommand()
        {
            var host = new ExecuteHostController(_factory);

            try
            {
                Assert.ThrowsAsync<InvalidOperationException>(
                    async () => await host.ExecuteDirect<SyncCommand>());
                Assert.That(_factory.Created, Is.Empty);

                host.LaunchTree();
                host.Stop();

                Assert.ThrowsAsync<InvalidOperationException>(
                    async () => await host.ExecuteDirect<SyncCommand>());
                Assert.That(_factory.Created, Is.Empty);
            }
            finally
            {
                host.Dispose();
            }
        }

        [Test]
        public async Task Execute_HonorsExternalCancellation_AndCleansUp()
        {
            var host = new ExecuteHostController(_factory);
            host.LaunchTree();

            using (var cts = new CancellationTokenSource())
            {
                try
                {
                    var task = host.ExecuteDirect<PendingCommand>(cts.Token);
                    var child = _factory.Created.OfType<PendingCommand>().Single();
                    Assert.That(child.DisposeCount, Is.EqualTo(0));

                    cts.Cancel();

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
                finally
                {
                    host.Dispose();
                }
            }
        }
    }
}
