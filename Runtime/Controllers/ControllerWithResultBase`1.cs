using EgorLin.ControllersTree.Contracts;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ControllerWithResultBase<TResult> : ControllerWithResultBase<EmptyControllerArg, TResult>, IControllerWithResult<TResult>
    {
        protected ControllerWithResultBase(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }
    }
}