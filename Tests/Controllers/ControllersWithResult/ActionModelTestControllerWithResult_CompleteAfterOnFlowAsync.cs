using System.Threading;
using App.Scripts.Modules.ControllersTree.Core.Interfaces;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Modules.ControllersTree.Tests.Controllers.ControllersWithResult
{
    internal class ActionModelTestControllerWithResult_CompleteAfterOnFlowAsync : ActionModelTestControllerWithResult
    {
        internal ActionModelTestControllerWithResult_CompleteAfterOnFlowAsync(
            IControllerFactory controllerFactory,
            TestControllersActionModel testControllersActionModel)
            : base(controllerFactory, testControllersActionModel)
        {
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            await base.OnExecute(cancellationToken);
            AfterFlowAsync(cancellationToken).Forget();
        }

        private async UniTask AfterFlowAsync(CancellationToken cancellationToken)
        {
            await UniTask.Delay(10, cancellationToken: cancellationToken);
            Complete(new TestEmptyControllerResult(Args.InputString));
        }
    }
}
