# Controllers Tree

A small controller tree runtime for Unity.

## Requirements

This package requires `com.cysharp.unitask` (UniTask) to be installed in the project.
It is not listed as a package dependency because UniTask is distributed from a Git URL;
the host project is expected to provide it.

## Usage

- `RootController`: entry point (`LaunchTree()`, `TickTree()`).
- `ControllerBase` / `ControllerBase<TArg>`: long-lived branch controllers (`Run`, `Handle`, `Execute`, `Wait`, `Pass(arg)`).
- `AsyncControllerBase` / `AsyncControllerBase<TArg>` and `ControllerWithResultBase<TResult>` / `ControllerWithResultBase<TArg, TResult>`: awaitable branch controllers (`Wait`, `Pass(arg).Wait`).
- `HandlerBase` / `HandlerBase<TArg>`: pure-leaf long-lived event handlers (`Handle`, `Pass(arg).Handle`).
- `CommandBase` / `CommandBase<TArg>` and `CommandWithResultBase<TResult>` / `CommandWithResultBase<TArg, TResult>`: pure-leaf awaitable commands (`Execute`, `Pass(arg).Execute`).
- `CompositeCommandBase` / `CompositeCommandBase<TArg>` and `CompositeCommandWithResultBase<TResult>` / `CompositeCommandWithResultBase<TArg, TResult>`: awaitable commands that orchestrate sub-commands (`Execute`, `Pass(arg).Execute`).
- `ITickableController`: opt-in per-frame `OnTick()` driven by `RootController.TickTree()`.
