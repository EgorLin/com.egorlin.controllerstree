using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Controllers;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Tests
{
    public sealed class TestException : Exception
    {
        public TestException(string message)
            : base(message)
        {
        }
    }

    public sealed class TestControllerFactory : IControllerFactory
    {
        public List<ControllerNode> Created { get; } = new List<ControllerNode>();

        public T Create<T>() where T : ControllerNode
        {
            var type = typeof(T);
            ControllerNode node = type.GetConstructor(new[] { typeof(IControllerFactory) }) != null
                ? (ControllerNode)Activator.CreateInstance(type, this)
                : (ControllerNode)Activator.CreateInstance(type);

            Created.Add(node);
            return (T)node;
        }
    }

    public sealed class NullControllerFactory : IControllerFactory
    {
        public T Create<T>() where T : ControllerNode
        {
            return null;
        }
    }

    public interface ITestBaseArg
    {
        int Value { get; }
    }

    public sealed class TestDerivedArg : ITestBaseArg
    {
        public int Value { get; }

        public TestDerivedArg(int value)
        {
            Value = value;
        }
    }

    public sealed class CountingDisposable : IDisposable
    {
        public int DisposeCount;

        public void Dispose()
        {
            DisposeCount++;
        }
    }

    public sealed class OrderedDisposable : IDisposable
    {
        private readonly List<string> _disposeOrder;

        public string Name { get; }
        public int DisposeCount;

        public OrderedDisposable(string name, List<string> disposeOrder)
        {
            Name = name;
            _disposeOrder = disposeOrder;
        }

        public void Dispose()
        {
            DisposeCount++;
            _disposeOrder.Add(Name);
        }
    }

    public sealed class CallbackDisposable : IDisposable
    {
        private readonly Action _onDispose;

        public int DisposeCount;

        public CallbackDisposable(Action onDispose)
        {
            _onDispose = onDispose;
        }

        public void Dispose()
        {
            DisposeCount++;
            _onDispose();
        }
    }

    public sealed class ThrowingDisposable : IDisposable
    {
        public int DisposeCount;

        public void Dispose()
        {
            DisposeCount++;
            throw new InvalidOperationException("dispose failure");
        }
    }

    public class RecordingController : ControllerBase
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;

        public RecordingController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public CancellationToken ExposedToken => CancellationToken;

        protected override void OnStart()
        {
            StartCount++;
        }

        protected override void OnStop()
        {
            StopCount++;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class SimpleChildController : RecordingController
    {
        public SimpleChildController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }
    }

    public sealed class ArgChildController : ControllerBase<int>
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;
        public int SeenArg;

        public ArgChildController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public int CurrentArg => Args;

        protected override void OnStart()
        {
            StartCount++;
            SeenArg = Args;
        }

        protected override void OnStop()
        {
            StopCount++;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class ContravariantArgController : ControllerBase<ITestBaseArg>
    {
        public int SeenValue;

        public ContravariantArgController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            SeenValue = Args.Value;
        }
    }

    public sealed class SimpleHandler : HandlerBase
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;
        public CancellationToken SeenToken;

        protected override void OnStart()
        {
            StartCount++;
            SeenToken = CancellationToken;
        }

        protected override void OnStop()
        {
            StopCount++;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class ArgHandler : HandlerBase<ITestBaseArg>
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;
        public int SeenValue;

        protected override void OnStart()
        {
            StartCount++;
            SeenValue = Args.Value;
        }

        protected override void OnStop()
        {
            StopCount++;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class SyncCommand : CommandBase
    {
        public int ExecuteCount;
        public int DisposeCount;
        public CancellationToken SeenToken;

        protected override UniTask OnExecute(CancellationToken cancellationToken)
        {
            ExecuteCount++;
            SeenToken = cancellationToken;
            return UniTask.CompletedTask;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class ArgCommand : CommandBase<int>
    {
        public int ExecuteCount;
        public int DisposeCount;
        public int SeenArg;

        protected override UniTask OnExecute(CancellationToken cancellationToken)
        {
            ExecuteCount++;
            SeenArg = Args;
            return UniTask.CompletedTask;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class DeferredCommand : CommandBase
    {
        public readonly UniTaskCompletionSource Completion = new UniTaskCompletionSource();
        public int ExecuteCount;
        public int DisposeCount;

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            ExecuteCount++;
            await Completion.Task.AttachExternalCancellation(cancellationToken);
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class FailingCommand : CommandBase
    {
        public int DisposeCount;

        protected override UniTask OnExecute(CancellationToken cancellationToken)
        {
            throw new TestException("execute failure");
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class PendingCommand : CommandBase
    {
        public int DisposeCount;

        protected override UniTask OnExecute(CancellationToken cancellationToken)
        {
            return UniTask.Never(cancellationToken);
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class ResultCommand : CommandWithResultBase<int>
    {
        public int DisposeCount;

        protected override UniTask<int> OnExecute(CancellationToken cancellationToken)
        {
            return UniTask.FromResult(123);
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class ArgResultCommand : CommandWithResultBase<ITestBaseArg, int>
    {
        public int DisposeCount;

        protected override UniTask<int> OnExecute(CancellationToken cancellationToken)
        {
            return UniTask.FromResult(Args.Value * 2);
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class CompositeVoidCommand : CompositeCommandBase
    {
        public int ExecuteCount;
        public int DisposeCount;

        public CompositeVoidCommand(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            ExecuteCount++;
            await Execute<SyncCommand>();
            await Pass(21).Execute<ArgCommand>();
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class CompositeArgResultCommand : CompositeCommandWithResultBase<ITestBaseArg, int>
    {
        public int DisposeCount;

        public CompositeArgResultCommand(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override async UniTask<int> OnExecute(CancellationToken cancellationToken)
        {
            var a = await Execute<ResultCommand, int>();
            var b = await Pass(Args).Execute<ArgResultCommand, int>();
            return a + b;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }
}
