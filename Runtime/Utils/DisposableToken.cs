using System;
using JetBrains.Annotations;

namespace EgorLin.ControllersTree.Utils
{
    /// <summary>
    /// Disposable Token for keeping action to be executed on dispose.
    /// </summary>
    public class DisposableToken : IDisposable
    {
        private readonly Action _disposeAction;

        public DisposableToken([NotNull] Action disposeAction)
        {
            _disposeAction = disposeAction ?? throw new ArgumentNullException(nameof(disposeAction));
        }

        public void Dispose()
        {
            _disposeAction.Invoke();
        }
    }
}
