using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerWaitTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public async Task Wait_AsyncController_StartsChildrenAndDisposesAllOnCompletion()
        {
            var host = new ExecuteHostController(_factory);
            host.LaunchTree();

            try
            {
                var waitTask = host.WaitDirect<SampleAsyncController>();
                var asyncCtrl = _factory.Created.OfType<SampleAsyncController>().Single();
                var childCtrl = _factory.Created.OfType<SimpleChildController>().Single();
                var childHandler = _factory.Created.OfType<SimpleHandler>().Single();

                Assert.That(asyncCtrl.StartCount, Is.EqualTo(1));
                Assert.That(asyncCtrl.ExecuteCount, Is.EqualTo(1));
                Assert.That(childCtrl.StartCount, Is.EqualTo(1));
                Assert.That(childHandler.StartCount, Is.EqualTo(1));
                Assert.That(asyncCtrl.DisposeCount, Is.EqualTo(0));

                asyncCtrl.Gate.TrySetResult();
                await waitTask;

                Assert.That(asyncCtrl.StopCount, Is.EqualTo(1));
                Assert.That(asyncCtrl.DisposeCount, Is.EqualTo(1));
                Assert.That(childCtrl.StopCount, Is.EqualTo(1));
                Assert.That(childCtrl.DisposeCount, Is.EqualTo(1));
                Assert.That(childHandler.StopCount, Is.EqualTo(1));
                Assert.That(childHandler.DisposeCount, Is.EqualTo(1));
            }
            finally
            {
                host.Dispose();
            }
        }

        [Test]
        public async Task Wait_ArgAndResultControllers_ReturnResultsAndCleanUp()
        {
            var host = new ExecuteHostController(_factory);
            host.LaunchTree();

            try
            {
                await host.WaitArgDirect<SampleArgAsyncController, ITestBaseArg>(new TestDerivedArg(9));
                var argAsync = _factory.Created.OfType<SampleArgAsyncController>().Single();
                Assert.That(argAsync.SeenValue, Is.EqualTo(9));
                Assert.That(argAsync.DisposeCount, Is.EqualTo(1));

                var result = await host.WaitResultDirect<SampleResultController, int>();
                Assert.That(result, Is.EqualTo(133));
                var resultCtrl = _factory.Created.OfType<SampleResultController>().Single();
                Assert.That(resultCtrl.StartCount, Is.EqualTo(1));
                Assert.That(resultCtrl.StopCount, Is.EqualTo(1));
                Assert.That(resultCtrl.DisposeCount, Is.EqualTo(1));

                var argResult = await host.WaitArgResultDirect<SampleArgResultController, ITestBaseArg, int>(
                    new TestDerivedArg(11));
                Assert.That(argResult, Is.EqualTo(27));
                var argResultCtrl = _factory.Created.OfType<SampleArgResultController>().Single();
                var argHandler = _factory.Created.OfType<ArgHandler>().Single();
                Assert.That(argResultCtrl.DisposeCount, Is.EqualTo(1));
                Assert.That(argHandler.SeenValue, Is.EqualTo(11));
                Assert.That(argHandler.DisposeCount, Is.EqualTo(1));
            }
            finally
            {
                host.Dispose();
            }
        }
    }
}
