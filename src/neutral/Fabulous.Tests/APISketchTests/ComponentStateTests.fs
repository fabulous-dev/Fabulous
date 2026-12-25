namespace Fabulous.Tests.APISketchTests

open NUnit.Framework
open Fabulous
open Fabulous.Tests.APISketchTests.Platform
open TestUI_Widgets

open type View
open type Context

module ComponentStateTests =

    [<Test>]
    let ``Component renders once on mount when initialising state`` () =
        let mutable renders = 0

        let view =
            Component("state-single-render") {
                let! count = State(0)
                let! name = State("a")
                renders <- renders + 1

                Stack() { Label(name.Current + string count.Current).automationId("label") }
            }

        Run.startView view |> ignore

        Assert.AreEqual(1, renders)

    [<Test>]
    let ``Component state can default to None`` () =
        let tick = new Event<int option>()
        let mutable renders = 0

        let view =
            Component("state-none-default") {
                let! selected = State(None: int option)
                renders <- renders + 1

                // Fail instead of overflowing the stack if rendering recurses
                Assert.That(renders, Is.LessThanOrEqualTo(10), "Component re-rendered recursively")

                Stack().automationId("root") { Label(string selected.Current).automationId("label").onReceive(tick.Publish, fun value -> selected.Set(value)) }
            }

        let tree = Run.startView view
        let label = find<TestLabel> tree "label" :> IText

        tick.Trigger(Some 1)
        Assert.AreEqual("Some(1)", label.Text)
        tick.Trigger None
        Assert.AreEqual("", label.Text)

    [<Test>]
    let ``Component state set to null does not revert to its default`` () =
        let tick = new Event<string>()

        let view =
            Component("state-set-null") {
                let! text = State("default")

                Stack().automationId("root") {
                    Label((if isNull text.Current then "<null>" else text.Current)).automationId("label").onReceive(tick.Publish, fun value -> text.Set(value))
                }
            }

        let tree = Run.startView view
        let label = find<TestLabel> tree "label" :> IText

        tick.Trigger null
        Assert.AreEqual("<null>", label.Text)
