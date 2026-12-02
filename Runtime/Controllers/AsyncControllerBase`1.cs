using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class AsyncControllerBase<TArg> : AsyncControllerNode, IControllerArgs<TArg>
    {
        protected AsyncControllerBase(IControllerFactory controllerFactory)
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
