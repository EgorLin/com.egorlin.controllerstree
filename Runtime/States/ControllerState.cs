namespace EgorLin.ControllersTree.States
{
    internal enum ControllerState : byte
    {
        Created,
        Initialized,
        Running,
        Stopping,
        Stopped,
        Disposing,
        Disposed
    }
}
