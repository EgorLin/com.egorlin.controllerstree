# Controllers Tree

A lightweight Hierarchical Model-View-Controller (HMVC) framework for Unity.

> Inspired by [PlaytikaOSS/controllers-tree](https://github.com/PlaytikaOSS/controllers-tree) — redesigned for minimal allocations, compile-time node separation, automatic `CancellationToken` propagation, and opt-in ticking.

## Installation

Add the package to `Packages/manifest.json`:

```json
"com.egorlin.controllerstree": "https://github.com/egorlin/com.egorlin.controllerstree.git#2.0.0"
```

**Requirements:** `com.cysharp.unitask` (UniTask) must be installed in the host project.

## Architecture & Node Types

Controllers Tree separates long-lived orchestrators, pure-leaf event handlers, and awaitable commands so each role has an explicit lifecycle and compile-time boundaries:

```mermaid
flowchart TD
    Root["RootController (LaunchTree, TickTree)"]
    Ctrl["ControllerBase (Branch Orchestrator)"]
    AsyncCtrl["AsyncControllerBase / ControllerWithResultBase"]
    Handler["HandlerBase (Pure Leaf Listener)"]
    Cmd["CommandBase / CommandWithResultBase (Pure Leaf)"]
    CompCmd["CompositeCommandBase / CompositeCommandWithResultBase"]

    Root -->|"Run / Pass.Run"| Ctrl
    Root -->|"Handle / Pass.Handle"| Handler
    Root -->|"Execute / Pass.Execute"| Cmd
    Root -->|"Execute / Pass.Execute"| CompCmd
    Root -->|"Wait / Pass.Wait"| AsyncCtrl

    Ctrl -->|"Run / Pass.Run"| Ctrl
    Ctrl -->|"Handle / Pass.Handle"| Handler
    Ctrl -->|"Execute / Pass.Execute"| Cmd
    Ctrl -->|"Execute / Pass.Execute"| CompCmd
    Ctrl -->|"Wait / Pass.Wait"| AsyncCtrl

    AsyncCtrl -->|"Run / Handle / Execute / Wait"| Ctrl
    CompCmd -->|"Execute / Pass.Execute"| Cmd
    CompCmd -->|"Execute / Pass.Execute"| CompCmd
```

**Node lifecycle:** `Create` → `Initialize` → `OnStart` → *(optional `OnTick` / `OnExecute`)* → `OnStop` → `OnDispose`

| Base Type | Role | Constructor | Launched With | Can Launch |
|---|---|---|---|---|
| `RootController` | Tree root; owns root `CancellationToken` & tick list | `(IControllerFactory)` | `LaunchTree()` | `Run`, `Handle`, `Execute`, `Wait` |
| `ControllerBase` / `<TArg>` | Long-lived branch controller | `(IControllerFactory)` | `Run` / `Pass(arg).Run` | `Run`, `Handle`, `Execute`, `Wait` |
| `AsyncControllerBase` / `<TArg>` | Awaitable branch (disposes on `OnExecute` return) | `(IControllerFactory)` | `Wait` / `Pass(arg).Wait` | `Run`, `Handle`, `Execute`, `Wait` |
| `ControllerWithResultBase<TResult>` / `<TArg, TResult>` | Awaitable branch returning `TResult` | `(IControllerFactory)` | `Wait<T, TResult>` / `Pass(arg).Wait<T, TResult>` | `Run`, `Handle`, `Execute`, `Wait` |
| `HandlerBase` / `<TArg>` | Pure-leaf long-lived listener | `()` | `Handle` / `Pass(arg).Handle` | — |
| `CommandBase` / `<TArg>` | Pure-leaf awaitable command | `()` | `Execute` / `Pass(arg).Execute` | — |
| `CommandWithResultBase<TResult>` / `<TArg, TResult>` | Pure-leaf command returning `TResult` | `()` | `Execute<T, TResult>` / `Pass(arg).Execute<T, TResult>` | — |
| `CompositeCommandBase` / `<TArg>` | Command orchestrating sub-commands | `(IControllerFactory)` | `Execute` / `Pass(arg).Execute` | `Execute` |
| `CompositeCommandWithResultBase<TResult>` / `<TArg, TResult>` | Composite command returning `TResult` | `(IControllerFactory)` | `Execute<T, TResult>` / `Pass(arg).Execute<T, TResult>` | `Execute` |
| `ITickableController` | Opt-in per-frame `OnTick()` | — | Automatic while `Running` | — |

### Example Feature Tree

```mermaid
flowchart TD
    Root["AppRootController (RootController)"]
    Init["BootInitCommand (CompositeCommandBase)"]
    InitStorage["InitStorageCommand (CommandBase)"]
    LoadConfig["LoadConfigCommand (CommandWithResultBase)"]
    Gameplay["GameplayController (ControllerBase, ITickableController)"]
    Cheats["CheatsController (ControllerBase)"]
    Ui["UiController (ControllerBase)"]
    GameplayUi["GameplayUiController (ControllerBase)"]
    HealthBar["HealthBarHandler (HandlerBase)"]
    Score["ScoreHandler (HandlerBase)"]
    Dialog["ConfirmDialogController (ControllerWithResultBase)"]
    DialogInput["DialogInputHandler (HandlerBase)"]

    Root -->|"Execute"| Init
    Init -->|"Execute"| InitStorage
    Init -->|"Pass.Execute"| LoadConfig

    Root -->|"Run"| Gameplay
    Gameplay -->|"Run"| Cheats

    Root -->|"Run"| Ui
    Ui -->|"Run"| GameplayUi
    GameplayUi -->|"Pass.Handle"| HealthBar
    GameplayUi -->|"Pass.Handle"| Score
    Ui -->|"Pass.Wait"| Dialog
    Dialog -->|"Pass.Handle"| DialogInput
```

## Usage

### 1. Factory & Root

```csharp
public sealed class ControllerFactory : IControllerFactory
{
    private readonly IObjectResolver _resolver;
    public ControllerFactory(IObjectResolver resolver) => _resolver = resolver;
    public T Create<T>() where T : ControllerNode => _resolver.Resolve<T>();
}

public sealed class AppRootController : RootController
{
    public AppRootController(IControllerFactory factory) : base(factory) { }

    public void Boot() => LaunchTree();
    public void Update() => TickTree();

    protected override void OnStart() => StartAsync().Forget();

    private async UniTaskVoid StartAsync()
    {
        await Execute<BootInitCommand>();
        Run<GameplayController>();
        Run<UiController>();
    }
}
```

### 2. Controllers, Tickables, and Handlers

```csharp
public sealed class GameplayController : ControllerBase, ITickableController
{
    private readonly WorldRunner _world;
    public GameplayController(IControllerFactory factory, WorldRunner world) : base(factory) => _world = world;

    protected override void OnStart() => _world.Initialize();
    public void OnTick() => _world.Tick();
    protected override void OnStop() => _world.Destroy();
}

public sealed class UiController : ControllerBase
{
    private Window _window;
    public UiController(IControllerFactory factory) : base(factory) { }

    protected override void OnStart()
    {
        _window = ShowWindow();
        var screen = Pass(_window.Screen);
        screen.Handle<HealthBarHandler>();
        screen.Handle<ScoreHandler>();
    }

    protected override void OnStop() => _window.Hide();
}

public sealed class HealthBarHandler : HandlerBase<GameplayScreen>
{
    protected override void OnStart() { /* subscribe using Args */ }
    protected override void OnStop() { /* unsubscribe */ }
}
```

### 3. Commands & Awaitable Controllers

```csharp
public sealed class LoadConfigCommand : CommandWithResultBase<string, ConfigData>
{
    protected override UniTask<ConfigData> OnExecute(CancellationToken cancellationToken)
        => LoadAsync(Args, cancellationToken);
}

public sealed class BootInitCommand : CompositeCommandBase
{
    public BootInitCommand(IControllerFactory factory) : base(factory) { }

    protected override async UniTask OnExecute(CancellationToken cancellationToken)
    {
        await Execute<InitStorageCommand>();
        var config = await Pass("default").Execute<LoadConfigCommand, ConfigData>();
    }
}

public sealed class ConfirmDialogController : ControllerWithResultBase<DialogArgs, bool>
{
    public ConfirmDialogController(IControllerFactory factory) : base(factory) { }

    protected override void OnStart() => Pass(Args).Handle<DialogInputHandler>();

    protected override UniTask<bool> OnExecute(CancellationToken cancellationToken)
        => WaitForUserChoiceAsync(cancellationToken);
}
```

## Passing Arguments (`Pass`)

`Pass(arg)` returns a zero-allocation `readonly struct` scope that infers `TArg` from `arg` (supporting contravariance via `IControllerArgs<in TArg>`):

```csharp
Pass(screen).Handle<MyHandler>();
Pass(42).Run<LevelController>();
await Pass(id).Execute<LoadCommand>();
var ok = await Pass(args).Wait<ConfirmDialogController, bool>();
```

## Lifecycle & Cancellation

- **Automatic `CancellationToken` propagation**: `RootController.LaunchTree()` owns a single `CancellationTokenSource` for the tree. Children share the parent's `CancellationToken` with zero per-child CTS allocations unless a distinct cancelable token is passed to `Run` / `Handle` / `Execute` / `Wait`.
- **Safe teardown**: `OnStop()` only runs if `OnStart()` ran. Children stop and dispose bottom-up before the parent's `OnDispose()` and LIFO `AddDisposable(...)` items.
- **Opt-in ticking**: `RootController.TickTree()` ticks only `Running` `ITickableController` instances via a pooled snapshot.

## License

Licensed under the [MIT License](LICENSE.md).
