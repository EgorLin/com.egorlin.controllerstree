using App.Scripts.Modules.ControllersTree.Core.Interfaces;

namespace App.Scripts.Modules.ControllersTree.Tests.Controllers.ControllersWithResult
{
    internal class ActionModelTestControllerWithResult_CompleteOnStart : ActionModelTestControllerWithResult
    {
        internal ActionModelTestControllerWithResult_CompleteOnStart(
            IControllerFactory controllerFactory,
            TestControllersActionModel testControllersActionModel)
            : base(controllerFactory, testControllersActionModel)
        {
        }

        protected override void OnStart()
        {
            base.OnStart();
            Complete(new TestEmptyControllerResult(Args.InputString));
        }
    }
}
