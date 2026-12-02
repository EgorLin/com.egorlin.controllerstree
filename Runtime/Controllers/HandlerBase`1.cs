using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class HandlerBase<TArg> : HandlerNode, IControllerArgs<TArg>
    {
        protected HandlerBase()
        {
        }

        protected TArg Args { get; private set; }

        void IControllerArgs<TArg>.SetArg(TArg arg)
        {
            Args = arg;
        }
    }
}
