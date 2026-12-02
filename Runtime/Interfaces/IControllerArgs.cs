namespace EgorLin.ControllersTree.Interfaces
{
    public interface IControllerArgs<in TArg>
    {
        internal void SetArg(TArg arg);
    }
}
