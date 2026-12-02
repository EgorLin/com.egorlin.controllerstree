using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class AsyncControllerBase : AsyncControllerNode
    {
        protected AsyncControllerBase(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }
    }
}
