using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Interfaces;
using UnityEngine.Pool;

namespace EgorLin.ControllersTree.Controllers
{
    internal interface IChildContainer
    {
        IControllerFactory Factory { get; }
        void AddChild(ControllerNode child);
        void RemoveChild(ControllerNode child);
    }

    internal static class ControllerChildren
    {
        public static T CreateNode<T>(IControllerFactory factory) where T : ControllerNode
        {
            var node = factory.Create<T>();

            if (node == null)
            {
                throw new InvalidOperationException($"ControllerFactory returned null for {typeof(T).Name}.");
            }

            return node;
        }

        public static void AddChild(ref List<ControllerNode> children, ControllerNode child)
        {
            (children ??= ListPool<ControllerNode>.Get()).Add(child);
        }

        public static void RemoveChild(List<ControllerNode> children, ControllerNode child)
        {
            children?.Remove(child);
        }

        public static void StopChildren(List<ControllerNode> children, ref List<Exception> exceptions)
        {
            if (children == null || children.Count == 0)
            {
                return;
            }

            var snapshot = ListPool<ControllerNode>.Get();

            try
            {
                snapshot.AddRange(children);

                for (var i = snapshot.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        snapshot[i].Stop();
                    }
                    catch (Exception exception)
                    {
                        ControllerNode.AddException(ref exceptions, exception);
                    }
                }
            }
            finally
            {
                ListPool<ControllerNode>.Release(snapshot);
            }
        }

        public static void DisposeChildren(ref List<ControllerNode> children, ref List<Exception> exceptions)
        {
            var list = children;
            children = null;

            if (list == null)
            {
                return;
            }

            try
            {
                for (var i = list.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        list[i].Dispose();
                    }
                    catch (Exception exception)
                    {
                        ControllerNode.AddException(ref exceptions, exception);
                    }
                }
            }
            finally
            {
                ListPool<ControllerNode>.Release(list);
            }
        }

        public static void StartChild(
            ControllerNode owner,
            IChildContainer container,
            ControllerNode child,
            CancellationToken cancellationToken)
        {
            try
            {
                child.Initialize(owner.Root, cancellationToken, owner.LifetimeToken);
                container.AddChild(child);
                child.Start();
            }
            catch (Exception exception)
            {
                container.RemoveChild(child);
                ControllerNode.DisposePreserving(child, exception);
            }
        }

        public static async UniTask ExecuteCore(
            ControllerNode owner,
            IChildContainer container,
            CommandNode command,
            CancellationToken cancellationToken)
        {
            var childAdded = false;

            try
            {
                command.Initialize(owner.Root, cancellationToken, owner.LifetimeToken);
                container.AddChild(command);
                childAdded = true;
                command.Start();
                await command.ExecuteInternal(command.LifetimeToken);
            }
            catch (Exception exception)
            {
                if (childAdded)
                {
                    container.RemoveChild(command);
                    childAdded = false;
                }

                ControllerNode.DisposePreserving(command, exception);
            }
            finally
            {
                if (childAdded)
                {
                    container.RemoveChild(command);
                    command.Dispose();
                }
            }
        }

        public static async UniTask<TResult> ExecuteCore<TResult>(
            ControllerNode owner,
            IChildContainer container,
            ResultCommandNode<TResult> command,
            CancellationToken cancellationToken)
        {
            var childAdded = false;

            try
            {
                command.Initialize(owner.Root, cancellationToken, owner.LifetimeToken);
                container.AddChild(command);
                childAdded = true;
                command.Start();
                return await command.ExecuteInternal(command.LifetimeToken);
            }
            catch (Exception exception)
            {
                if (childAdded)
                {
                    container.RemoveChild(command);
                    childAdded = false;
                }

                ControllerNode.DisposePreserving(command, exception);
                throw;
            }
            finally
            {
                if (childAdded)
                {
                    container.RemoveChild(command);
                    command.Dispose();
                }
            }
        }

        public static async UniTask WaitCore(
            ControllerNode owner,
            IChildContainer container,
            AsyncControllerNode controller,
            CancellationToken cancellationToken)
        {
            var childAdded = false;

            try
            {
                controller.Initialize(owner.Root, cancellationToken, owner.LifetimeToken);
                container.AddChild(controller);
                childAdded = true;
                controller.Start();
                await controller.ExecuteInternal(controller.LifetimeToken);
            }
            catch (Exception exception)
            {
                if (childAdded)
                {
                    container.RemoveChild(controller);
                    childAdded = false;
                }

                ControllerNode.DisposePreserving(controller, exception);
            }
            finally
            {
                if (childAdded)
                {
                    container.RemoveChild(controller);
                    controller.Dispose();
                }
            }
        }

        public static async UniTask<TResult> WaitCore<TResult>(
            ControllerNode owner,
            IChildContainer container,
            ResultControllerNode<TResult> controller,
            CancellationToken cancellationToken)
        {
            var childAdded = false;

            try
            {
                controller.Initialize(owner.Root, cancellationToken, owner.LifetimeToken);
                container.AddChild(controller);
                childAdded = true;
                controller.Start();
                return await controller.ExecuteInternal(controller.LifetimeToken);
            }
            catch (Exception exception)
            {
                if (childAdded)
                {
                    container.RemoveChild(controller);
                    childAdded = false;
                }

                ControllerNode.DisposePreserving(controller, exception);
                throw;
            }
            finally
            {
                if (childAdded)
                {
                    container.RemoveChild(controller);
                    controller.Dispose();
                }
            }
        }
    }
}
