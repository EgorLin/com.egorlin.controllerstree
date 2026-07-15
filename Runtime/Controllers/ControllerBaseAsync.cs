using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ControllerBaseAsync : ControllerBase, IControllerAsync
    {
        protected ControllerBaseAsync(IControllerFactory controllerFactory) : base(controllerFactory)
        {
        }

        UniTask IControllerAsync.StartAsync(CancellationToken token)
        {
            return OnStartAsync(token);
        }

        protected virtual UniTask OnStartAsync(CancellationToken token)
        {
            return UniTask.CompletedTask;
        }
    }
}