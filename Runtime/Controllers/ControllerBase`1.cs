using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ControllerBase<TArg> : RunnableControllerNode, IControllerArgs<TArg>
    {
        protected ControllerBase(IControllerFactory controllerFactory)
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
