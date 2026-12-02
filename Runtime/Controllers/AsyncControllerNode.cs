using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class AsyncControllerNode : BranchControllerBase
    {
        protected AsyncControllerNode(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected abstract UniTask OnExecute(CancellationToken cancellationToken);

        internal UniTask ExecuteInternal(CancellationToken cancellationToken)
        {
            return OnExecute(cancellationToken);
        }
    }
}
