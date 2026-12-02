namespace EgorLin.ControllersTree.Controllers
{
    public abstract class CommandWithResultBase<TResult> : ResultCommandNode<TResult>
    {
        protected CommandWithResultBase()
        {
        }
    }
}
