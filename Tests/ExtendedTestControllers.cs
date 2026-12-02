using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Controllers;
using EgorLin.ControllersTree.Interfaces;

namespace EgorLin.ControllersTree.Tests
{
    public sealed class EmptyRootController : RootController
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;

        public EmptyRootController(IControllerFactory controllerFactory)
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

    public sealed class RunChildRootController : RootController
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;

        public RunChildRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public CancellationToken ExposedToken => CancellationToken;

        protected override void OnStart()
        {
            StartCount++;
            Run<SimpleChildController>();
            Handle<SimpleHandler>();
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

    public sealed class RunArgRootController : RootController
    {
        public RunArgRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            var arg = new TestDerivedArg(42);
            Pass(42).Run<ArgChildController>();
            Pass(arg).Run<ContravariantArgController>();
            Pass(arg).Handle<ArgHandler>();
        }
    }

    public sealed class ThrowingOnStartController : RecordingController
    {
        public ThrowingOnStartController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            StartCount++;
            throw new TestException("start failure");
        }
    }

    public sealed class ThrowingOnStartAndDisposeController : ControllerBase
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;

        public ThrowingOnStartAndDisposeController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            StartCount++;
            throw new TestException("start failure");
        }

        protected override void OnStop()
        {
            StopCount++;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            throw new TestException("dispose failure");
        }
    }

    public sealed class ThrowingOnStopController : ControllerBase
    {
        public int StopCount;
        public int DisposeCount;

        public ThrowingOnStopController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStop()
        {
            StopCount++;
            throw new TestException("stop failure");
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class RunThrowingChildRootController : RootController
    {
        public RunThrowingChildRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            Run<ThrowingOnStartController>();
        }
    }

    public sealed class RunThrowingBothRootController : RootController
    {
        public RunThrowingBothRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            Run<ThrowingOnStartAndDisposeController>();
        }
    }

    public sealed class OrderLogController : ControllerBase
    {
        public List<string> Log { get; } = new List<string>();

        public OrderLogController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            Log.Add("start");
        }

        protected override void OnStop()
        {
            Log.Add("stop");
        }

        protected override void OnDispose()
        {
            Log.Add("dispose");
            base.OnDispose();
        }
    }

    public sealed class RunChildHostController : RootController
    {
        public int StartCount;
        public int StopCount;

        public RunChildHostController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public void TryRunSimpleChild()
        {
            Run<SimpleChildController>();
        }

        public void TryRunWithExternalToken(CancellationToken token)
        {
            Run<SimpleChildController>(token);
        }

        protected override void OnStart()
        {
            StartCount++;
        }

        protected override void OnStop()
        {
            StopCount++;
        }
    }

    public sealed class ExecuteHostController : RootController
    {
        public ExecuteHostController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public UniTask ExecuteDirect<T>(CancellationToken cancellationToken = default)
            where T : CommandBase
        {
            return Execute<T>(cancellationToken);
        }

        public UniTask ExecuteArgDirect<T, TArg>(TArg arg, CancellationToken cancellationToken = default)
            where T : CommandNode, IControllerArgs<TArg>
        {
            return Pass(arg).Execute<T>(cancellationToken);
        }

        public UniTask<TResult> ExecuteResultDirect<T, TResult>(CancellationToken cancellationToken = default)
            where T : CommandWithResultBase<TResult>
        {
            return Execute<T, TResult>(cancellationToken);
        }

        public UniTask<TResult> ExecuteArgResultDirect<T, TArg, TResult>(
            TArg arg,
            CancellationToken cancellationToken = default)
            where T : ResultCommandNode<TResult>, IControllerArgs<TArg>
        {
            return Pass(arg).Execute<T, TResult>(cancellationToken);
        }

        public UniTask WaitDirect<T>(CancellationToken cancellationToken = default)
            where T : AsyncControllerBase
        {
            return Wait<T>(cancellationToken);
        }

        public UniTask WaitArgDirect<T, TArg>(TArg arg, CancellationToken cancellationToken = default)
            where T : AsyncControllerNode, IControllerArgs<TArg>
        {
            return Pass(arg).Wait<T>(cancellationToken);
        }

        public UniTask<TResult> WaitResultDirect<T, TResult>(CancellationToken cancellationToken = default)
            where T : ControllerWithResultBase<TResult>
        {
            return Wait<T, TResult>(cancellationToken);
        }

        public UniTask<TResult> WaitArgResultDirect<T, TArg, TResult>(
            TArg arg,
            CancellationToken cancellationToken = default)
            where T : ResultControllerNode<TResult>, IControllerArgs<TArg>
        {
            return Pass(arg).Wait<T, TResult>(cancellationToken);
        }
    }

    public sealed class TreeRootController : RootController
    {
        public readonly List<string> Events = new List<string>();
        public CountingDisposable Disposable { get; } = new CountingDisposable();

        public TreeRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
            AddDisposable(Disposable);
        }

        protected override void OnStart()
        {
            Events.Add("root:start");
            Run<TreeBranchController>();
            Run<TreeBranchController>();
        }

        protected override void OnStop()
        {
            Events.Add("root:stop");
        }

        protected override void OnDispose()
        {
            Events.Add("root:dispose");
            base.OnDispose();
        }
    }

    public sealed class TreeBranchController : RecordingController
    {
        public CountingDisposable Disposable { get; } = new CountingDisposable();

        public TreeBranchController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
            AddDisposable(Disposable);
        }

        protected override void OnStart()
        {
            base.OnStart();
            Run<TreeLeafController>();
            Handle<SimpleHandler>();
        }
    }

    public sealed class TreeLeafController : RecordingController
    {
        public CountingDisposable Disposable { get; } = new CountingDisposable();

        public TreeLeafController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
            AddDisposable(Disposable);
        }
    }

    public sealed class OrderedDisposablesController : ControllerBase
    {
        public List<string> DisposeOrder { get; } = new List<string>();
        public List<OrderedDisposable> Disposables { get; } = new List<OrderedDisposable>();

        public OrderedDisposablesController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
            AddOrderedDisposable("first");
            AddOrderedDisposable("second");
            AddOrderedDisposable("third");
        }

        public CountingDisposable AddAfterDispose()
        {
            var disposable = new CountingDisposable();
            AddDisposable(disposable);
            return disposable;
        }

        private void AddOrderedDisposable(string name)
        {
            var disposable = new OrderedDisposable(name, DisposeOrder);
            Disposables.Add(disposable);
            AddDisposable(disposable);
        }
    }

    public sealed class ThrowingOnStopAndDisposableController : ControllerBase
    {
        public int StopCount;
        public int DisposeCount;
        public ThrowingDisposable Disposable { get; } = new ThrowingDisposable();

        public ThrowingOnStopAndDisposableController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
            AddDisposable(Disposable);
        }

        protected override void OnStop()
        {
            StopCount++;
            throw new TestException("stop failure");
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class ThrowingOnStartWithDisposableRootController : RootController
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;
        public ThrowingDisposable Disposable { get; } = new ThrowingDisposable();

        public ThrowingOnStartWithDisposableRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
            AddDisposable(Disposable);
        }

        protected override void OnStart()
        {
            StartCount++;
            throw new TestException("start failure");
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

    public sealed class ReentrantStopController : RootController
    {
        public int StopCount;
        public int DisposeCount;
        public bool SpawnDuringStopThrew;

        public ReentrantStopController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStop()
        {
            StopCount++;
            Stop();

            try
            {
                Run<SimpleChildController>();
            }
            catch (InvalidOperationException)
            {
                SpawnDuringStopThrew = true;
            }
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class DisposeInOnStopRootController : RootController
    {
        public int StopCount;
        public int DisposeCount;

        public DisposeInOnStopRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStop()
        {
            StopCount++;
            Dispose();
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class SampleAsyncController : AsyncControllerBase
    {
        public readonly UniTaskCompletionSource Gate = new UniTaskCompletionSource();
        public int StartCount;
        public int ExecuteCount;
        public int StopCount;
        public int DisposeCount;

        public SampleAsyncController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            StartCount++;
            Run<SimpleChildController>();
            Handle<SimpleHandler>();
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            ExecuteCount++;
            await Gate.Task.AttachExternalCancellation(cancellationToken);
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

    public sealed class SampleArgAsyncController : AsyncControllerBase<ITestBaseArg>
    {
        public int SeenValue;
        public int DisposeCount;

        public SampleArgAsyncController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override async UniTask OnExecute(CancellationToken cancellationToken)
        {
            SeenValue = Args.Value;
            await Execute<SyncCommand>();
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class SampleResultController : ControllerWithResultBase<int>
    {
        public int StartCount;
        public int StopCount;
        public int DisposeCount;

        public SampleResultController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            StartCount++;
            Run<SimpleChildController>();
        }

        protected override async UniTask<int> OnExecute(CancellationToken cancellationToken)
        {
            var value = await Execute<ResultCommand, int>();
            return value + 10;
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

    public sealed class SampleArgResultController : ControllerWithResultBase<ITestBaseArg, int>
    {
        public int DisposeCount;

        public SampleArgResultController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        protected override void OnStart()
        {
            Pass(Args).Handle<ArgHandler>();
        }

        protected override async UniTask<int> OnExecute(CancellationToken cancellationToken)
        {
            var value = await Pass(Args).Execute<ArgResultCommand, int>();
            return value + 5;
        }

        protected override void OnDispose()
        {
            DisposeCount++;
            base.OnDispose();
        }
    }

    public sealed class TickableController : ControllerBase, ITickableController
    {
        public int TickCount;
        public int StopCount;

        public TickableController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public void OnTick()
        {
            TickCount++;
        }

        protected override void OnStop()
        {
            StopCount++;
        }
    }

    public sealed class TickableHandler : HandlerBase, ITickableController
    {
        public int TickCount;

        public void OnTick()
        {
            TickCount++;
        }
    }

    public sealed class SpawningOnTickController : ControllerBase, ITickableController
    {
        public int TickCount;
        private bool _spawned;

        public SpawningOnTickController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public void OnTick()
        {
            TickCount++;

            if (!_spawned)
            {
                _spawned = true;
                Run<TickableController>();
                Handle<TickableHandler>();
            }
        }
    }

    public sealed class TickRootController : RootController
    {
        public TickRootController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public void SpawnTickableController()
        {
            Run<TickableController>();
        }

        public void SpawnTickableHandler()
        {
            Handle<TickableHandler>();
        }

        public void SpawnSpawningOnTick()
        {
            Run<SpawningOnTickController>();
        }

        public void SpawnCancelSiblingOnTick()
        {
            Run<CancelSiblingOnTickController>();
        }
    }

    public sealed class CancelSiblingOnTickController : ControllerBase, ITickableController
    {
        public CancellationTokenSource SiblingCts;

        public CancelSiblingOnTickController(IControllerFactory controllerFactory)
            : base(controllerFactory)
        {
        }

        public void OnTick()
        {
            SiblingCts?.Cancel();
        }
    }
}
