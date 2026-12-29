# Components

A component is a self-contained piece of UI with its own state and lifetime. You declare it with `Component("key") { ... }` and use it like any other widget.

Examples on this page use Avalonia and assume:

```fsharp
open Fabulous
open Fabulous.Avalonia

open type Fabulous.Avalonia.View
```

## Components or a single program?

With a [program](programs.md), one model describes the screen and every change goes through `update`. Components let parts of the UI keep their own state.

- Use a **program** when state is shared widely, when transitions are complex, or when you want to unit test them as pure functions.
- Use a **component** when state only matters to one part of the UI, or when you want a reusable control.

You can combine both: a component can run its own program with `Context.Mvu`.

## Local state

`Context.State` declares a value owned by the component. `Set` stores a new value and renders the component again.

```fsharp
let counter () =
    Component("Counter") {
        let! count = Context.State(0)

        VStack() {
            TextBlock($"Count: {count.Current}")
            Button("Increment", fun _ -> count.Set(count.Current + 1))
        }
    }
```

`count.Current` is the value at the time of the current render.

State is identified by the order of the `let!` statements. Do not put `let!` inside a condition or a loop.

## Component identity and parameters

The key passed to `Component` identifies it. While a component with the same key stays at the same place in the UI, Fabulous reuses it and keeps its state.

A reused component keeps the body it was created with. Ordinary function parameters captured by that body do **not** update when the parent renders again. Pass changing data through a binding or the environment.

## Sharing state with a child

Pass the parent's state to the child and declare it with `Context.Binding`. The child can read and write it, and both components render when it changes.

```fsharp
let stepper (value: StateValue<int>) =
    Component("Stepper") {
        let! bound = Context.Binding(value)

        Button($"Value: {bound.Current}", fun _ -> bound.Set(bound.Current + 1))
    }

let parent () =
    Component("Parent") {
        let! count = Context.State(0)

        VStack() {
            TextBlock($"Parent sees {count.Current}")
            stepper count
        }
    }
```

## Running a program inside a component

`Context.Mvu` starts a program and returns its current model. Inside the component body, widgets dispatch that program's messages. A component can have only one `Context.Mvu`.

```fsharp
type Msg = | Add

let update msg model =
    match msg with
    | Add -> model + 1

let program = Program.stateful (fun () -> 0) update

let mvuCounter () =
    Component("MvuCounter") {
        let! model = Context.Mvu(program)

        VStack() {
            TextBlock($"Count: {model}")
            Button("Add", Add)
        }
    }
```

Use `Context.Mvu(program, arg)` when `init` takes an argument. The argument is used only when the component is created.

## Environment values

The environment passes values down the UI tree without adding parameters at every level. Declare a typed key, set the value on an ancestor with `.environment`, and read it with `Context.Environment`. The component renders again when the value changes.

```fsharp
let nameKey = EnvironmentKey<string>("name")

let greeting () =
    Component("Greeting") {
        let! name = Context.Environment(nameKey)
        TextBlock($"Hello {name}")
    }

let greetingHost () =
    Component("GreetingHost") {
        let! name = Context.State("Ada")

        (VStack() {
            greeting ()
            Button("Rename", fun _ -> name.Set("Grace"))
        })
            .environment(nameKey, name.Current)
    }
```

Reading a key that no ancestor has set raises an error.

### Mutable objects

For an object that changes internally, inherit from `EnvironmentObject`, call `NotifyChanged()` after a change, and read it with `Context.EnvironmentObject`.

```fsharp
type Session() =
    inherit EnvironmentObject()
    let mutable clicks = 0
    member _.Clicks = clicks

    member this.Click() =
        clicks <- clicks + 1
        this.NotifyChanged()

let sessionKey = EnvironmentKey<Session>("session")

let session = new Session()

let sessionView () =
    Component("SessionView") {
        let! session = Context.EnvironmentObject(sessionKey)

        Button($"Clicks: {session.Clicks}", fun _ -> session.Click())
    }

let sessionHost () =
    Component("SessionHost") {
        (VStack() { sessionView () })
            .environment(sessionKey, session)
    }
```

## Receiving external events

`.onReceive` subscribes a widget to an `IObservable` or F# event. The handler runs through the UI synchronization context.

```fsharp
let ticks = Event<int>()
let tickStream = ticks.Publish

let ticker () =
    Component("Ticker") {
        let! last = Context.State(0)

        TextBlock($"Tick: {last.Current}")
            .onReceive(tickStream, fun n -> last.Set(n))
    }
```

The subscription is kept while renders pass the same source instance. Create the source once, outside the body: a new instance causes a new subscription. Each access to `Event.Publish` returns a new instance. When you cannot keep the instance stable, use `.onReceive(key, source, action)` with a stable `key`.

## Lifetime

State is created with the component and lost when the component is removed or its key changes. On removal, Fabulous disposes the component's subscriptions, its program runner, and any state values that implement `IDisposable`.

## Using a component as the application root

In Avalonia, a component can provide the content of a window:

```fsharp
let view () =
    DesktopApplication() { Window(counter ()) }
```

In .NET MAUI (`open Fabulous.Maui` and `open type Fabulous.Maui.View`), a component can return the `Application` itself and be passed to `.UseFabulousApp(view)`:

```fsharp
let view () =
    Component("App") {
        let! count = Context.State(0)

        Application(
            ContentPage(
                Button($"Count: {count.Current}", (fun () -> count.Set(count.Current + 1)))
            )
        )
    }
```

State, bindings, programs, and the environment work the same way on both backends. Widgets and event signatures differ.

See the runnable [Avalonia](https://github.com/fabulous-dev/Fabulous/tree/main/samples/avalonia/Component) and [.NET MAUI](https://github.com/fabulous-dev/Fabulous/tree/main/samples/maui/Components) component samples.
