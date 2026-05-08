#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EgorLin.ControllersTree.Interfaces
{
    internal interface IControllerDebugInfo : IEnumerable<IControllerDebugInfo>
    {
        internal string ControllerType { get; }
        internal string StateName { get; }
        internal Color StateColor { get; }
        internal string ScopeName { get; }
        void AddDisposable(IDisposable disposable);
    }
}
#endif
