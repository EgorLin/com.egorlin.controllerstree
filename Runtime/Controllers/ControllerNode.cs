using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using EgorLin.ControllersTree.Interfaces;
using EgorLin.ControllersTree.States;
using UnityEngine.Pool;

namespace EgorLin.ControllersTree.Controllers
{
    public abstract class ControllerNode : IDisposable
    {
        private RootController _root;
        private List<IDisposable> _disposables;
        private CancellationTokenSource _lifetimeTokenSource;
        private CancellationTokenRegistration _stopRegistration;
        private CancellationToken _lifetimeToken;
        private ControllerState _state = ControllerState.Created;

        public string Name => GetType().Name;

        protected CancellationToken CancellationToken => _lifetimeToken;

        internal CancellationToken LifetimeToken => _lifetimeToken;
        internal ControllerState State => _state;
        internal bool IsRunning => _state == ControllerState.Running;
        internal RootController Root => _root;

        protected void AddDisposable(IDisposable disposable)
        {
            if (disposable == null)
            {
                throw new ArgumentNullException(nameof(disposable));
            }

            if (_state >= ControllerState.Disposing)
            {
                disposable.Dispose();
                return;
            }

            (_disposables ??= ListPool<IDisposable>.Get()).Add(disposable);
        }

        protected virtual void OnDispose()
        {
        }

        internal virtual void OnStartCore()
        {
        }

        internal virtual void StopChildren(ref List<Exception> exceptions)
        {
        }

        internal virtual void OnStopCore()
        {
        }

        internal virtual void DisposeChildren(ref List<Exception> exceptions)
        {
        }

        internal virtual void OnDisposedCleanup()
        {
        }

        internal void InitializeRoot(RootController root, CancellationToken externalCancellationToken)
        {
            if (_state != ControllerState.Created)
            {
                throw new InvalidOperationException(
                    $"{Name} initialized from non-'Created' state. Current state: {_state}");
            }

            externalCancellationToken.ThrowIfCancellationRequested();

            _lifetimeTokenSource = externalCancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken)
                : new CancellationTokenSource();

            _lifetimeToken = _lifetimeTokenSource.Token;
            _root = root;
            _state = ControllerState.Initialized;
        }

        internal void Initialize(
            RootController root,
            CancellationToken externalCancellationToken,
            CancellationToken parentCancellationToken)
        {
            if (_state != ControllerState.Created)
            {
                throw new InvalidOperationException(
                    $"{Name} initialized from non-'Created' state. Current state: {_state}");
            }

            externalCancellationToken.ThrowIfCancellationRequested();
            parentCancellationToken.ThrowIfCancellationRequested();

            _root = root;

            if (!externalCancellationToken.CanBeCanceled || externalCancellationToken == parentCancellationToken)
            {
                _lifetimeToken = parentCancellationToken;
            }
            else
            {
                _lifetimeTokenSource = parentCancellationToken.CanBeCanceled
                    ? CancellationTokenSource.CreateLinkedTokenSource(
                        externalCancellationToken,
                        parentCancellationToken)
                    : CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken);

                _lifetimeToken = _lifetimeTokenSource.Token;
                _stopRegistration = _lifetimeToken.Register(
                    static state => ((ControllerNode)state).Stop(),
                    this,
                    useSynchronizationContext: false);

                if (_lifetimeToken.IsCancellationRequested)
                {
                    throw new OperationCanceledException(_lifetimeToken);
                }
            }

            _state = ControllerState.Initialized;
        }

        internal void Start()
        {
            if (_state != ControllerState.Initialized)
            {
                throw new InvalidOperationException(
                    $"{Name} controller should be initialized before starting. Current state: {_state}");
            }

            _state = ControllerState.Running;

            if (this is ITickableController tickable)
            {
                _root?.RegisterTickable(tickable);
            }

            OnStartCore();
        }

        internal void Stop()
        {
            if (_state == ControllerState.Created || _state == ControllerState.Initialized)
            {
                _state = ControllerState.Stopped;
                return;
            }

            if (_state != ControllerState.Running)
            {
                return;
            }

            _state = ControllerState.Stopping;
            List<Exception> exceptions = null;

            UnregisterTickableIfNeeded();
            StopChildren(ref exceptions);

            try
            {
                OnStopCore();
            }
            catch (Exception exception)
            {
                AddException(ref exceptions, exception);
            }

            CancelLifetimeTokenSource(ref exceptions);

            if (_state == ControllerState.Stopping)
            {
                _state = ControllerState.Stopped;
            }

            ThrowCollected(exceptions);
        }

        public void Dispose()
        {
            if (_state == ControllerState.Disposing || _state == ControllerState.Disposed)
            {
                return;
            }

            var previousState = _state;
            _state = ControllerState.Disposing;
            List<Exception> exceptions = null;

            if (previousState == ControllerState.Running)
            {
                UnregisterTickableIfNeeded();
                StopChildren(ref exceptions);

                try
                {
                    OnStopCore();
                }
                catch (Exception exception)
                {
                    AddException(ref exceptions, exception);
                }
            }

            CancelLifetimeTokenSource(ref exceptions);
            DisposeChildren(ref exceptions);

            try
            {
                OnDispose();
            }
            catch (Exception exception)
            {
                AddException(ref exceptions, exception);
            }

            DisposeDisposables(ref exceptions);

            try
            {
                _stopRegistration.Dispose();
            }
            catch (Exception exception)
            {
                AddException(ref exceptions, exception);
            }
            finally
            {
                _stopRegistration = default;
            }

            if (_lifetimeTokenSource != null)
            {
                try
                {
                    _lifetimeTokenSource.Dispose();
                }
                catch (Exception exception)
                {
                    AddException(ref exceptions, exception);
                }
                finally
                {
                    _lifetimeTokenSource = null;
                }
            }

            try
            {
                OnDisposedCleanup();
            }
            catch (Exception exception)
            {
                AddException(ref exceptions, exception);
            }

            _root = null;
            _state = ControllerState.Disposed;
            ThrowCollected(exceptions);
        }

        internal void ThrowIfNotRunning()
        {
            if (!IsRunning)
            {
                throw new InvalidOperationException(
                    $"{Name} can't start a child controller from {_state} state.");
            }
        }

        private void UnregisterTickableIfNeeded()
        {
            if (this is ITickableController tickable)
            {
                _root?.UnregisterTickable(tickable);
            }
        }

        private void CancelLifetimeTokenSource(ref List<Exception> exceptions)
        {
            if (_lifetimeTokenSource == null)
            {
                return;
            }

            try
            {
                _lifetimeTokenSource.Cancel();
            }
            catch (Exception exception)
            {
                AddException(ref exceptions, exception);
            }
        }

        private void DisposeDisposables(ref List<Exception> exceptions)
        {
            var disposables = _disposables;
            _disposables = null;

            if (disposables == null)
            {
                return;
            }

            try
            {
                for (var i = disposables.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        disposables[i].Dispose();
                    }
                    catch (Exception exception)
                    {
                        AddException(ref exceptions, exception);
                    }
                }
            }
            finally
            {
                ListPool<IDisposable>.Release(disposables);
            }
        }

        internal static void DisposePreserving(ControllerNode controller, Exception originalException)
        {
            try
            {
                controller.Dispose();
            }
            catch (Exception cleanupException)
            {
                throw new AggregateException(originalException, cleanupException).Flatten();
            }

            ExceptionDispatchInfo.Capture(originalException).Throw();
        }

        internal static void AddException(ref List<Exception> exceptions, Exception exception)
        {
            if (exceptions == null)
            {
                exceptions = new List<Exception>();
            }

            exceptions.Add(exception);
        }

        private static void ThrowCollected(List<Exception> exceptions)
        {
            if (exceptions == null || exceptions.Count == 0)
            {
                return;
            }

            if (exceptions.Count == 1)
            {
                ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
                return;
            }

            throw new AggregateException(exceptions).Flatten();
        }

        public override string ToString()
        {
            return _state == ControllerState.Running
                ? Name
                : $"{Name} : {_state}";
        }
    }
}
