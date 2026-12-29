namespace Fabulous

open System
open System.ComponentModel
open System.Runtime.CompilerServices

type BindingRequest<'T> = delegate of unit -> StateValue<'T>

[<Struct>]
type BindingValue<'T> =
    [<EditorBrowsable(EditorBrowsableState.Never)>]
    val public SourceContext: ComponentContext

    [<EditorBrowsable(EditorBrowsableState.Never)>]
    val public SourceKey: int

    new(stateValue: StateValue<'T>) =
        { SourceContext = stateValue.Context
          SourceKey = stateValue.Key }

    member this.Current = this.SourceContext.TryGetValue<'T>(this.SourceKey).Value

    member inline this.Set(value: 'T) =
        this.SourceContext.SetValue(this.SourceKey, value)

[<AutoOpen>]
module BindingBuilders =
    type Context with

        static member inline Binding(value: StateValue<'T>) = BindingRequest<'T>(fun () -> value)

[<Extension>]
type BindingExtensions =
    [<Extension>]
    static member inline Bind
        (
            _: ComponentBuilder<'parentMsg, 'marker>,
            [<InlineIfLambda>] fn: BindingRequest<'T>,
            [<InlineIfLambda>] continuation: BindingValue<'T> -> ComponentBodyBuilder<'msg, 'marker>
        ) =
        ComponentBodyBuilder<'msg, 'marker>(fun envContext treeContext context bindings ->
            let key = int bindings
            let stateValue = fn.Invoke()

            // The source component doesn't re-render its children, so this component must listen for changes itself.
            // The subscription is disposed along with the context.
            context.LinkDisposable(
                $"binding:{key}",
                fun () ->
                    let sourceKey = stateValue.Key

                    stateValue.Context.ValueChanged.Subscribe(fun changedKey ->
                        if changedKey = sourceKey then
                            context.NeedsRender())
            )
            |> ignore

            let bindingValue = BindingValue<'T>(stateValue)

            (continuation bindingValue).Invoke(envContext, treeContext, context, bindings + 1<binding>))
