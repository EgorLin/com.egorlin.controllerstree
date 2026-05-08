using System.Threading;
using App.Scripts.Modules.ControllersTree.Core.Interfaces;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Modules.ControllersTree.Tests.Controllers.ControllersWithResult
{
    internal class ActionModelTestControllerWithResult_FailOnFlowAsync : ActionModelTestControllerWithResult
    {
        internal ActionModelTestControllerWithResult_FailOnFlowAsync(
            IControllerFactory controllerFactory,
            TestControllersActionModel testControllersControllersModel)
            : base(controllerFactory, testControllersControllersModel)
        {
        }

        protected override UniTask OnExecute(CancellationToken cancellationToken)
        {
            Fail(new TestControllersException(TestControllersMethodsNamesConsts.OnFlowAsyncMethodName));
            return UniTask.CompletedTask;
        }
    }
}
