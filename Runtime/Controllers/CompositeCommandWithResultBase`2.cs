using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class CompositeCommandWithResultBase<TArg, TResult>
        : ResultCommandNode<TResult>, IChildContainer, IControllerArgs<TArg>
    {
        private readonly IControllerFactory _controllerFactory;
        private List<ControllerNode> _childControllers;

        protected CompositeCommandWithResultBase(IControllerFactory controllerFactory)
        {
            _controllerFactory = controllerFactory ?? throw new ArgumentNullException(nameof(controllerFactory));
        }

        protected TArg Args { get; private set; }

        void IControllerArgs<TArg>.SetArg(TArg arg)
        {
            Args = arg;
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

        internal sealed override void StopChildren(ref List<Exception> exceptions)
        {
            ControllerChildren.StopChildren(_childControllers, ref exceptions);
        }

        internal sealed override void DisposeChildren(ref List<Exception> exceptions)
        {
            ControllerChildren.DisposeChildren(ref _childControllers, ref exceptions);
        }

        protected UniTask Execute<T>(CancellationToken cancellationToken = default)
            where T : CommandBase
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var command = ControllerChildren.CreateNode<T>(_controllerFactory);
            return ControllerChildren.ExecuteCore(this, this, command, cancellationToken);
        }

        protected UniTask<TChildResult> Execute<T, TChildResult>(CancellationToken cancellationToken = default)
            where T : CommandWithResultBase<TChildResult>
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotRunning();

            var command = ControllerChildren.CreateNode<T>(_controllerFactory);
            return ControllerChildren.ExecuteCore(this, this, command, cancellationToken);
        }

        protected CommandArgScope<TChildArg> Pass<TChildArg>(TChildArg arg)
        {
            return new CommandArgScope<TChildArg>(this, this, arg);
        }
    }
}
