using System.Threading;
using App.Scripts.Modules.ControllersTree.Core.Controllers;
using App.Scripts.Modules.ControllersTree.Core.Interfaces;
using App.Scripts.Modules.ControllersTree.Core.Utils;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Modules.ControllersTree.Tests.Controllers.ControllersWithResult
{
    internal class ActionModelTestControllerWithResult : ControllerWithResultBase<TestControllerArgs, TestEmptyControllerResult>
    {
        protected readonly TestControllersActionModel TestControllersActionModel;

        internal ActionModelTestControllerWithResult(
            IControllerFactory controllerFactory,
            TestControllersActionModel testControllersActionModel)
            : base(controllerFactory)
        {
            TestControllersActionModel = testControllersActionModel;
        }

        protected override void OnStart()
        {
            base.OnStart();
            AddDisposable(new DisposableToken(() =>
            {
                TestControllersActionModel.TriggerDispose();
            }));
            TestControllersActionModel.Args = Args.InputString;
            TestControllersActionModel.TriggerStart();
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            await base.OnExecute(cancellationToken);
            await UniTask.Delay(10, cancellationToken: cancellationToken);
            TestControllersActionModel.TriggerFlow();
            await UniTask.Delay(10, cancellationToken: cancellationToken);
        }

        protected override void OnStop()
        {
            TestControllersActionModel.TriggerStop();
        }
    }
}
