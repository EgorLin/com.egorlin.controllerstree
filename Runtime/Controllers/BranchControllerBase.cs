using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class BranchControllerBase : ControllerNode, IChildContainer
    {
        private readonly IControllerFactory _controllerFactory;
        private List<ControllerNode> _childControllers;

        protected BranchControllerBase(IControllerFactory controllerFactory)
        {
            _controllerFactory = controllerFactory ?? throw new ArgumentNullException(nameof(controllerFactory));
        }

        IControllerFactory IChildContainer.Factory => _controllerFactory;

        void IChildContainer.AddChild(ControllerNode child)
        {
            ControllerChildren.AddChild(ref _childControllers, child);
        }

        void IChildContainer.RemoveChild(ControllerNode child)
        {
            ControllerChildren.RemoveChild(_childControllers, child);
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

        internal sealed override void StopChildren(ref List<Exception> exceptions)
        {
            ControllerChildren.StopChildren(_childControllers, ref exceptions);
        }

        internal sealed override void DisposeChildren(ref List<Exception> exceptions)
        {
            ControllerChildren.DisposeChildren(ref _childControllers, ref exceptions);
        }

        protected void Run<T>(CancellationToken cancellationToken = default)
            where T : ControllerBase
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var controller = ControllerChildren.CreateNode<T>(_controllerFactory);
            ControllerChildren.StartChild(this, this, controller, cancellationToken);
        }

        protected void Handle<T>(CancellationToken cancellationToken = default)
            where T : HandlerBase
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var handler = ControllerChildren.CreateNode<T>(_controllerFactory);
            ControllerChildren.StartChild(this, this, handler, cancellationToken);
        }

        protected UniTask Execute<T>(CancellationToken cancellationToken = default)
            where T : CommandBase
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var command = ControllerChildren.CreateNode<T>(_controllerFactory);
            return ControllerChildren.ExecuteCore(this, this, command, cancellationToken);
        }

        protected UniTask<TResult> Execute<T, TResult>(CancellationToken cancellationToken = default)
            where T : CommandWithResultBase<TResult>
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var command = ControllerChildren.CreateNode<T>(_controllerFactory);
            return ControllerChildren.ExecuteCore(this, this, command, cancellationToken);
        }

        protected UniTask Wait<T>(CancellationToken cancellationToken = default)
            where T : AsyncControllerBase
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var controller = ControllerChildren.CreateNode<T>(_controllerFactory);
            return ControllerChildren.WaitCore(this, this, controller, cancellationToken);
        }

        protected UniTask<TResult> Wait<T, TResult>(CancellationToken cancellationToken = default)
            where T : ControllerWithResultBase<TResult>
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var controller = ControllerChildren.CreateNode<T>(_controllerFactory);
            return ControllerChildren.WaitCore(this, this, controller, cancellationToken);
        }

        protected ControllerArgScope<TArg> Pass<TArg>(TArg arg)
        {
            return new ControllerArgScope<TArg>(this, arg);
        }
    }
}
