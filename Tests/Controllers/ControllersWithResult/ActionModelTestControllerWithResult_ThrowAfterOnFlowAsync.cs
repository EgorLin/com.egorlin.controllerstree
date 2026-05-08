using System.Threading;
using App.Scripts.Modules.ControllersTree.Core.Interfaces;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Modules.ControllersTree.Tests.Controllers.ControllersWithResult
{
    internal class ActionModelTestControllerWithResult_ThrowAfterOnFlowAsync : ActionModelTestControllerWithResult
    {
        internal ActionModelTestControllerWithResult_ThrowAfterOnFlowAsync(
            IControllerFactory controllerFactory,
            TestControllersActionModel testControllersActionModel)
            : base(controllerFactory, testControllersActionModel)
        {
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            await base.OnExecute(cancellationToken);
            ThrowAfterFlowAsync(cancellationToken).Forget();
        }

        private async UniTask ThrowAfterFlowAsync(CancellationToken cancellationToken)
        {
            await UniTask.Delay(10, cancellationToken: cancellationToken);
            throw new TestControllersException(TestControllersMethodsNamesConsts.CompleteMethodName);
        }
    }
}
