using System.Threading;
using App.Scripts.Modules.ControllersTree.Core.Interfaces;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Modules.ControllersTree.Tests.Controllers.ControllersWithResult.Childs
{
    internal class ActionModelTestControllerWithResultAndChildControllers_FailOnFlowAsync : ActionModelTestControllerWithResultAndChildControllers
    {
        internal ActionModelTestControllerWithResultAndChildControllers_FailOnFlowAsync(
            IControllerFactory controllerFactory,
            TestControllersActionModel testControllersActionModel)
            : base(controllerFactory, testControllersActionModel)
        {
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            TestControllersActionModel.TriggerFlow();

            await StartChildControllersAsync(cancellationToken);
            throw new TestControllersException(TestControllersMethodsNamesConsts.OnFlowAsyncMethodName);
        }
    }
}
