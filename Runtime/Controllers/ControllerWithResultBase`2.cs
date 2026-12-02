using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ControllerWithResultBase<TArg, TResult> : ResultControllerNode<TResult>, IControllerArgs<TArg>
    {
        protected ControllerWithResultBase(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected TArg Args { get; private set; }

        void IControllerArgs<TArg>.SetArg(TArg arg)
        {
            Args = arg;
        }
    }
}
