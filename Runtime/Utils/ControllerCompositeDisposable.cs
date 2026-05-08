using System;
using System.Linq;
using EgorLin.Collections.Unsafe;
using EgorLin.Pools;
using UnityEngine.Pool;

namespace EgorLin.ControllersTree.Utils
{
    /// <summary>
    /// Component of controller that keeps related disposable object that must be disposed together with the running controller.
    /// </summary>
    public struct ControllerCompositeDisposable : IDisposable
    {
        private readonly FastList<IDisposable> _disposables;

        private ControllerCompositeDisposable(FastList<IDisposable> disposables)
        {
            _disposables = disposables;
        }

        public static ControllerCompositeDisposable Create()
        {
            var list = PoolFastList<IDisposable>.Spawn();
            
            return new ControllerCompositeDisposable(list.Value);
        }

        /// <summary>
        /// Adds a disposable object to the internal list of disposables.
        /// </summary>
        /// <param name="disposable">The disposable object to add to the list.</param>
        public void Add(IDisposable disposable)
        {
            _disposables.Add(disposable);
        }

        /// <summary>
        /// Adds a collection of disposable objects to the internal list of disposables.
        /// </summary>
        /// <param name="collection">The collection of disposable objects to add to the list.</param>
        public void AddRange(ReadOnlySpan<IDisposable> collection)
        {
            foreach (var disposable in collection)
            {
                _disposables.Add(disposable);
            }
        }

        public void Dispose()
        {
            using var pooledObject = ListPool<Exception>.Get(out var exceptionList);

            foreach (var disposable in _disposables)
            {
                try
                {
                    disposable.Dispose();
                }
                catch (Exception e)
                {
                    exceptionList.Add(e);
                }
            }

            PoolFastList<IDisposable>.Recycle(_disposables);

            if (exceptionList.Any())
            {
                throw new AggregateException(exceptionList);
            }
        }
    }
}