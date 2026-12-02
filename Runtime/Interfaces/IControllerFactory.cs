using EgorLin.ControllersTree.Controllers;

namespace EgorLin.ControllersTree.Interfaces
{
    public interface IControllerFactory
    {
        T Create<T>() where T : ControllerNode;
    }
}
