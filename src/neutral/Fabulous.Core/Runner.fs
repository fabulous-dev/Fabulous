namespace Fabulous

open System
open System.Collections.Concurrent
open System.Threading

// Runners are responsible for the Model-Update part of MVU.
// Runner is created for the component itself. No point in reusing a runner for another component

/// Create a new Runner handling the update loop for the component
type Runner<'arg, 'model, 'msg>(getState: unit -> 'model, setState: 'model -> unit, program: Program<'arg, 'model, 'msg>) =
    let mutable _activeSubs = Sub.Internal.empty
    // 1 while a thread owns the update loop, so that only one thread at a time runs it
    let mutable _processing = 0

    [<VolatileField>]
    let mutable _stopped = false

    let queue = ConcurrentQueue<'msg>()

    let onError (message, exn) =
        let ex = Exception(message, exn)

        if not(program.ExceptionHandler ex) then
            raise ex

    let tryAcquire () =
        Interlocked.CompareExchange(&_processing, 1, 0) = 0

    let release () =
        Interlocked.Exchange(&_processing, 0) |> ignore

    // Must only be called by the owner of the update loop.
    // Releases ownership if the exception is going to propagate, including when the handler itself throws
    let tryHandle ex =
        let mutable handled = false

        try
            handled <- program.ExceptionHandler ex
            handled
        finally
            if not handled then
                release()

    let processMsg dispatch msg =
        let model = getState()
        let newModel, cmd = program.Update(msg, model)
        let subs = program.Subscribe(newModel)

        setState newModel

        _activeSubs <- Sub.Internal.diff _activeSubs subs |> Sub.Internal.Fx.change onError dispatch

        Cmd.exec (fun ex -> onError("Error updating", ex)) dispatch cmd

    // Must only be called by the owner of the update loop. Releases ownership once the queue is drained
    let drain dispatch =
        let mutable draining = true

        while draining do
            let mutable msg = Unchecked.defaultof<'msg>

            while not _stopped && queue.TryDequeue(&msg) do
                // A handled exception must not strand the messages still in the queue
                try
                    processMsg dispatch msg
                with ex ->
                    if not(tryHandle ex) then
                        reraise()

            release()

            // Another thread may have enqueued after the last TryDequeue but before the release
            draining <- not _stopped && not queue.IsEmpty && tryAcquire()

    let rec dispatch msg =
        // Messages arriving after the Runner got disposed are simply discarded
        if not _stopped then
            queue.Enqueue(msg)

            // Otherwise the current owner of the update loop will process the message
            if tryAcquire() then
                drain dispatch

    let start arg =
        let mutable initialized = false
        _processing <- 1

        try
            let model, cmd = program.Init(arg)
            setState model
            initialized <- true

            // Start the subscriptions
            let subs = program.Subscribe(model)
            _activeSubs <- Sub.Internal.diff _activeSubs subs |> Sub.Internal.Fx.change onError dispatch

            // Execute the commands
            Cmd.exec (fun ex -> onError("Error initializing", ex)) dispatch cmd
        with ex ->
            if not(tryHandle ex) then
                reraise()

        // Process the messages that were dispatched while starting, unless there is no model to update.
        // Kept outside of the try above because drain handles its own exceptions and releases ownership
        if initialized then drain dispatch else release()

    let stop () =
        try
            _stopped <- true
            queue.Clear()
            Sub.Internal.Fx.stop onError _activeSubs
            _activeSubs <- Sub.Internal.empty
        with ex ->
            if not(program.ExceptionHandler(ex)) then
                reraise()

    /// Start the Runner loop
    member _.Start(arg) = start arg

    /// Dispatch a message to the Runner loop
    member _.Dispatch(msg) = dispatch msg

    interface IDisposable with
        member _.Dispose() = stop()
