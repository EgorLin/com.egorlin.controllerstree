using System;
using System.Linq;
using System.Threading;
using EgorLin.Collections.Unsafe;
using EgorLin.ControllersTree.Interfaces;
using EgorLin.ControllersTree.States;
using EgorLin.ControllersTree.Utils;
using EgorLin.Pools;
using UnityEngine.Pool;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract partial class ControllerBase : IController, IDisposable
    {
        private readonly IControllerFactory _controllerFactory;
        
        private FastList<IController> _childControllers;
        private ControllerCompositeDisposable _compositeDisposables;
        
        private string _name;
        private CancellationToken _lifetimeToken;
        private CancellationTokenSource _lifetimeTokenSource;
        private ControllerState _state;

        public string Name
        {
            get
            {
                if (string.IsNullOrEmpty(_name))
                {
                    _name = GetType().Name;
                }
                return _name;
            }
        }

        protected CancellationToken CancellationToken => _lifetimeToken;

        CancellationToken IController.CancellationToken => _lifetimeToken;

        partial void ProfileOnCreated();
        partial void ProfileOnStart();
        partial void ProfileOnStop();

        protected ControllerBase(IControllerFactory controllerFactory)
        {
            _controllerFactory = controllerFactory;
        }

        public void AddDisposable(IDisposable disposable)
        {
            _compositeDisposables.Add(disposable);
        }

        public void AddDisposables(ReadOnlySpan<IDisposable> collection)
        {
            _compositeDisposables.AddRange(collection);
        }

        void IController.OnSpawn()
        {
            _compositeDisposables = ControllerCompositeDisposable.Create();
            _childControllers = PoolFastList<IController>.Spawn();
            _state = ControllerState.Created;
            
            OnSpawnInternal();
        }

        protected virtual void OnSpawnInternal()
        {
            
        }

        protected virtual void OnStart()
        {
        }

        protected virtual void OnStop()
        {
        }

        void IController.Initialize(CancellationToken externalCancellationToken, CancellationToken parentCancellationToken)
        {
            switch (_state)
            {
                case ControllerState.Created:
                {
                    _lifetimeTokenSource = CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken, parentCancellationToken);
                    AddDisposable(_lifetimeTokenSource);
                    _lifetimeToken = _lifetimeTokenSource.Token;
                    _lifetimeToken.ThrowIfCancellationRequested();
                    
                    _lifetimeToken.Register(
                        static state => ((IController)state).Stop(),
                        this,
                        useSynchronizationContext: true
                    );
                    
                    _state = ControllerState.Initialized;
                    ProfileOnCreated();
                    break;
                }
                default:
                    throw new InvalidOperationException($"{Name} Initialized called from non-'Created' state. Current state: {_state}");
            }
        }

        void IController.Start()
        {
            switch (_state)
            {
                case ControllerState.Initialized:
                {
                    _state = ControllerState.Running;
                    OnStart();
                    ProfileOnStart();
                    break;
                }
                default:
                    throw new InvalidOperationException($"{Name} Controller should be initialized before adding. Current state: {_state}");
            }
        }

        void IDisposable.Dispose()
        {
            try
            {
                ((IController)this).Stop();
            }
            finally
            {
                DisposeInternal();
                _controllerFactory.Recycle(this);
            }
        }

        void IController.Stop()
        {
            switch (_state)
            {
                case ControllerState.Created:
                case ControllerState.Initialized:
                case ControllerState.Running:
                    StopChildrenAndSelf();
                    ProfileOnStop();
                    break;
                case ControllerState.Stopped:
                case ControllerState.Disposed:
                    break;
                default:
                    throw new InvalidOperationException($"{Name} Controller can not be stopped from current state: {_state}");
            }
        }

        void IController.Stop(Exception rootCauseException)
        {
            try
            {
                ((IController)this).Stop();
            }
            catch (Exception exception)
            {
                throw new AggregateException(rootCauseException, exception);
            }
        }

        private void DisposeInternal()
        {
            switch (_state)
            {
                case ControllerState.Initialized:
                case ControllerState.Running:
                case ControllerState.Stopped:
                {
                    _lifetimeTokenSource?.Cancel();
                    _compositeDisposables.Dispose();
                    PoolFastList<IController>.Recycle(_childControllers);
                    _state = ControllerState.Disposed;
                    break;
                }

                case ControllerState.Disposed:
                    break;

                default:
                    throw new InvalidOperationException($"{Name} Controller can not be disposed from current state: {_state}");
            }
        }

        private void AddChild(IController controller)
        {
            _childControllers.Add(controller);
        }

        private void RemoveChild(IController controller)
        {
            _childControllers.Remove(controller);
        }

        private void StopChildrenAndSelf()
        {
            using var poolToken = ListPool<Exception>.Get(out var exceptions);
            var childControllers = _childControllers.ToArray();
            foreach (var child in childControllers)
            {
                try
                {
                    child.Stop();
                }
                catch (Exception exception)
                {
                    exceptions.Add(exception);
                }
            }

            foreach (var childController in _childControllers)
            {
                AddDisposable(childController);
            }
            
            _state = ControllerState.Stopped;

            try
            {
                OnStop();
            }
            catch (Exception exception)
            {
                if (exceptions.Any())
                {
                    exceptions.Add(exception);
                }
                else
                {
                    throw;
                }
            }

            if (exceptions.Any())
            {
                throw new AggregateException(exceptions);
            }
        }

        public override string ToString()
        {
            return _state switch
            {
                ControllerState.Running => Name,
                _ => $"{Name} : {_state}"
            };
        }
    }
}
