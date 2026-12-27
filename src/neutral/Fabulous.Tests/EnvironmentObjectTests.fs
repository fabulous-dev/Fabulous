namespace Fabulous.Tests

open NUnit.Framework
open Fabulous

type Counter() =
    inherit EnvironmentObject()

[<TestFixture>]
module EnvironmentObjectTests =
    let private logger =
        { Log = ignore<LogLevel * string>
          MinLogLevel = LogLevel.Fatal }

    [<Test>]
    let ``EnvironmentObject binding listens to the replacement object`` () =
        let key = EnvironmentKey<Counter>("counter")
        let envContext = new EnvironmentContext(logger)
        let context = new ComponentContext()
        let first = new Counter()
        let second = new Counter()
        let mutable renderRequests = 0
        context.RenderNeeded.Add(fun () -> renderRequests <- renderRequests + 1)

        let body =
            EnvironmentObjectExtensions.Bind(
                ComponentBuilder<unit, unit>("component"),
                Context.EnvironmentObject(key),
                fun _ ->
                    ComponentBodyBuilder<unit, unit>(fun env tree ctx bindings ->
                        struct (env, tree, ctx, bindings, Unchecked.defaultof<WidgetBuilder<unit, unit>>))
            )

        let render () =
            body.Invoke(envContext, Unchecked.defaultof<ViewTreeContext>, context, 0<binding>)
            |> ignore

        envContext.Set(key, first)
        render()
        envContext.Set(key, second)
        render()
        renderRequests <- 0

        first.NotifyChanged()
        Assert.AreEqual(0, renderRequests, "Still subscribed to the replaced object")

        second.NotifyChanged()
        Assert.AreEqual(1, renderRequests)

        context.Dispose()
        second.NotifyChanged()
        Assert.AreEqual(1, renderRequests, "Subscription outlived the component")
