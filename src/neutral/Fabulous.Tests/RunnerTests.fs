module Fabulous.Tests.RunnerTests

open Fabulous
open System.Threading
open NUnit.Framework

type Msg =
    | FromInit
    | FromSubStart
    | Followup
    | Later

// Subscription whose start function dispatches immediately (while the runner is still starting)
let private dispatchingSub (dispatch: Dispatch<Msg>) =
    dispatch FromSubStart

    { new System.IDisposable with
        member _.Dispose() = () }

// Model = messages received so far, newest first
let private create initCmd update subscribe =
    let program =
        Program.statefulWithCmd (fun () -> [], initCmd) update
        |> Program.withSubscription subscribe

    let state: Msg list ref = ref []

    let runner =
        new Runner<unit, Msg list, Msg>((fun () -> state.Value), (fun m -> state.Value <- m), program)

    runner, state

// Return an array: NUnit prints arrays readably, and an empty one can be typed
let private history (state: Msg list ref) = state.Value |> List.rev |> Array.ofList

let private recordOnly (msg: Msg) (model: Msg list) = msg :: model, Cmd.none

[<Test>]
let ``Message from init command is processed before Start returns`` () =
    let runner, state = create (Cmd.ofMsg FromInit) recordOnly (fun _ -> [])

    runner.Start(())

    Assert.That(history state, Is.EqualTo [| FromInit |])

[<Test>]
let ``Messages from init and subscription start are processed in order before Start returns`` () =
    let runner, state =
        create (Cmd.ofMsg FromInit) recordOnly (fun _ -> [ ([ "sub" ], dispatchingSub) ])

    runner.Start(())

    // Subscriptions start before the init command runs
    Assert.That(history state, Is.EqualTo [| FromSubStart; FromInit |])

    runner.Dispatch(Later)

    Assert.That(history state, Is.EqualTo [| FromSubStart; FromInit; Later |])

[<Test>]
let ``Follow-up message issued while draining is also processed before Start returns`` () =
    let update msg model =
        match msg with
        | FromInit -> msg :: model, Cmd.ofMsg Followup
        | _ -> msg :: model, Cmd.none

    let runner, state =
        create (Cmd.ofMsg FromInit) update (fun _ -> [ ([ "sub" ], dispatchingSub) ])

    runner.Start(())

    Assert.That(history state, Is.EqualTo [| FromSubStart; FromInit; Followup |])

[<Test>]
let ``Start without any dispatch leaves the model untouched`` () =
    let runner, state = create Cmd.none recordOnly (fun _ -> [])

    runner.Start(())

    Assert.That(history state, Is.EqualTo(Array.empty<Msg>))

    runner.Dispatch(Later)

    Assert.That(history state, Is.EqualTo [| Later |])

[<Test>]
let ``Concurrent dispatches from several threads are neither lost nor stranded`` () =
    let threadCount = 4
    let messagesPerThread = 2000

    for _ in 1..200 do
        let program =
            Program.statefulWithCmd (fun () -> 0, Cmd.none) (fun () count ->
                Thread.SpinWait(20)
                count + 1, Cmd.none)

        let state = ref 0

        let runner =
            new Runner<unit, int, unit>((fun () -> state.Value), (fun m -> state.Value <- m), program)

        runner.Start(())

        use barrier = new Barrier(threadCount)

        let threads =
            Array.init threadCount (fun _ ->
                Thread(fun () ->
                    barrier.SignalAndWait()

                    for _ in 1..messagesPerThread do
                        runner.Dispatch(())
                        Thread.SpinWait(60)))

        for thread in threads do
            thread.Start()

        for thread in threads do
            thread.Join()

        Assert.That(state.Value, Is.EqualTo(threadCount * messagesPerThread))

// update throws on FromInit; the other messages are recorded, newest first
let private createThrowing init handle =
    let handled = ref 0
    let state: Msg list ref = ref []

    let update msg model =
        if msg = FromInit then
            failwith "boom"

        msg :: model, Cmd.none

    let program =
        Program.statefulWithCmd init update
        |> Program.withExceptionHandler(fun _ ->
            handled.Value <- handled.Value + 1
            handle)

    let runner =
        new Runner<unit, Msg list, Msg>((fun () -> state.Value), (fun m -> state.Value <- m), program)

    runner, state, handled

[<Test>]
let ``A handled exception does not strand messages queued during Start`` () =
    let runner, state, handled =
        createThrowing (fun () -> [], Cmd.batch [ Cmd.ofMsg FromInit; Cmd.ofMsg Followup ]) true

    runner.Start(())

    Assert.That(history state, Is.EqualTo [| Followup |])
    Assert.That(handled.Value, Is.EqualTo 1)

[<Test>]
let ``A handled exception does not strand messages queued behind the failing one`` () =
    let state: Msg list ref = ref []
    let dispatch: Dispatch<Msg> ref = ref ignore

    let update msg model =
        if msg = Later then
            dispatch.Value Followup
            failwith "boom"

        msg :: model, Cmd.none

    let program =
        Program.statefulWithCmd (fun () -> [], Cmd.none) update
        |> Program.withExceptionHandler(fun _ -> true)

    let runner =
        new Runner<unit, Msg list, Msg>((fun () -> state.Value), (fun m -> state.Value <- m), program)

    dispatch.Value <- runner.Dispatch
    runner.Start(())

    runner.Dispatch(Later)

    Assert.That(history state, Is.EqualTo [| Followup |])

[<Test>]
let ``An unhandled exception propagates once and releases the update loop`` () =
    let runner, state, handled = createThrowing (fun () -> [], Cmd.none) false
    runner.Start(())

    Assert.Throws<exn>(fun () -> runner.Dispatch(FromInit)) |> ignore
    runner.Dispatch(Later)

    Assert.That(history state, Is.EqualTo [| Later |])
    Assert.That(handled.Value, Is.EqualTo 1)

[<Test>]
let ``An unhandled exception during Start's drain calls the handler once`` () =
    let runner, state, handled = createThrowing (fun () -> [], Cmd.ofMsg FromInit) false

    Assert.Throws<exn>(fun () -> runner.Start(())) |> ignore
    runner.Dispatch(Later)

    Assert.That(history state, Is.EqualTo [| Later |])
    Assert.That(handled.Value, Is.EqualTo 1)

[<Test>]
let ``A handled exception in Init does not process messages`` () =
    let runner, state, handled = createThrowing (fun () -> failwith "init") true

    runner.Start(())

    Assert.That(history state, Is.Empty)
    Assert.That(handled.Value, Is.EqualTo 1)

[<Test>]
let ``Messages dispatched before Start are processed after Init`` () =
    let runner, state = create (Cmd.ofMsg FromInit) recordOnly (fun _ -> [])

    runner.Dispatch(Later)
    Assert.That(history state, Is.Empty)

    runner.Start(())

    Assert.That(history state, Is.EqualTo [| Later; FromInit |])

// Counts how many times the subscription got started and stopped
let private countingSub (started: int ref) (stopped: int ref) (_: Dispatch<'msg>) =
    started.Value <- started.Value + 1

    { new System.IDisposable with
        member _.Dispose() = stopped.Value <- stopped.Value + 1 }

[<Test>]
let ``Disposing during an update on another thread does not start subscriptions`` () =
    use updating = new ManualResetEventSlim()
    use disposed = new ManualResetEventSlim()
    let started = ref 0
    let stopped = ref 0

    let update msg model =
        updating.Set()
        disposed.Wait()
        msg :: model, Cmd.none

    // "second" only becomes active with the model produced by the update
    let subscribe (model: Msg list) =
        [ [ "first" ], countingSub started stopped
          if not model.IsEmpty then
              [ "second" ], countingSub started stopped ]

    let runner, state = create Cmd.none update subscribe
    runner.Start(())

    let thread = Thread(fun () -> runner.Dispatch(Later))
    thread.Start()
    updating.Wait()

    (runner :> System.IDisposable).Dispose()
    // The subscriptions belong to the thread running the update until it is done
    Assert.That(stopped.Value, Is.EqualTo 0)
    disposed.Set()
    thread.Join()

    Assert.That(history state, Is.Empty)
    Assert.That(started.Value, Is.EqualTo 1)
    Assert.That(stopped.Value, Is.EqualTo 1)

[<Test>]
let ``Disposing from within update stops the subscriptions once`` () =
    let started = ref 0
    let stopped = ref 0
    let dispose: (unit -> unit) ref = ref ignore

    let update msg model =
        dispose.Value()
        msg :: model, Cmd.none

    let runner, state =
        create Cmd.none update (fun _ -> [ [ "sub" ], countingSub started stopped ])

    dispose.Value <- (runner :> System.IDisposable).Dispose
    runner.Start(())
    runner.Dispatch(Later)
    (runner :> System.IDisposable).Dispose()

    Assert.That(history state, Is.Empty)
    Assert.That(started.Value, Is.EqualTo 1)
    Assert.That(stopped.Value, Is.EqualTo 1)

[<Test>]
let ``Disposing while a subscription is starting stops it`` () =
    let started = ref 0
    let stopped = ref 0
    let dispose: (unit -> unit) ref = ref ignore

    let subscribe dispatch =
        dispose.Value()
        countingSub started stopped dispatch

    let runner, _ = create Cmd.none recordOnly (fun _ -> [ [ "sub" ], subscribe ])
    dispose.Value <- (runner :> System.IDisposable).Dispose
    runner.Start(())

    Assert.That(started.Value, Is.EqualTo 1)
    Assert.That(stopped.Value, Is.EqualTo 1)

[<Test>]
let ``Disposing from within setState does not start subscriptions`` () =
    let started = ref 0
    let stopped = ref 0
    let dispose: (unit -> unit) ref = ref ignore

    // "second" only becomes active with the model produced by the update
    let program =
        Program.statefulWithCmd (fun () -> 0, Cmd.none) (fun () count -> count + 1, Cmd.none)
        |> Program.withSubscription(fun count ->
            [ [ "first" ], countingSub started stopped
              if count > 0 then
                  [ "second" ], countingSub started stopped ])

    let state = ref 0

    let setState count =
        state.Value <- count

        if count > 0 then
            dispose.Value()

    let runner = new Runner<unit, int, unit>((fun () -> state.Value), setState, program)

    dispose.Value <- (runner :> System.IDisposable).Dispose
    runner.Start(())
    runner.Dispatch(())

    Assert.That(state.Value, Is.EqualTo 1)
    Assert.That(started.Value, Is.EqualTo 1)
    Assert.That(stopped.Value, Is.EqualTo 1)

[<Test>]
let ``A throwing Subscribe leaves the model unchanged`` () =
    let subscribe (model: Msg list) =
        if not model.IsEmpty then
            failwith "subscribe"

        []

    let runner, state = create Cmd.none recordOnly subscribe
    runner.Start(())

    Assert.Throws<exn>(fun () -> runner.Dispatch(Later)) |> ignore

    Assert.That(history state, Is.Empty)

[<Test>]
let ``A failing synchronous command is passed to the handler once`` () =
    let handled = ref 0

    let program =
        Program.statefulWithCmd (fun () -> 0, Cmd.none) (fun () count -> count + 1, Cmd.ofEffect(fun _ -> failwith "command"))
        |> Program.withExceptionHandler(fun _ ->
            handled.Value <- handled.Value + 1
            false)

    let state = ref 0

    let runner =
        new Runner<unit, int, unit>((fun () -> state.Value), (fun m -> state.Value <- m), program)

    runner.Start(())

    Assert.Throws<exn>(fun () -> runner.Dispatch(())) |> ignore
    Assert.That(handled.Value, Is.EqualTo 1)

[<TestCase(false)>]
[<TestCase(true)>]
let ``Later messages are processed when the ExceptionHandler itself throws`` (failInCommand: bool) =
    let handled = ref 0

    let update msg model =
        match msg with
        | FromInit when failInCommand -> model, Cmd.ofEffect(fun _ -> failwith "command")
        | FromInit -> failwith "update"
        | _ -> msg :: model, Cmd.none

    let program =
        Program.statefulWithCmd (fun () -> [], Cmd.none) update
        |> Program.withExceptionHandler(fun _ ->
            handled.Value <- handled.Value + 1
            invalidOp "handler")

    let state: Msg list ref = ref []

    let runner =
        new Runner<unit, Msg list, Msg>((fun () -> state.Value), (fun m -> state.Value <- m), program)

    runner.Start(())

    Assert.Throws<System.InvalidOperationException>(fun () -> runner.Dispatch(FromInit))
    |> ignore

    runner.Dispatch(Later)

    Assert.That(history state, Is.EqualTo [| Later |])
    Assert.That(handled.Value, Is.EqualTo 1)

[<Test>]
let ``Re-entrant dispatches while other threads are dispatching are all processed`` () =
    let threadCount = 4
    let messagesPerThread = 2000
    let dispatch: Dispatch<bool> ref = ref ignore
    let running = ref 0
    let overlapped = ref false

    // true messages dispatch a false follow-up from within update
    let update isOriginal count =
        if Interlocked.Increment(&running.contents) <> 1 then
            overlapped.Value <- true

        if isOriginal then
            dispatch.Value false

        Interlocked.Decrement(&running.contents) |> ignore
        count + 1, Cmd.none

    let program = Program.statefulWithCmd (fun () -> 0, Cmd.none) update
    let state = ref 0

    let runner =
        new Runner<unit, int, bool>((fun () -> state.Value), (fun m -> state.Value <- m), program)

    dispatch.Value <- runner.Dispatch
    runner.Start(())

    let threads =
        Array.init threadCount (fun _ ->
            Thread(fun () ->
                for _ in 1..messagesPerThread do
                    runner.Dispatch(true)))

    for thread in threads do
        thread.Start()

    for thread in threads do
        thread.Join()

    Assert.That(overlapped.Value, Is.False)
    Assert.That(state.Value, Is.EqualTo(2 * threadCount * messagesPerThread))

[<Test>]
let ``ComponentContext keeps all values written from several threads`` () =
    for _ in 1..200 do
        use context = new ComponentContext(1)

        System.Threading.Tasks.Parallel.For(0, 64, (fun key -> context.SetValue(key, key)))
        |> ignore

        for key in 0..63 do
            Assert.That(context.TryGetValue<int>(key), Is.EqualTo(ValueSome key))
