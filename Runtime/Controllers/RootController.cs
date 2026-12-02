using System;
using System.Collections.Generic;
using System.Threading;
using EgorLin.ControllersTree.Interfaces;
using EgorLin.ControllersTree.States;
using UnityEngine.Pool;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class RootController : ControllerBase
    {
        private CancellationTokenRegistration _externalRegistration;
        private List<ITickableController> _tickables;

        protected RootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public void LaunchTree(CancellationToken cancellationToken = default)
        {
            if (State != ControllerState.Created)
            {
                throw new InvalidOperationException($"{Name} controller tree is already launched.");
            }

            try
            {
                InitializeRoot(this, cancellationToken);

                if (cancellationToken.CanBeCanceled)
                {
                    _externalRegistration = cancellationToken.Register(
                        static state => ((ControllerNode)state).Dispose(),
                        this,
                        useSynchronizationContext: false);

                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw new OperationCanceledException(cancellationToken);
                    }
                }

                Start();
            }
            catch (Exception exception)
            {
                DisposePreserving(this, exception);
            }
        }

        public void TickTree()
        {
            if (!IsRunning || _tickables == null || _tickables.Count == 0)
            {
                return;
            }

            var snapshot = ListPool<ITickableController>.Get();

            try
            {
                snapshot.AddRange(_tickables);

                for (var i = 0; i < snapshot.Count; i++)
                {
                    if (!IsRunning)
                    {
                        break;
                    }

                    var tickable = snapshot[i];

                    if (((ControllerNode)tickable).IsRunning)
                    {
                        tickable.OnTick();
                    }
                }
            }
            finally
            {
                ListPool<ITickableController>.Release(snapshot);
            }
        }

        internal void RegisterTickable(ITickableController tickable)
        {
            (_tickables ??= ListPool<ITickableController>.Get()).Add(tickable);
        }

        internal void UnregisterTickable(ITickableController tickable)
        {
            _tickables?.Remove(tickable);
        }

        internal sealed override void OnDisposedCleanup()
        {
            _externalRegistration.Dispose();
            _externalRegistration = default;

            if (_tickables != null)
            {
                ListPool<ITickableController>.Release(_tickables);
                _tickables = null;
            }
        }
    }
}
