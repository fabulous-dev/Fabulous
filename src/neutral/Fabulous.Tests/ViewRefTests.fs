namespace Fabulous.Tests

open System
open Fabulous
open Fabulous.Tests.APISketchTests
open Fabulous.Tests.APISketchTests.Platform
open Fabulous.Tests.APISketchTests.TestUI_Widgets
open NUnit.Framework

open type Fabulous.Tests.APISketchTests.TestUI_Widgets.View

[<TestFixture>]
type ``ViewRef tests``() =
    let subscribe (viewRef: ViewRef<obj>) =
        let events = ResizeArray<string>()
        viewRef.Attached.Add(fun _ -> events.Add("attached"))
        viewRef.Detached.Add(fun _ -> events.Add("detached"))
        events

    [<Test>]
    member _.``An unset ViewRef has no value``() =
        let viewRef = ViewRef<obj>()

        Assert.That(viewRef.TryValue.IsNone, Is.True)

        Assert.Throws<Exception>(fun () -> viewRef.Value |> ignore) |> ignore

    [<Test>]
    member _.``Unsetting a never attached ViewRef does not raise Detached``() =
        let viewRef = ViewRef<obj>()
        let events = subscribe viewRef
        viewRef.Unbox.Unset()
        Assert.That(viewRef.TryValue.IsNone, Is.True)
        Assert.That(events, Is.Empty)         

    [<Test>]
    member _.``Setting the same target twice raises Attached once``() =
        let viewRef = ViewRef<obj>()
        let events = subscribe viewRef
        let target = obj()

        viewRef.Unbox.Set(target)
        viewRef.Unbox.Set(target)

        Assert.That(viewRef.Value, Is.SameAs(target))
        Assert.That(events, Is.EqualTo([ "attached" ]))
        GC.KeepAlive(target)

    [<Test>]
    member _.``Setting another target raises Attached again``() =
        let viewRef = ViewRef<obj>()
        let events = subscribe viewRef
        let first = obj()
        let second = obj()

        viewRef.Unbox.Set(first)
        viewRef.Unbox.Set(second)

        Assert.That(viewRef.Value, Is.SameAs(second))
        Assert.That(events, Is.EqualTo([ "attached"; "attached" ]))
        GC.KeepAlive(first)
        GC.KeepAlive(second)

    [<Test>]
    member _.``Unset clears the value and raises Detached once``() =
        let viewRef = ViewRef<obj>()
        let events = subscribe viewRef
        let target = obj()

        viewRef.Unbox.Set(target)
        viewRef.Unbox.Unset()
        viewRef.Unbox.Unset()

        Assert.That(viewRef.TryValue.IsNone, Is.True)
        Assert.That(events, Is.EqualTo([ "attached"; "detached" ]))
        GC.KeepAlive(target)

    [<Test>]
    member _.``The ViewRef attribute attaches the control and detaches it when removed``() =
        let viewRef = ViewRef<obj>()
        let events = subscribe viewRef

        let view useRef =
            Stack() {
                let label = Label<bool>("label").automationId("label")

                if useRef then
                    label.AddScalar(ViewRefAttributes.ViewRef.WithValue(viewRef.Unbox))
                else
                    label
            }

        let program = StatefulWidget.mkSimpleView (fun () -> true) (fun msg _ -> msg) view

        let instance = Run.Instance program
        let tree = instance.Start()
        let label = find<TestLabel> tree "label"

        Assert.That(viewRef.Value, Is.SameAs(label))

        instance.ProcessMessage(false)

        Assert.That(viewRef.TryValue.IsNone, Is.True)
        Assert.That(events, Is.EqualTo([ "attached"; "detached" ]))
