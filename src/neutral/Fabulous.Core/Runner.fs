namespace Fabulous

open System
open System.Collections.Concurrent
open System.Threading

// Runners are responsible for the Model-Update part of MVU.
// Runner is created for the component itself. No point in reusing a runner for another component

/// Create a new Runner handling the update loop for the component
type Runner<'arg, 'model, 'msg>(getState: unit -> 'model, setState: 'model -> unit, program: Program<'arg, 'model, 'msg>) =
    let mutable _activeSubs = Sub.Internal.empty

    // 1 while a thread owns the update loop, so that only one thread at a time runs it.
    // Owned from the beginning so that nothing is processed before Start has run Init
    let mutable _processing = 1

    let mutable _startCalled = 0

    [<VolatileField>]
    let mutable _stopped = false

    // The last exception the ExceptionHandler did not handle, so that it isn't offered to it a second time
    let mutable _rejected: exn = null

    let queue = ConcurrentQueue<'msg>()

    let handle (ex: exn) =
        let mutable handled = false

        try
            handled <- program.ExceptionHandler ex
            handled
        with handlerEx ->
            _rejected <- handlerEx
            reraise()

    let onError (message, exn) =
        let ex = Exception(message, exn)

        if not(handle ex) then
            _rejected <- ex
            raise ex

    let tryAcquire () =
        Interlocked.CompareExchange(&_processing, 1, 0) = 0

    // Must only be called by the owner of the update loop.
    // Only the owner touches the subscriptions, so it also stops them once the Runner got disposed
    let rec release () =
        try
            if _stopped then
                let subs = _activeSubs
                _activeSubs <- Sub.Internal.empty
                Sub.Internal.Fx.stop onError subs
        finally
            Interlocked.Exchange(&_processing, 0) |> ignore

        // Dispose may have been called after the check above, while we were still the owner
        if _stopped && not _activeSubs.IsEmpty && tryAcquire() then
            release()

    // Must only be called by the owner of the update loop.
    // Releases ownership if the exception is going to propagate, including when the handler itself throws
    let tryHandle (ex: exn) =
        let mutable handled = false

        try
            if obj.ReferenceEquals(ex, _rejected) then
                _rejected <- null
            else
                handled <- program.ExceptionHandler ex

            handled
        finally
            if not handled then
                release()

    let changeSubs dispatch subs =
        // A disposed Runner must not start any new subscription
        if not _stopped then
            _activeSubs <- Sub.Internal.diff _activeSubs subs |> Sub.Internal.Fx.change onError dispatch

    let updateSubs dispatch model =
        if not _stopped then
            changeSubs dispatch (program.Subscribe(model))

    let processMsg dispatch msg =
        let model = getState()
        let newModel, cmd = program.Update(msg, model)

        // The Runner may have been disposed during the update, in which case the new model is discarded
        if not _stopped then
            // Subscribe before setState, so that the model is left unchanged if it throws
            let subs = program.Subscribe(newModel)

            if not _stopped then
                setState newModel
                // Checks again whether setState got the Runner disposed
                changeSubs dispatch subs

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
        // The first call already owns the update loop, any later one has to acquire it
        if Interlocked.Exchange(&_startCalled, 1) <> 0 && not(tryAcquire()) then
            invalidOp "Start cannot be called while the Runner is processing"

        let mutable initialized = false

        try
            let model, cmd = program.Init(arg)
            setState model
            initialized <- true

            // Start the subscriptions
            updateSubs dispatch model

            // Execute the commands
            Cmd.exec (fun ex -> onError("Error initializing", ex)) dispatch cmd
        with ex ->
            if not(tryHandle ex) then
                reraise()

        // Process the messages that were dispatched before or while starting, unless there is no model to update.
        // Kept outside of the try above because drain handles its own exceptions and releases ownership
        if initialized then drain dispatch else release()

    let stop () =
        _stopped <- true
        queue.Clear()

        // Otherwise the current owner of the update loop will stop the subscriptions when releasing it
        if tryAcquire() then
            release()

    /// Start the Runner loop
    member _.Start(arg) = start arg

    /// Dispatch a message to the Runner loop
    member _.Dispatch(msg) = dispatch msg

    interface IDisposable with
        member _.Dispose() = stop()
