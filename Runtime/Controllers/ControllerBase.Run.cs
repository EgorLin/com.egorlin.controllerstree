using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;
using EgorLin.ControllersTree.States;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract partial class ControllerBase
    {
        /// <summary>
        /// Runs a controller of type T.
        /// This method creates an instance of the controller and starts it.
        /// </summary>
        /// <typeparam name="T">The type of the controller to run. Must implement IController.</typeparam>
        protected void Run<T>(CancellationToken cancellationToken) where T : class, IController
        {
            ThrowIfControllerWithResult<T>();
            RunInternal<T>(null, cancellationToken);
        }

        /// <summary>
        /// Runs a controller of type T that requires an argument of type TArg.
        /// This method creates an instance of the controller, sets the argument, and starts the controller.
        /// </summary>
        /// <typeparam name="T">The type of the controller to run. Must implement IController and IController&lt;TArg&gt;.</typeparam>
        /// <typeparam name="TArg">The type of the argument required by the controller.</typeparam>
        /// <param name="arg">The argument to pass to the controller.</param>
        protected void Run<T, TArg>(TArg arg, CancellationToken cancellationToken) where T : class, IController, IController<TArg>
        {
            ThrowIfControllerWithResult<T>();
            RunInternal<T, TArg>(arg, null, cancellationToken);
        }

        /// <summary>
        /// Runs a controller of type T using a specified controller factory.
        /// This method creates an instance of the controller and starts it.
        /// </summary>
        /// <typeparam name="T">The type of the controller to run. Must implement IController.</typeparam>
        /// <param name="factory">The factory to use when creating the controller.</param>
        protected void Run<T>(IControllerFactory factory, CancellationToken cancellationToken) where T : class, IController
        {
            ThrowIfControllerWithResult<T>();
            RunInternal<T>(factory, cancellationToken);
        }

        /// <summary>
        /// Runs a controller of type T that requires an argument of type TArg using a specified controller factory.
        /// This method creates an instance of the controller, sets the argument, and starts the controller.
        /// </summary>
        /// <typeparam name="T">The type of the controller to run. Must implement IController and IController&lt;TArg&gt;.</typeparam>
        /// <typeparam name="TArg">The type of the argument required by the controller.</typeparam>
        /// <param name="arg">The argument to pass to the controller.</param>
        /// <param name="factory">The factory to use when creating the controller.</param>
        protected void Run<T, TArg>(TArg arg, IControllerFactory factory, CancellationToken cancellationToken)
            where T : class, IController, IController<TArg>
        {
            ThrowIfControllerWithResult<T>();
            RunInternal<T, TArg>(arg, factory, cancellationToken);
        }
        
        /// <summary>
        /// Runs async a controller of type T.
        /// This method creates an instance of the controller and starts it.
        /// </summary>
        /// <typeparam name="T">The type of the controller to run. Must implement IControllerAsync.</typeparam>
        protected UniTask RunAsync<T>(CancellationToken cancellationToken) where T : class, IControllerAsync
        {
            ThrowIfControllerWithResult<T>();
            return RunInternalAsync<T>(null, cancellationToken);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private IController RunInternal<T>(IControllerFactory factory, CancellationToken cancellationToken)
            where T : class, IController
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfControllerHasIncorrectState();
            var controller = Create<T>(factory);
            Start(controller, cancellationToken);
            return controller;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private IController RunInternal<T, TArg>(TArg arg, IControllerFactory factory, CancellationToken cancellationToken)
            where T : class, IController, IController<TArg>
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfControllerHasIncorrectState();
            var controller = Create<T>(factory);
            ((IController<TArg>)controller).SetArgInternal(arg);
            Start(controller, cancellationToken);
            return controller;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private async UniTask<IController> RunInternalAsync<T>(IControllerFactory factory, CancellationToken cancellationToken)
            where T : class, IControllerAsync
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfControllerHasIncorrectState();
            var controller = Create<T>(factory);
            Start(controller, cancellationToken);
            var controllerAsync = (IControllerAsync)controller;
            await controllerAsync.StartAsync(cancellationToken);
            return controller;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private IController Create<T>(IControllerFactory factory)
            where T : class, IController
        {
            factory ??= _controllerFactory;
            var controller = factory.Create<T>();
            
            controller.OnSpawn();
            
            return controller;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Start(IController controller, CancellationToken token)
        {
            controller.Initialize(token, CancellationToken);

            AddChild(controller);

            try
            {
                controller.Start();
            }
            catch (Exception exception)
            {
                using (controller)
                {
                    controller.Stop(exception);
                    RemoveChild(controller);
                }

                throw;
            }
        }

        [Conditional("UNITY_EDITOR")]
        private static void ThrowIfControllerWithResult<T>()
        {
            var controllerType = typeof(T);
            var controllerWithResultBaseInterface = typeof(IControllerWithResult<>);
            var interfaces = controllerType.GetInterfaces();
            if (interfaces.Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == controllerWithResultBaseInterface))
            {
                throw new Exception(
                    $"{controllerType.Name}: ControllerWithResult cannot be started with {nameof(Run)}");
            }
        }

        [Conditional("UNITY_EDITOR")]
        private void ThrowIfControllerHasIncorrectState()
        {
            if (_state != ControllerState.Running)
            {
                throw new InvalidOperationException($"{Name} Can't Execute from {_state} state.");
            }
        }
    }
}