namespace Fabulous.Tests

open Fabulous
open NUnit.Framework

[<TestFixture>]
type ``Binding tests``() =
    let renderChild (source: ComponentContext) (context: ComponentContext) =
        let body =
            BindingExtensions.Bind(
                ComponentBuilder<unit, unit>("child"),
                Context.Binding(StateValue<int>(source, 0, 0)),
                fun _ ->
                    ComponentBodyBuilder<unit, unit>(fun env tree ctx bindings ->
                        struct (env, tree, ctx, bindings, Unchecked.defaultof<WidgetBuilder<unit, unit>>))
            )

        body.Invoke(Unchecked.defaultof<_>, Unchecked.defaultof<_>, context, 0<binding>)
        |> ignore

    [<Test>]
    member _.``Changing the bound state requests a render of the child once``() =
        let source = new ComponentContext()
        let child = new ComponentContext()
        let mutable renders = 0
        child.RenderNeeded.Add(fun () -> renders <- renders + 1)

        renderChild source child
        renderChild source child
        source.SetValue(0, 1)

        Assert.That(renders, Is.EqualTo(1))

    [<Test>]
    member _.``Changing another state of the source does not render the child``() =
        let source = new ComponentContext()
        let child = new ComponentContext()
        let mutable renders = 0
        child.RenderNeeded.Add(fun () -> renders <- renders + 1)

        renderChild source child
        source.SetValue(1, 1)

        Assert.That(renders, Is.EqualTo(0))

    [<Test>]
    member _.``A disposed child no longer listens to the source``() =
        let source = new ComponentContext()
        let child = new ComponentContext()
        let mutable renders = 0
        child.RenderNeeded.Add(fun () -> renders <- renders + 1)

        renderChild source child
        child.Dispose()
        source.SetValue(0, 1)

        Assert.That(renders, Is.EqualTo(0))
