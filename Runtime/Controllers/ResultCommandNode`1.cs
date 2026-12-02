using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ResultCommandNode<TResult> : ControllerNode
    {
        protected ResultCommandNode()
        {
        }

        protected abstract UniTask<TResult> OnExecute(CancellationToken cancellationToken);

        internal UniTask<TResult> ExecuteInternal(CancellationToken cancellationToken)
        {
            return OnExecute(cancellationToken);
        }
    }
}
