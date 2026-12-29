namespace Fabulous

open System
open System.ComponentModel

(*
ARCHITECTURE NOTES:

Conceptually, a ComponentContext is an array containing all the current values for each state inside the component.
Each state is associated with a index key that it can use to retrieve or update its value.

The ComponentContext is meant to be attached to a Component instance, and passed implicitly in the body of the component
where it will be accessible through let! bindings.

Given each state is assigned to a specific index and that Components will most likely have a fixed number of bindings,
we can leverage the inlining capabilities of the ComponentBuilder to create an array with the right size.
*)

/// <summary>
/// Holds the values for the various states of a component.
/// </summary>
[<AllowNullLiteral>]
type ComponentContext(initialSize: int) =
    static let mutable nextId = 0

    // An empty slot is null, so a stored null (e.g. None) needs its own marker
    static let nullValue = obj()

    static let getNextId () =
        nextId <- nextId + 1
        nextId

    let id = getNextId()
    let mutable values = Array.zeroCreate initialSize
    let disposables = System.Collections.Generic.Dictionary<string, IDisposable>()

    let renderNeeded = Event<unit>()
    let valueChanged = Event<int>()

    // We assume that most components will have few values, so initialize it with a small array
    new() = new ComponentContext(3)

    member this.Id = id

    member this.RenderNeeded = renderNeeded.Publish
    member this.NeedsRender() = renderNeeded.Trigger()

    /// Raised with the slot index after a value is changed through SetValue
    [<EditorBrowsable(EditorBrowsableState.Never)>]
    member this.ValueChanged = valueChanged.Publish

    member private this.ResizeIfNeeded(count: int) =
        // If the array is already big enough, we don't need to do anything
        // Otherwise, we create a new array and copy the values from the old one
        // It is assumed the component will have a stable amount of values, so this should not happen often
        if values.Length < count then
            let newLength = max (values.Length * 2) count
            let newArray = Array.zeroCreate newLength
            newArray[.. values.Length - 1] <- values
            values <- newArray

    member this.TryGetValue<'T>(key: int) =
        this.ResizeIfNeeded(key + 1)

        let value = values[key]

        if isNull value then
            ValueNone
        elif obj.ReferenceEquals(value, nullValue) then
            ValueSome Unchecked.defaultof<'T>
        else
            ValueSome(unbox<'T> value)

    [<EditorBrowsable(EditorBrowsableState.Never)>]
    member this.SetValueInternal(key: int, value: 'T) =
        this.ResizeIfNeeded(key + 1)

        values[key] <-
            match box value with
            | null -> nullValue
            | boxed -> boxed

    member this.SetValue(key: int, value: 'T) =
        this.SetValueInternal(key, value)
        this.NeedsRender()
        valueChanged.Trigger(key)

    member this.LinkDisposable<'T when 'T :> IDisposable>(key: string, disposable: unit -> 'T) =
        if disposables.ContainsKey(key) then
            disposables[key] :?> 'T
        else
            let disposable = disposable()
            disposables[key] <- disposable
            disposable

    member this.Dispose() =
        for disposable in disposables do
            disposable.Value.Dispose()

        disposables.Clear()

        for value in values do
            if value :? IDisposable then
                (value :?> IDisposable).Dispose()

        values <- Array.empty

    interface IDisposable with
        member this.Dispose() = this.Dispose()

[<AbstractClass; Sealed>]
type Context private () = class end
