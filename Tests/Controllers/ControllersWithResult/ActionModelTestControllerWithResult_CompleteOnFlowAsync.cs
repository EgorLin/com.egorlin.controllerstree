using System.Threading;
using App.Scripts.Modules.ControllersTree.Core.Interfaces;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Modules.ControllersTree.Tests.Controllers.ControllersWithResult
{
    internal class ActionModelTestControllerWithResult_CompleteOnFlowAsync : ActionModelTestControllerWithResult
    {
        public ActionModelTestControllerWithResult_CompleteOnFlowAsync(
            IControllerFactory controllerFactory,
            TestControllersActionModel testControllersActionModel)
            : base(controllerFactory, testControllersActionModel)
        {
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            await base.OnExecute(cancellationToken);
            Complete(new TestEmptyControllerResult(Args.InputString));
        }
    }
}
