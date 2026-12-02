using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Controllers
{
    public readonly struct ControllerArgScope<TArg>
    {
        private readonly BranchControllerBase _owner;
        private readonly TArg _arg;

        internal ControllerArgScope(BranchControllerBase owner, TArg arg)
        {
            _owner = owner;
            _arg = arg;
        }

        public void Run<T>(CancellationToken cancellationToken = default)
            where T : RunnableControllerNode, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var container = (IChildContainer)_owner;
            var controller = ControllerChildren.CreateNode<T>(container.Factory);
            controller.SetArg(_arg);
            ControllerChildren.StartChild(_owner, container, controller, cancellationToken);
        }

        public void Handle<T>(CancellationToken cancellationToken = default)
            where T : HandlerNode, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var container = (IChildContainer)_owner;
            var handler = ControllerChildren.CreateNode<T>(container.Factory);
            handler.SetArg(_arg);
            ControllerChildren.StartChild(_owner, container, handler, cancellationToken);
        }

        public UniTask Execute<T>(CancellationToken cancellationToken = default)
            where T : CommandNode, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var container = (IChildContainer)_owner;
            var command = ControllerChildren.CreateNode<T>(container.Factory);
            command.SetArg(_arg);
            return ControllerChildren.ExecuteCore(_owner, container, command, cancellationToken);
        }

        public UniTask<TResult> Execute<T, TResult>(CancellationToken cancellationToken = default)
            where T : ResultCommandNode<TResult>, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var container = (IChildContainer)_owner;
            var command = ControllerChildren.CreateNode<T>(container.Factory);
            command.SetArg(_arg);
            return ControllerChildren.ExecuteCore(_owner, container, command, cancellationToken);
        }

        public UniTask Wait<T>(CancellationToken cancellationToken = default)
            where T : AsyncControllerNode, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var container = (IChildContainer)_owner;
            var controller = ControllerChildren.CreateNode<T>(container.Factory);
            controller.SetArg(_arg);
            return ControllerChildren.WaitCore(_owner, container, controller, cancellationToken);
        }

        public UniTask<TResult> Wait<T, TResult>(CancellationToken cancellationToken = default)
            where T : ResultControllerNode<TResult>, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var container = (IChildContainer)_owner;
            var controller = ControllerChildren.CreateNode<T>(container.Factory);
            controller.SetArg(_arg);
            return ControllerChildren.WaitCore(_owner, container, controller, cancellationToken);
        }

        private void ValidateOwner()
        {
            if (_owner == null)
            {
                throw new InvalidOperationException($"{nameof(ControllerArgScope<TArg>)} is not initialized.");
            }
        }
    }

    public readonly struct CommandArgScope<TArg>
    {
        private readonly ControllerNode _owner;
        private readonly IChildContainer _container;
        private readonly TArg _arg;

        internal CommandArgScope(ControllerNode owner, IChildContainer container, TArg arg)
        {
            _owner = owner;
            _container = container;
            _arg = arg;
        }

        public UniTask Execute<T>(CancellationToken cancellationToken = default)
            where T : CommandNode, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var command = ControllerChildren.CreateNode<T>(_container.Factory);
            command.SetArg(_arg);
            return ControllerChildren.ExecuteCore(_owner, _container, command, cancellationToken);
        }

        public UniTask<TResult> Execute<T, TResult>(CancellationToken cancellationToken = default)
            where T : ResultCommandNode<TResult>, IControllerArgs<TArg>
        {
            ValidateOwner();
            cancellationToken.ThrowIfCancellationRequested();
            _owner.ThrowIfNotRunning();

            var command = ControllerChildren.CreateNode<T>(_container.Factory);
            command.SetArg(_arg);
            return ControllerChildren.ExecuteCore(_owner, _container, command, cancellationToken);
        }

        private void ValidateOwner()
        {
            if (_owner == null || _container == null)
            {
                throw new InvalidOperationException($"{nameof(CommandArgScope<TArg>)} is not initialized.");
            }
        }
    }
}
