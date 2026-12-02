using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ControllerBase : RunnableControllerNode
    {
        protected ControllerBase(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }
    }
}
