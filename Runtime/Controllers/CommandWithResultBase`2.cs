using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class CommandWithResultBase<TArg, TResult> : ResultCommandNode<TResult>, IControllerArgs<TArg>
    {
        protected CommandWithResultBase()
        {
        }

        protected TArg Args { get; private set; }

        void IControllerArgs<TArg>.SetArg(TArg arg)
        {
            Args = arg;
        }
    }
}
