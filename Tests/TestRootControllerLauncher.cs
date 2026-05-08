using System.Threading;
using App.Scripts.Modules.ControllersTree.Core.Contracts;
using App.Scripts.Modules.ControllersTree.Core.Interfaces;
using App.Scripts.Modules.ControllersTree.Substitute.Runtime;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Modules.ControllersTree.Tests
{
    public static class TestRootControllerLauncher
    {
        public static TestNodeRoot Launch(IControllerFactory controllerFactory,
                                                CancellationToken cancellationToken)
        {
            var testRootController = new TestNodeRoot(controllerFactory);
            testRootController.LaunchTree(cancellationToken);

            return testRootController;
        }

        public static void Launch<T, TArg>(
            TArg arg,
            IControllerFactory controllerFactory,
            CancellationToken cancellationToken)
            where T : class, IController, IController<TArg>
        {
            var testRootController = new TestNodeRoot(controllerFactory);
            testRootController.LaunchTree(cancellationToken);

            testRootController.Execute<T, TArg>(arg);
        }

        public static UniTask LaunchAsync<T>(
            IControllerFactory controllerFactory,
            CancellationToken cancellationToken)
            where T : class, IControllerWithResult<EmptyControllerResult>, IController<EmptyControllerArg>
        {
            var testRootController = new TestNodeRoot(controllerFactory);
            testRootController.LaunchTree(cancellationToken);

            return testRootController.ExecuteAndWaitResultAsync<T>(cancellationToken);
        }

        public static void Launch<T, TArg>(
            IControllerFactory controllerFactory,
            TArg arg,
            CancellationToken cancellationToken)
            where T : class, IController, IController<TArg>
        {
            var testRootController = new TestNodeRoot(controllerFactory);
            testRootController.LaunchTree(cancellationToken);

            testRootController.Execute<T, TArg>(arg);
        }

        public static UniTask LaunchAsync<T, TArg>(
            TArg arg,
            IControllerFactory controllerFactory,
            CancellationToken cancellationToken)
            where T : class, IControllerWithResult<EmptyControllerResult>, IController<TArg>
        {
            var testRootController = new TestNodeRoot(controllerFactory);
            testRootController.LaunchTree(cancellationToken);

            return testRootController.ExecuteAndWaitResultAsync<T, TArg>(arg, cancellationToken);
        }

        public static UniTask<TResult> LaunchAsync<T, TArg, TResult>(
            TArg arg,
            IControllerFactory controllerFactory,
            CancellationToken cancellationToken)
            where T : class, IControllerWithResult<TResult>, IController<TArg>
        {
            var testRootController = new TestNodeRoot(controllerFactory);
            testRootController.LaunchTree(cancellationToken);

            return testRootController.ExecuteAndWaitResultAsync<T, TArg, TResult>(arg, cancellationToken);
        }
    }
}