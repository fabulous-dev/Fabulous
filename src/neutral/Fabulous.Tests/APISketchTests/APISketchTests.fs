namespace Fabulous.Tests.APISketchTests

open Fabulous.StackAllocatedCollections
open Fabulous.Tests.APISketchTests.Platform
open NUnit.Framework

open TestUI_Widgets
open Fabulous

open type View

[<AutoOpen>]
module Helpers =
    //System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName

    let rec findOptional (root: TestViewElement) (id: string) : TestViewElement option =
        if root.AutomationId = id then
            Some root
        else
            match root with
            | :? TestStack as stack ->
                let children = (stack :> IContainer).Children

                children
                |> Array.ofSeq
                |> Array.fold (fun res child -> res |> Option.orElse(findOptional child id)) None

            | _ -> None

    let find<'a when 'a :> TestViewElement> (root: TestViewElement) (id: string) : 'a =
        findOptional root id |> Option.defaultWith(fun () -> failwith "not found") :?> 'a


module SimpleLabelTests =
    type Msg =
        | SetText of string
        | SetColor of string

    type Model = { text: string; color: string }

    let update msg model =
        match msg with
        | SetText text -> { model with text = text }
        | SetColor color -> { model with color = color }

    let view model =
        Label(model.text).textColor(model.color).automationId("label")

    let init () = { text = "hi"; color = "red" }

    [<Test>]
    let SketchAPI () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program

        let el = instance.Start()

        let label = find<TestLabel> el "label" :> IText

        Assert.AreEqual(label.Text, "hi")
        instance.ProcessMessage(SetText "yo")
        Assert.AreEqual(label.Text, "yo")

        Assert.AreEqual(label.TextColor, "red")
        instance.ProcessMessage(SetColor "blue")
        Assert.AreEqual(label.TextColor, "blue")


module ButtonTests =
    type Msg = | Increment

    type Model = { count: int }

    let update msg model =
        match msg with
        | Increment -> { count = model.count + 1 }


    let view model =
        Button(model.count.ToString(), Increment).automationId("btn")

    let init () = { count = 0 }

    [<Test>]
    let SketchAPI () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        let tree = instance.Start()

        let btn = find<TestButton> tree "btn"
        let btnText = btn :> IText

        Assert.AreEqual(btnText.Text, "0")
        btn.Press()
        Assert.AreEqual(btnText.Text, "1")


module SimpleStackTests =
    type Msg =
        | Delete of id: int
        | AddNew of id: int * text: string
        | ChangeText of id: int * text: string

    type Model = (int * string) list

    let update msg model =
        match msg with
        | Delete id -> model |> List.filter(fun (id_, _) -> id_ <> id)
        | AddNew(id, text) -> (id, text) :: model
        | ChangeText(id, text) ->
            model
            |> List.map(fun (id_, text_) -> if id = id_ then (id, text) else (id_, text_))

    let view model =
        Stack().automationId("stack") { yield! model |> List.map(fun (id, text) -> Label(text).automationId(id.ToString())) }



    let init () = []

    [<Test>]
    let Test () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program

        let tree = instance.Start()

        let stack = find<TestStack> tree "stack" :> IContainer

        Assert.AreEqual(stack.Children.Count, 0)

        // add first
        instance.ProcessMessage(AddNew(1, "yo"))
        Assert.AreEqual(1, stack.Children.Count)

        let label = stack.Children[0] :?> TestLabel :> IText

        Assert.AreEqual(label.Text, "yo")

        // add second in front
        instance.ProcessMessage(AddNew(2, "yo2"))
        Assert.AreEqual(2, stack.Children.Count)

        let label = stack.Children[0] :?> TestLabel :> IText

        Assert.AreEqual(label.Text, "yo2")

        // modify the initial one
        instance.ProcessMessage(ChangeText(1, "just 1"))

        let label = stack.Children[1] :?> TestLabel :> IText

        Assert.AreEqual(label.Text, "just 1")

        // delete the one in front
        instance.ProcessMessage(Delete 2)
        Assert.AreEqual(stack.Children.Count, 1)

        let label = stack.Children[0] :?> TestLabel :> IText

        Assert.AreEqual(label.Text, "just 1")



module ComputationExpressionTest =
    type Msg = | Inc

    type Model = int

    let update msg model =
        match msg with
        | Inc -> model + 1

    [<Test>]
    let JustValue () =
        let view _ =
            // requires implemented "Yield"
            Stack() { Button("inc", Inc).automationId("inc") }

        let instance = StatefulWidget.mkSimpleView (fun () -> 0) update view |> Run.Instance

        let tree = instance.Start()

        let btn = find<TestButton> tree "inc" :> IText

        Assert.AreEqual(btn.Text, "inc")


    [<Test>]
    let Condition () =
        let view model =
            // requires implemented "Zero"
            Stack().automationId("stack") {
                if (model % 2 = 0) then
                    Label("label").automationId("label")
                else
                    Button("btn", Inc).automationId("btn")
            }



        let instance = StatefulWidget.mkSimpleView (fun () -> 0) update view |> Run.Instance

        let tree = instance.Start()

        let stack = find<TestStack> tree "stack" :> IContainer

        Assert.AreEqual(1, stack.Children.Count)

        // we start with zero, thus label should be present
        let label = find<TestLabel> tree "label" :> IText

        Assert.AreEqual(label.Text, "label")

        instance.ProcessMessage(Inc)

        // still one child
        Assert.AreEqual(1, stack.Children.Count)

        // but now Button should be present
        let btn = find<TestButton> tree "btn" :> IText

        Assert.AreEqual(btn.Text, "btn")

    [<Test>]
    let YieldCollection () =

        let count = 4

        let view model =
            Stack() {
                // requires implemented "YieldFrom"
                yield!
                    [ for i in 0..model -> i.ToString() ]
                    |> List.map(fun i -> Label(i).automationId(i))
            }

        let instance =
            StatefulWidget.mkSimpleView (fun () -> count) update view |> Run.Instance

        let tree = instance.Start()

        for i in 0..count do
            let label = find<TestLabel> tree (i.ToString()) :> IText

            Assert.AreEqual(label.Text, i.ToString())


    [<Test>]
    let ForExpression () =

        let count = 4

        let view model =
            Stack() {
                // requires implemented "For"
                for i in 0..model -> Label(i.ToString()).automationId(i.ToString())
            }

        let instance =
            StatefulWidget.mkSimpleView (fun () -> count) update view |> Run.Instance

        let tree = instance.Start()

        for i in 0..count do
            let label = find<TestLabel> tree (i.ToString()) :> IText

            Assert.AreEqual(label.Text, i.ToString())

module MapViewTests =
    type ParentMsg = Add of int

    type ChildMsg =
        | AddOne
        | RemoveTwo

    type Model = int

    let update msg model =
        match msg with
        | Add value -> model + value

    let mapMsg childMsg =
        match childMsg with
        | AddOne -> Add 1
        | RemoveTwo -> Add -2

    let view model =
        Stack() {
            View.map mapMsg (Button("+1", AddOne).automationId("add").textColor("red"))

            Label(model.ToString()).automationId("label").textColor("blue")

            View.map mapMsg (Button("-2", RemoveTwo).automationId("remove"))
        }


    let init () = 0

    [<Test>]
    let SketchAPI () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        let tree = instance.Start()

        let addBtn = find<TestButton> tree "add"

        let removeBtn = find<TestButton> tree "remove"

        let label = find<TestLabel> tree "label" :> IText

        Assert.AreEqual("0", label.Text)

        addBtn.Press()
        Assert.AreEqual("1", label.Text)

        removeBtn.Press()
        Assert.AreEqual("-1", label.Text)

module MultipleMapViewTests =
    type ParentMsg = Add of int

    type ChildMsg =
        | AddOne
        | RemoveTwo
        | Subtract of int

    type ChildChildMsg = | RemoveFour

    type Model = int

    let update msg model =
        match msg with
        | Add value -> model + value

    let mapChildMsg childMsg =
        match childMsg with
        | AddOne -> Add 1
        | RemoveTwo -> Add -2
        | Subtract n -> Add(-1 * n)

    let mapChildChildMsg childChildMsg =
        match childChildMsg with
        | RemoveFour -> Subtract 4

    let view model =
        Stack() {
            View.map mapChildMsg (Button("+1", AddOne).automationId("add").textColor("red"))

            Label(model.ToString()).automationId("label").textColor("blue")

            View.map mapChildMsg (Button("-2", RemoveTwo).automationId("remove"))
            View.map mapChildMsg (View.map mapChildChildMsg (Button("-4", RemoveFour).automationId("remove4")))
        }


    let init () = 0

    [<Test>]
    let SketchAPI () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        let tree = instance.Start()

        let addBtn = find<TestButton> tree "add"

        let removeBtn = find<TestButton> tree "remove"

        let remove4Btn = find<TestButton> tree "remove4"

        let label = find<TestLabel> tree "label" :> IText

        Assert.AreEqual("0", label.Text)

        addBtn.Press()
        Assert.AreEqual("1", label.Text)

        removeBtn.Press()
        Assert.AreEqual("-1", label.Text)

        remove4Btn.Press()
        Assert.AreEqual("-5", label.Text)

module MemoTests =
    module BasicCase =
        type Model =
            { notMemoized: string
              memoTrigger: int }

        type Msg =
            | SetNotMemoPart of string
            | SetMemoPart of int

        let update msg model =
            match msg with
            | SetMemoPart i -> { model with memoTrigger = i }
            | SetNotMemoPart s -> { model with notMemoized = s }

        let mutable renderCount = 0

        let view model =
            Stack() {
                Label<Msg>(model.notMemoized).automationId("not_memo")

                View.lazy'
                    (fun i ->
                        renderCount <- renderCount + 1
                        Label(string i).automationId("memo"))
                    model.memoTrigger
            }

        [<Test>]
        let Test () =

            let init () =
                { notMemoized = "initial"
                  memoTrigger = 0 }

            let program = StatefulWidget.mkSimpleView init update view

            let instance = Run.Instance program
            let tree = instance.Start()

            // executed just once to construct the tree
            Assert.AreEqual(1, renderCount)

            let notMemoLabel = find<TestLabel> tree "not_memo" :> IText

            let memoLabel = find<TestLabel> tree "memo" :> IText

            Assert.AreEqual("0", memoLabel.Text)

            instance.ProcessMessage(SetNotMemoPart "hey")
            Assert.AreEqual("hey", notMemoLabel.Text)

            // hasn't been rerendered
            Assert.AreEqual(1, renderCount)

            instance.ProcessMessage(SetMemoPart 99)

            // rerendered because of memo key changed
            Assert.AreEqual(2, renderCount)
            Assert.AreEqual("99", memoLabel.Text)

    module MemoizedWidgetTypeChange =
        type Model =
            | Btn
            | Lbl

        type Msg = Change

        let update msg model =
            match msg with
            | Change ->
                match model with
                | Btn -> Lbl
                | Lbl -> Btn

        let view model =
            Stack().automationId("stack") {
                match model with
                | Btn -> View.lazy' (fun i -> Button(string i, Change).automationId("btn")) model
                | Lbl -> View.lazy' (fun i -> Label(string i).automationId("label")) model
            }


        [<Test>]
        let Test () =

            let init () = Btn

            let program = StatefulWidget.mkSimpleView init update view

            let instance = Run.Instance program
            let tree = instance.Start()

            let stack = find<TestStack> tree "stack" :> IContainer

            Assert.AreEqual(1, stack.Children.Count)


            let btn = find<TestButton> tree "btn"
            btn.Press()

            // still one child
            Assert.AreEqual(1, stack.Children.Count)

            // but it is label now
            let label = find<TestLabel> tree "label" :> IText

            Assert.AreEqual(string Lbl, label.Text)

    module ViewNodeInstanceCanBeReused =
        type Model =
            | Label1
            | Label2

        type Msg = Change

        let update msg model =
            match msg with
            | Change ->
                match model with
                | Label1 -> Label2
                | Label2 -> Label1

        let view model =
            Stack() {
                match model with
                | Label1 -> View.lazy' (fun _ -> Label("one").record(true).textColor("blue").automationId("label")) model
                | Label2 -> View.lazy' (fun _ -> Label("two").record(true).textColor("blue").automationId("label")) (string model)
            }

        [<Test>]
        let Test () =

            let init () = Label1

            let program = StatefulWidget.mkSimpleView init update view

            let instance = Run.Instance program
            let tree = instance.Start()

            let label = find<TestLabel> tree "label"
            Assert.AreEqual([ TextSet "one"; ColorSet "blue" ], label.changeList)

            instance.ProcessMessage(Change)

            let labelAgain = find<TestLabel> tree "label"

            // same instance
            Assert.AreSame(label, labelAgain)

            // just changes text but kept the same color
            Assert.AreEqual([ TextSet "one"; ColorSet "blue"; TextSet "two" ], label.changeList)



module SmallScalars =
    type Msg = Inc of uint64

    type Model = { value: uint64 }

    let update msg model =
        match msg with
        | Inc value -> { value = model.value + value }

    let view model =
        InlineNumericBag(model.value, model.value + 1UL, float(model.value + 2UL)).automationId("numbers")

    let init () = { value = 0UL }

    [<Test>]
    let UpdatesCorrectly () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program

        let el = instance.Start()

        let numbers = find<TestNumericBag> el "numbers"

        Assert.AreEqual(numbers.valueOne, 0UL)
        Assert.AreEqual(numbers.valueTwo, 1UL)
        Assert.AreEqual(numbers.valueThree, 2.)
        instance.ProcessMessage(Inc 4UL)

        Assert.AreEqual(numbers.valueOne, 4UL)
        Assert.AreEqual(numbers.valueTwo, 5UL)
        Assert.AreEqual(numbers.valueThree, 6.)


module Issue99 =
    type Msg = Toggle

    let init () = false

    let update msg model =
        match msg with
        | Toggle -> not model

    let view model =
        Stack() {
            Button("Button1", Toggle).automationId("button1")

            if model then
                Label("Label1")
                Button("Button2", Toggle)
        }

    [<Test>]
    let Test () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        let tree = instance.Start()

        let button1Start = find<TestButton> tree "button1"

        instance.ProcessMessage(Toggle)

        let button1Toggled = find<TestButton> tree "button1"

        instance.ProcessMessage(Toggle)

        let button1Untoggled = find<TestButton> tree "button1"

        Assert.AreSame(button1Start, button1Toggled)
        Assert.AreSame(button1Start, button1Untoggled)

module Issue104 =
    type Msg = Toggle

    let init () = false

    let update msg model =
        match msg with
        | Toggle -> not model

    let Attr1 =
        Attributes.defineSimpleScalarWithEquality<string> "Attr1" (fun _ _ _ -> ())

    let Attr2 =
        Attributes.defineSimpleScalarWithEquality<string> "Attr2" (fun _ _ _ -> ())

    let Attr3 =
        Attributes.defineSimpleScalarWithEquality<string> "Attr3" (fun _ _ _ -> ())

    let Attr4 =
        Attributes.defineSimpleScalarWithEquality<string> "Attr4" (fun _ _ _ -> ())

    let Attr5 =
        Attributes.defineSimpleScalarWithEquality<string> "Attr5" (fun _ _ _ -> ())

    let ControlWidgetKey = Widgets.register<TestButton>()

    let Control () =
        WidgetBuilder<'msg, TestButtonMarker>(ControlWidgetKey)

    [<System.Runtime.CompilerServices.Extension>]
    type WidgetExtensions() =
        [<System.Runtime.CompilerServices.Extension>]
        static member inline attr1<'msg, 'marker when 'msg: equality and 'marker :> IMarker>(this: WidgetBuilder<'msg, 'marker>, value: string) =
            this.AddScalar(Attr1.WithValue(value))

        [<System.Runtime.CompilerServices.Extension>]
        static member inline attr2<'msg, 'marker when 'msg: equality and 'marker :> IMarker>(this: WidgetBuilder<'msg, 'marker>, value: string) =
            this.AddScalar(Attr2.WithValue(value))

        [<System.Runtime.CompilerServices.Extension>]
        static member inline attr3<'msg, 'marker when 'msg: equality and 'marker :> IMarker>(this: WidgetBuilder<'msg, 'marker>, value: string) =
            this.AddScalar(Attr3.WithValue(value))

        [<System.Runtime.CompilerServices.Extension>]
        static member inline attr4<'msg, 'marker when 'msg: equality and 'marker :> IMarker>(this: WidgetBuilder<'msg, 'marker>, value: string) =
            this.AddScalar(Attr4.WithValue(value))

        [<System.Runtime.CompilerServices.Extension>]
        static member inline attr5<'msg, 'marker when 'msg: equality and 'marker :> IMarker>(this: WidgetBuilder<'msg, 'marker>, value: string) =
            this.AddScalar(Attr5.WithValue(value))

    let view model =
        Stack() {
            if not model then
                Control().attr4("test").attr5("test")
            else
                Control().attr1("test").attr2("test").attr3("test")
        }

    [<Test>]
    let Test () =
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        let _ = instance.Start()

        instance.ProcessMessage(Toggle)

module Issue1044 =
    [<Test>]
    let ``Multiple Widgets + for loops in builder causes crash`` () =
        let view _model =
            Stack() {
                Label($"Foo") // It also crashes only with the multiple for loops
                Label($"bar") // It also crashes only with the multiple for loops

                for i = 0 to 10 do
                    Label($"T{i}")

                for i = 10 to 20 do
                    Label($"T{i}")

                for i = 20 to 30 do
                    Label($"T{i}")

                for i = 30 to 40 do
                    Label($"T{i}")
            }

        let init () = true
        let update (_: unit) msg = not msg
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        instance.Start() |> ignore

    [<Test>]
    let ``Multiple for loops in builder causes crash`` () =
        let view _model =
            Stack() {
                for i = 0 to 10 do
                    Label($"T{i}")

                for i = 10 to 20 do
                    Label($"T{i}")

                for i = 20 to 30 do
                    Label($"T{i}")

                for i = 30 to 40 do
                    Label($"T{i}")
            }

        let init () = true
        let update (_: unit) msg = not msg
        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        instance.Start() |> ignore


module Attributes =

    type MyEnum =
        | One = 1
        | MinusOne = -1

    let MyEnumAttr = Attributes.defineEnum<MyEnum> "hey" (fun _ _ _ -> ())

    [<Test>]
    let IntEnumCodecForSmallScalars () =
        let one = MyEnumAttr.WithValue(MyEnum.One)

        let minusOne = MyEnumAttr.WithValue(MyEnum.MinusOne)

        Assert.AreEqual(MyEnum.One, SmallScalars.IntEnum.decode<MyEnum> one.NumericValue)
        Assert.AreEqual(MyEnum.MinusOne, SmallScalars.IntEnum.decode<MyEnum> minusOne.NumericValue)



    /// In WidgetBuilders we can easily have duplicate attributes
    /// like Label("aha!").color("red").color("blue")
    /// Diffing algorithm already uses stable sort for diffing attributes
    /// Thus we need to leverage that fact
    ///
    /// In particular we might have a bug in this context
    /// prev:  Label("aha!").color("red").color("blue")
    /// next:  Label("aha!").color("red")
    ///
    /// After the diffing the resulting color should be "red", but previously
    /// it was interpreted as "removed color property" instead
    [<Test>]
    let WithDuplicateAttributesLastOneWins () =
        let view addColor =
            Stack() {
                let label = Label("text").textColor("red").automationId("text")

                if addColor then label.textColor("blue") else label
            }

        let init () = true
        let update (_: unit) addColor = not addColor


        let program = StatefulWidget.mkSimpleView init update view

        let instance = Run.Instance program
        let tree = instance.Start()

        let label = find<TestLabel> tree "text" :> IText

        Assert.AreEqual(label.TextColor, "blue")

        instance.ProcessMessage(())

        Assert.AreEqual(label.TextColor, "red")

module ViewHelpers =
    type ChildMsg = | ChildClick

    type ParentMsg =
        | ParentClick
        | ParentTap
        | ChildMessage of ChildMsg

    type GrandParentMsg =
        | GrandParentClick
        | GrandParentTap
        | ParentMessage of ParentMsg

    [<Test>]
    let ``Widget converted with View.map dispatches the right message type`` () =
        let mutable expectedMsg = Unchecked.defaultof<ParentMsg>

        let childView = Button("Child button", ChildClick).automationId("childButton")

        let parentView _model =
            Stack() {
                Button("Parent button", ParentClick).automationId("parentButton")

                (View.map ChildMessage childView).tap(ParentTap)
            }

        let init () = true

        let update msg model =
            Assert.AreEqual(expectedMsg, msg)
            not model

        let program = StatefulWidget.mkSimpleView init update parentView

        let instance = Run.Instance program
        let tree = instance.Start()

        let childButton = find<TestButton> tree "childButton"
        let parentButton = find<TestButton> tree "parentButton"

        expectedMsg <- ParentClick
        parentButton.Press()

        expectedMsg <- ChildMessage ChildClick
        childButton.Press()

    [<Test>]
    let ``Adding property modifiers to widget converted with View.map is valid`` () =
        let childView = Button("Child button", ChildClick).automationId("childButton")

        let parentView _model =
            Stack() { (View.map ChildMessage childView).textColor("blue") }

        let init () = true
        let update _msg model = not model

        let program = StatefulWidget.mkSimpleView init update parentView

        let instance = Run.Instance program
        let tree = instance.Start()

        let childButton = find<TestButton> tree "childButton" :> IText

        Assert.AreEqual(childButton.TextColor, "blue")

    [<Test>]
    let ``Adding event modifiers to widget converted with View.map still dispatches the right message type`` () =
        let mutable expectedMsg = Unchecked.defaultof<ParentMsg>

        let childView = Button("Child button", ChildClick).automationId("childButton")

        let parentView _model =
            Stack() { (View.map ChildMessage childView).tap(ParentTap) }

        let init () = true

        let update msg model =
            Assert.AreEqual(expectedMsg, msg)
            not model

        let program = StatefulWidget.mkSimpleView init update parentView

        let instance = Run.Instance program
        let tree = instance.Start()

        let childButton = find<TestButton> tree "childButton"

        expectedMsg <- ParentTap
        childButton.Tap()

    [<Test>]
    let ``Several layers of View.map produce the right result`` () =
        let mutable expectedMsg = Unchecked.defaultof<GrandParentMsg>

        let childView = Button("Child button", ChildClick).automationId("childButton")

        let parentView =
            Stack() {
                Button("Parent button", ParentClick).automationId("parentButton")

                (View.map ChildMessage childView).tap(ParentTap)
            }

        let grandParentView _model =
            Stack() {
                Button("Grand Parent button", GrandParentClick).automationId("grandParentButton")

                (View.map ParentMessage parentView).automationId("parentStack").tapContainer(GrandParentTap)
            }


        let init () = true

        let update msg model =
            Assert.AreEqual(expectedMsg, msg)
            not model

        let program = StatefulWidget.mkSimpleView init update grandParentView

        let instance = Run.Instance program
        let tree = instance.Start()

        let childButton = find<TestButton> tree "childButton"
        let parentButton = find<TestButton> tree "parentButton"

        let grandParentButton = find<TestButton> tree "grandParentButton"

        let parentStack = find<TestStack> tree "parentStack"

        expectedMsg <- ParentMessage(ChildMessage ChildClick)
        childButton.Press()

        expectedMsg <- ParentMessage ParentTap
        childButton.Tap()

        expectedMsg <- ParentMessage ParentClick
        parentButton.Press()

        expectedMsg <- GrandParentClick
        grandParentButton.Press()

        expectedMsg <- GrandParentTap
        parentStack.Tap()

    [<Test>]
    let ``Cascading View.map produce the right result`` () =
        let mutable expectedMsg = Unchecked.defaultof<GrandParentMsg>

        let childView = Button("Child button", ChildClick).automationId("childButton")

        let parentView = (View.map ChildMessage childView).tap(ParentTap)

        let grandParentView _model =
            (View.map ParentMessage parentView).tap2(GrandParentTap)

        let init () = true

        let update msg model =
            Assert.AreEqual(expectedMsg, msg)
            not model

        let program = StatefulWidget.mkSimpleView init update grandParentView

        let instance = Run.Instance program
        let tree = instance.Start()

        let childButton = find<TestButton> tree "childButton"

        expectedMsg <- ParentMessage(ChildMessage ChildClick)
        childButton.Press()

        expectedMsg <- ParentMessage ParentTap
        childButton.Tap()

        expectedMsg <- GrandParentTap
        childButton.Tap2()

module ``View map with lazy widgets`` =
    type ChildMsg = ChildClick

    type ParentMsg = ChildMessage of id: int * ChildMsg

    let private pressThreeTimes view =
        let received = ResizeArray()

        let update msg count =
            received.Add(sprintf "%A" msg)
            count + 1

        let program = StatefulWidget.mkSimpleView (fun () -> 0) update view
        let tree = Run.Instance(program).Start()
        let button = find<TestButton> tree "childButton"

        for _ in 1..3 do
            button.Press()

        List.ofSeq received

    let private expected ids =
        [ for id in ids -> sprintf "%A" (ChildMessage(id, ChildClick)) ]

    [<Test>]
    let ``View map over a lazy widget keeps the mapping up to date without recomputing the view`` () =
        let mutable viewCalls = 0

        let childView (_key: int) =
            viewCalls <- viewCalls + 1
            Button("Child button", ChildClick).automationId("childButton")

        let view count =
            Stack() { View.map (fun msg -> ChildMessage(count, msg)) (View.lazy' childView (count / 2)) }

        let received = pressThreeTimes view

        CollectionAssert.AreEqual(expected [ 0; 1; 2 ], received)
        Assert.AreEqual(2, viewCalls)

    [<Test>]
    let ``View map composes with mappings inside and around a lazy widget`` () =
        let childView (_key: string) =
            View.map (fun ChildClick -> 10) (Button("Child button", ChildClick).automationId("childButton"))

        let view count =
            let mapped = View.map (fun id -> id + count) (View.lazy' childView "unchanged")
            Stack() { View.map (fun id -> ChildMessage(id * 2, ChildClick)) mapped }

        CollectionAssert.AreEqual(expected [ 20; 22; 24 ], pressThreeTimes view)

    [<Test>]
    let ``lazyMap maps messages and only recomputes the view when the key changes`` () =
        let mutable viewCalls = 0

        let childView (_key: int) =
            viewCalls <- viewCalls + 1
            Button("Child button", ChildClick).automationId("childButton")

        let view count =
            Stack() { View.lazyMap (fun msg -> ChildMessage(7, msg)) childView (count / 2) }

        let received = pressThreeTimes view

        CollectionAssert.AreEqual(expected [ 7; 7; 7 ], received)
        Assert.AreEqual(2, viewCalls)

    let private mappedChildView (_key: string) =
        View.map (fun ChildClick -> 10) (Button("Child button", ChildClick).automationId("childButton"))

    [<Test>]
    let ``A reused lazy widget restores its inner mapping when View map is removed`` () =
        let view count =
            Stack() {
                if count = 1 then
                    View.lazy' mappedChildView "unchanged"
                else
                    View.map (fun id -> id + 100) (View.lazy' mappedChildView "unchanged")
            }

        let received = ResizeArray()

        let update (msg: int) count =
            received.Add(msg)
            count + 1

        let program = StatefulWidget.mkSimpleView (fun () -> 0) update view
        let tree = Run.Instance(program).Start()
        let button = find<TestButton> tree "childButton"

        // mapped -> unmapped -> mapped, always on the same control
        for _ in 1..3 do
            button.Press()
            Assert.AreSame(button, find<TestButton> tree "childButton")

        // The outer mapping has to change the type, otherwise messages of the target type pass through
        CollectionAssert.AreEqual([ 110; 10; 110 ], received)

    let private nestedLazyError =
        "View.map is not supported around nested View.lazy' widgets"

    let private start view =
        let program =
            StatefulWidget.mkSimpleView (fun () -> 0) (fun _ count -> count + 1) view

        Run.Instance(program).Start()

    let private assertNestedLazyIsRejected view =
        let ex = Assert.Throws<System.Exception>(fun () -> start view |> ignore)
        StringAssert.Contains(nestedLazyError, ex.Message)

    let private childButton (_key: int) =
        Button("Child button", ChildClick).automationId("childButton")

    let private lazyButton key = View.lazy' childButton key

    [<Test>]
    let ``View map around nested lazy widgets fails with a clear error`` () =
        assertNestedLazyIsRejected(fun count -> View.map (fun msg -> ChildMessage(count, msg)) (View.lazy' lazyButton count))

    [<Test>]
    let ``View map between nested lazy widgets fails with a clear error`` () =
        let lazyView key =
            View.map (fun msg -> ChildMessage(key, msg)) (View.lazy' childButton key)

        assertNestedLazyIsRejected(fun count -> View.lazy' lazyView count)

    let private pressAndCollect presses view =
        let received = ResizeArray()

        let update msg count =
            received.Add(msg)
            count + 1

        let program = StatefulWidget.mkSimpleView (fun () -> 0) update view
        let button = find<TestButton> (Run.Instance(program).Start()) "childButton"

        for _ in 1..presses do
            button.Press()

        List.ofSeq received

    let private mappedButton key =
        View.map (fun msg -> ChildMessage(key, msg)) (childButton key)

    // Only one key change is covered: nested lazy widgets lose the control on the second one, with or without View.map
    [<Test>]
    let ``View map inside nested lazy widgets delivers mapped messages across a key change`` () =
        let lazyView key = View.lazy' mappedButton key

        let received = pressAndCollect 2 (fun count -> View.lazy' lazyView count)

        Assert.AreEqual([ ChildMessage(0, ChildClick); ChildMessage(1, ChildClick) ], received)

    [<Test>]
    let ``lazyMap inside a lazy widget delivers mapped messages across a key change`` () =
        let lazyView key =
            View.lazyMap (fun msg -> ChildMessage(key, msg)) childButton key

        let received = pressAndCollect 2 (fun count -> View.lazy' lazyView count)

        Assert.AreEqual([ ChildMessage(0, ChildClick); ChildMessage(1, ChildClick) ], received)

    [<Test>]
    let ``lazyMap over a view function returning a lazy widget fails with a clear error`` () =
        assertNestedLazyIsRejected(fun count -> View.lazyMap (fun msg -> ChildMessage(count, msg)) lazyButton count)

    type WrappedMsg = Wrapped of ParentMsg

    type OuterMsg =
        | Unmapped
        | Mapped of ParentMsg

    [<Test>]
    let ``View map added later around nested lazy widgets without other mappings delivers mapped messages`` () =
        let unmappedButton (_key: int) =
            Button("Child button", Unmapped).automationId("childButton")

        let parentButton (_key: int) =
            Button("Child button", ChildMessage(0, ChildClick)).automationId("childButton")

        let unmappedView key = View.lazy' unmappedButton key
        let parentView key = View.lazy' parentButton key

        let view count =
            if count = 0 then
                View.lazy' unmappedView 0
            else
                View.map Mapped (View.lazy' parentView 1)

        let received = pressAndCollect 3 view

        let mapped = Mapped(ChildMessage(0, ChildClick))
        Assert.AreEqual([ Unmapped; mapped; mapped ], received)

    // The outer mapping would replace the one on the button, which was silently lost before
    [<Test>]
    let ``View map added later over a mapping inside nested lazy widgets fails with a clear error`` () =
        let lazyView key = View.lazy' mappedButton key

        let view count =
            if count = 0 then
                View.lazy' lazyView 0
            else
                // The outer mapping has to change the type, otherwise it is a no-op
                View.map (fun (Wrapped msg) -> msg) (View.map Wrapped (View.lazy' lazyView 0))

        let button = find<TestButton> (start view) "childButton"

        let ex = Assert.Throws<System.Exception>(fun () -> button.Press())
        StringAssert.Contains(nestedLazyError, ex.Message)
