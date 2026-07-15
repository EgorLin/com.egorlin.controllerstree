using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.ControllersTree.Interfaces
{
    public interface IControllerAsync : IController
    {
        internal UniTask StartAsync(CancellationToken token);
    }
}