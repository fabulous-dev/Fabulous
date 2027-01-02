namespace Fabulous.Tests

open Fabulous
open Fabulous.StackAllocatedCollections
open Fabulous.StackAllocatedCollections.StackList
open NUnit.Framework
open Fabulous.Tests.APISketchTests
open Fabulous.Tests.APISketchTests.Platform
open TestUI_Attributes
open TestUI_Widgets

open type TestUI_Widgets.View

[<TestFixture>]
module CollectionAttributeTests =
    type Msg = Toggle

    let private stackKey = Widgets.register<TestStack>()

    // Unlike View.Stack, this only has the children collection attribute when there are children to declare
    let private view (texts: string list option) =
        let stack =
            WidgetBuilder<Msg, TestStackMarker>(stackKey, AttributesBundle(StackList.empty(), [||], [||], [||]))

        match texts with
        | None -> stack
        | Some texts ->
            let mutable widgets = MutStackArray1.Empty

            for text in texts do
                widgets <- MutStackArray1.addMut(&widgets, Label<Msg>(text).Compile())

            AttributeCollectionBuilder<Msg, TestStackMarker, TestLabelMarker>(stack, Attributes.Container.Children).Run({ Widgets = widgets })

    [<TestCase(0)>]
    [<TestCase(1)>]
    [<TestCase(3)>]
    let ``Removing a child collection attribute clears the children`` (count: int) =
        let texts = List.init count string

        let program =
            StatefulWidget.mkSimpleView (fun () -> Some texts) (fun Toggle _ -> None) view

        let instance = Run.Instance program
        let stack = box(instance.Start()) :?> IContainer
        Assert.AreEqual(count, stack.Children.Count)

        instance.ProcessMessage(Toggle)

        Assert.AreEqual(0, stack.Children.Count)
