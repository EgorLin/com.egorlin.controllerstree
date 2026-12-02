using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading;
using EgorLin.ControllersTree.Controllers;
using NUnit.Framework;

namespace EgorLin.ControllersTree.Tests
{
    [TestFixture]
    public sealed class ControllerOptimizationTests
    {
        private TestControllerFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _factory = new TestControllerFactory();
        }

        [Test]
        public void LaunchedTree_SharesRootToken_WithZeroPerChildCtsOrDisposablesList()
        {
            var root = new RunChildRootController(_factory);
            root.LaunchTree();

            try
            {
                var child = _factory.Created.OfType<SimpleChildController>().Single();
                var handler = _factory.Created.OfType<SimpleHandler>().Single();

                Assert.That(GetNodeField(root, "_lifetimeTokenSource"), Is.Not.Null);
                Assert.That(GetNodeField(root, "_disposables"), Is.Null);

                Assert.That(GetNodeField(child, "_lifetimeTokenSource"), Is.Null);
                Assert.That(GetNodeField(child, "_disposables"), Is.Null);
                Assert.That(GetBranchField(child, "_childControllers"), Is.Null);

                Assert.That(GetNodeField(handler, "_lifetimeTokenSource"), Is.Null);
                Assert.That(GetNodeField(handler, "_disposables"), Is.Null);
            }
            finally
            {
                root.Dispose();
            }
        }

        [Test]
        public void Dispose_ReleasesChildAndDisposableLists()
        {
            var root = new TreeRootController(_factory);
            root.LaunchTree();

            Assert.That(GetBranchField(root, "_childControllers"), Is.Not.Null);
            Assert.That(GetNodeField(root, "_disposables"), Is.Not.Null);

            root.Dispose();

            Assert.That(GetBranchField(root, "_childControllers"), Is.Null);
            Assert.That(GetNodeField(root, "_disposables"), Is.Null);
            Assert.That(GetNodeField(root, "_lifetimeTokenSource"), Is.Null);
        }

        [Test]
        public void Disposables_AddedDuringDispose_AreDisposedImmediatelyWithoutMutatingList()
        {
            var controller = new AddingDisposableController(_factory);
            Assert.That(GetNodeField(controller, "_disposables"), Is.Not.Null);

            controller.Dispose();

            Assert.That(controller.First.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.AddedDuringDispose, Is.Not.Null);
            Assert.That(controller.AddedDuringDispose.DisposeCount, Is.EqualTo(1));
            Assert.That(GetNodeField(controller, "_disposables"), Is.Null);

            controller.Dispose();
            Assert.That(controller.First.DisposeCount, Is.EqualTo(1));
            Assert.That(controller.AddedDuringDispose.DisposeCount, Is.EqualTo(1));
        }

        private static object GetNodeField(object target, string fieldName)
        {
            var field = typeof(ControllerNode).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' was not found on ControllerNode.");
            return field.GetValue(target);
        }

        private static object GetBranchField(object target, string fieldName)
        {
            var field = typeof(BranchControllerBase).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' was not found on BranchControllerBase.");
            return field.GetValue(target);
        }
    }

    public sealed class AddingDisposableController : ControllerBase
    {
        public CountingDisposable First { get; }
        public CountingDisposable AddedDuringDispose { get; private set; }

        public AddingDisposableController(Interfaces.IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
            First = new CountingDisposable();
            AddDisposable(First);
            AddDisposable(
                new CallbackDisposable(
                    () =>
                    {
                        AddedDuringDispose = new CountingDisposable();
                        AddDisposable(AddedDuringDispose);
                    }));
        }
    }
}
