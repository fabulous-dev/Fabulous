namespace Fabulous.Tests

open System
open NUnit.Framework
open Fabulous

type Counter() =
    inherit EnvironmentObject()

[<TestFixture>]
module EnvironmentObjectTests =
    let private logger =
        { Log = ignore<LogLevel * string>
          MinLogLevel = LogLevel.Fatal }

    let private createRender<'T when 'T :> EnvironmentObject> (key: EnvironmentKey<'T>) envContext context =
        let body =
            EnvironmentObjectExtensions.Bind(
                ComponentBuilder<unit, unit>("component"),
                Context.EnvironmentObject(key),
                fun _ ->
                    ComponentBodyBuilder<unit, unit>(fun env tree ctx bindings ->
                        struct (env, tree, ctx, bindings, Unchecked.defaultof<WidgetBuilder<unit, unit>>))
            )

        fun () ->
            body.Invoke(envContext, Unchecked.defaultof<ViewTreeContext>, context, 0<binding>)
            |> ignore

    [<Test>]
    let ``EnvironmentObject binding listens to the replacement object`` () =
        let key = EnvironmentKey<Counter>("counter")
        let envContext = new EnvironmentContext(logger)
        let context = new ComponentContext()
        let first = new Counter()
        let second = new Counter()
        let mutable renderRequests = 0
        context.RenderNeeded.Add(fun () -> renderRequests <- renderRequests + 1)

        let render = createRender key envContext context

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

    [<Test>]
    let ``EnvironmentObject subscription tolerates null and disposal`` () =
        let context = new ComponentContext()
        let counter = new Counter()
        let subscription = new EnvironmentObjectSubscription(context)
        let mutable renderRequests = 0
        context.RenderNeeded.Add(fun () -> renderRequests <- renderRequests + 1)

        let notificationsAfterSubscribingTo (value: Counter) =
            subscription.SubscribeTo(value)
            renderRequests <- 0
            counter.NotifyChanged()
            renderRequests

        // Null is reachable from C# or Unchecked.defaultof
        let nothing = Unchecked.defaultof<Counter>

        Assert.AreEqual(0, notificationsAfterSubscribingTo nothing)
        Assert.AreEqual(1, notificationsAfterSubscribingTo counter)
        Assert.AreEqual(0, notificationsAfterSubscribingTo nothing)
        Assert.AreEqual(1, notificationsAfterSubscribingTo counter)

        (subscription :> IDisposable).Dispose()
        (subscription :> IDisposable).Dispose()
        renderRequests <- 0
        counter.NotifyChanged()
        Assert.AreEqual(0, renderRequests)
