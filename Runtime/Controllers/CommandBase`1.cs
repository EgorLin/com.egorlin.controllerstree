using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class CommandBase<TArg> : CommandNode, IControllerArgs<TArg>
    {
        protected CommandBase()
        {
        }

        protected TArg Args { get; private set; }

        void IControllerArgs<TArg>.SetArg(TArg arg)
        {
            Args = arg;
        }
    }
}
