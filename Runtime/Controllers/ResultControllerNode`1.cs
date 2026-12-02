using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ResultControllerNode<TResult> : BranchControllerBase
    {
        protected ResultControllerNode(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected abstract UniTask<TResult> OnExecute(CancellationToken cancellationToken);

        internal UniTask<TResult> ExecuteInternal(CancellationToken cancellationToken)
        {
            return OnExecute(cancellationToken);
        }
    }
}
