namespace EgorLin.ControllersTree.Interfaces
{
    public interface IControllerFactory
    {
        IController Create<T>() where T : class, IController;
        void Recycle(IController controller);
    }
}