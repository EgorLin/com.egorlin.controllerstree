using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class RunnableControllerNode : BranchControllerBase
    {
        protected RunnableControllerNode(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }
    }
}
