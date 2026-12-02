namespace EgorLin.ControllersTree.Controllers
{
    public abstract class HandlerNode : ControllerNode
    {
        protected HandlerNode()
        {
        }

        protected virtual void OnStart()
        {
        }

        protected virtual void OnStop()
        {
        }

        internal sealed override void OnStartCore()
        {
            OnStart();
        }

        internal sealed override void OnStopCore()
        {
            OnStop();
        }
    }
}
