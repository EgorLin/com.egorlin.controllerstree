using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class CommandNode : ControllerNode
    {
        protected CommandNode()
        {
        }

        protected abstract UniTask OnExecute(CancellationToken cancellationToken);

        internal UniTask ExecuteInternal(CancellationToken cancellationToken)
        {
            return OnExecute(cancellationToken);
        }
    }
}
