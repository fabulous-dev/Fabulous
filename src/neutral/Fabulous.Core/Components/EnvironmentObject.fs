namespace Fabulous

open System
open System.ComponentModel
open System.Runtime.CompilerServices

type EnvironmentObjectRequest<'T> = delegate of unit -> EnvironmentKey<'T>

[<AbstractClass>]
type EnvironmentObject() =
    let changed = Event<unit>()
    member this.Changed = changed.Publish
    member this.NotifyChanged() = changed.Trigger()
    abstract member Dispose: unit -> unit
    default this.Dispose() = ()

    interface IDisposable with
        member this.Dispose() = this.Dispose()

/// Tracks the change subscription of a component to an EnvironmentObject.
[<Sealed; EditorBrowsable(EditorBrowsableState.Never)>]
type EnvironmentObjectSubscription(context: ComponentContext) =
    let mutable current: (struct (obj * IDisposable)) voption = ValueNone

    member private this.Unsubscribe() =
        match current with
        | ValueSome(struct (_, subscription)) ->
            current <- ValueNone
            subscription.Dispose()
        | ValueNone -> ()

    member this.SubscribeTo(value: EnvironmentObject) =
        let isCurrent =
            match current with
            | ValueSome(struct (source, _)) -> obj.ReferenceEquals(source, value)
            | ValueNone -> false

        if not isCurrent then
            this.Unsubscribe()

            // F# rules out null here, but C# callers and Unchecked.defaultof do not
            if not(obj.ReferenceEquals(value, null)) then
                let subscription = value.Changed.Subscribe(fun () -> context.NeedsRender())
                current <- ValueSome(struct (box value, subscription))

    interface IDisposable with
        member this.Dispose() = this.Unsubscribe()

[<AutoOpen>]
module EnvironmentObjectBuilders =
    type Context with
        static member inline EnvironmentObject<'T when 'T :> EnvironmentObject>(key: EnvironmentKey<'T>) = EnvironmentObjectRequest(fun () -> key)

[<Extension>]
type EnvironmentObjectExtensions =
    [<Extension>]
    static member inline Bind<'parentMsg, 'marker, 'msg, 'T when 'parentMsg: equality and 'msg: equality and 'T :> EnvironmentObject>
        (
            _: ComponentBuilder<'parentMsg, 'marker>,
            [<InlineIfLambda>] value: EnvironmentObjectRequest<'T>,
            [<InlineIfLambda>] continuation: 'T -> ComponentBodyBuilder<'msg, 'marker>
        ) =
        ComponentBodyBuilder<'msg, 'marker>(fun envContext treeContext context bindings ->
            let envKey = value.Invoke()
            let (EnvironmentAttributeKey key) = envKey.Key

            // Listen to changes in the environment
            context.LinkDisposable(
                $"env_{key}",
                fun () ->
                    envContext.ValueChanged.Subscribe(fun args ->
                        if args.Key = envKey.Key then
                            context.NeedsRender())
            )
            |> ignore

            let state = envContext.Get(envKey)

            // Listen to changes in the object
            context.LinkDisposable($"envobj_{key}", fun () -> new EnvironmentObjectSubscription(context)).SubscribeTo(state)

            (continuation state).Invoke(envContext, treeContext, context, bindings))
