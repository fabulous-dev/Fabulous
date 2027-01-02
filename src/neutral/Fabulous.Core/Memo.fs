namespace Fabulous

open System
open Fabulous.ScalarAttributeDefinitions

module Memo =

    type internal MemoData =
        {
            /// Captures data that memoization depends on
            KeyData: obj

            // comparer that remembers KeyType internally
            KeyComparer: obj -> obj -> bool

            /// wrapped untyped lambda that users provide
            CreateWidget: obj -> Widget

            /// Captures type of data that memoization depends on
            KeyType: Type

            /// Captures type of the marker memoized function produces
            MarkerType: Type

            /// Message mapping applied by View.map on top of the memoized widget
            MapMsg: ((obj -> obj) -> (obj -> obj)) voption
        }

    type Memoized<'t> = { phantom: 't }

    let private isSameKey (prev: MemoData) (next: MemoData) =
        prev.KeyType = next.KeyType
        && prev.MarkerType = next.MarkerType
        && next.KeyComparer next.KeyData prev.KeyData

    let private compareAttributes (prev: MemoData) (next: MemoData) : ScalarAttributeComparison =
        // Mapping functions can't be compared, so always update to pick up the latest one
        if prev.MapMsg.IsNone && next.MapMsg.IsNone && isSameKey prev next then
            ScalarAttributeComparison.Identical
        else
            ScalarAttributeComparison.Different

    let private applyMapMsg (wrap: ((obj -> obj) -> (obj -> obj)) voption) (memoizedWidget: Widget) (node: IViewNode) =
        let inner =
            AttributeHelpers.tryFindSimpleScalarAttribute MapMsg.MapMsg memoizedWidget

        node.MapMsg <-
            match wrap with
            | ValueSome wrap -> Some(wrap(ValueOption.defaultValue id inner))
            | ValueNone ->
                match inner with
                | ValueSome fn -> Some fn
                | ValueNone -> None

    // MemoWidgetKey is declared below, so a memo widget is recognized by its attribute value
    let private tryGetNestedMemo (widget: Widget) =
        match widget.ScalarAttributes with
        | [| attr |] when (attr.Value :? MemoData) -> ValueSome(attr.Value :?> MemoData)
        | _ -> ValueNone

    let rec private hasMapping (widget: Widget) =
        match tryGetNestedMemo widget with
        | ValueSome memo -> memo.MapMsg.IsSome || hasMapping(memo.CreateWidget memo.KeyData)
        | ValueNone -> (AttributeHelpers.tryFindSimpleScalarAttribute MapMsg.MapMsg widget).IsSome

    // Every level of nested memo widgets shares the node's single MapMsg slot
    let private failUnsupportedNesting () =
        failwith
            "View.map is not supported around nested View.lazy' widgets (a lazy view function returning another lazy widget). Apply View.map inside the innermost lazy view function instead."

    let private updateNode (prevData: MemoData voption) (data: MemoData voption) (node: IViewNode) : unit =
        match data with
        | ValueSome memoData ->
            let prevWidget =
                match node.MemoizedWidget with
                | Some widget -> ValueSome(widget)
                | _ -> ValueNone

            let memoizedWidget =
                match prevData, prevWidget with
                | ValueSome prev, ValueSome widget when isSameKey prev memoData -> widget
                | _ ->
                    let widget = memoData.CreateWidget memoData.KeyData
                    node.MemoizedWidget <- Some widget
                    Reconciler.update node.TreeContext.CanReuseView prevWidget widget node
                    widget

            let hadMapMsg =
                match prevData with
                | ValueSome prev -> prev.MapMsg.IsSome
                | ValueNone -> false

            // Applying this level's mapping would silently replace the ones set by the levels below
            if
                memoData.MapMsg.IsSome
                && (tryGetNestedMemo memoizedWidget).IsSome
                && hasMapping memoizedWidget
            then
                failUnsupportedNesting()

            if hadMapMsg || memoData.MapMsg.IsSome then
                applyMapMsg memoData.MapMsg memoizedWidget node

        | ValueNone -> ()

    let private MemoAttributeKey =
        SimpleScalarAttributeDefinition.CreateAttributeData(compareAttributes, updateNode)
        |> AttributeDefinitionStore.registerScalar

    let inline internal getMemoData (widget: Widget) : MemoData =
        match widget.ScalarAttributes with
        | [| attr |] -> attr.Value :?> MemoData
        | _ -> failwith "Memo widget cannot have extra attributes"

    let internal canReuseMemoizedWidget prev next =
        (getMemoData prev).MarkerType = (getMemoData next).MarkerType

    let internal MemoAttribute: SimpleScalarAttributeDefinition<MemoData> =
        { Key = MemoAttributeKey
          Name = "MemoAttribute" }

    let internal MemoWidgetKey = WidgetDefinitionStore.getNextKey()

    // Memo isn't allowed in lists, TargetType will never get called,
    // so Unchecked.defaultof is an acceptable value
    let private widgetDefinition: WidgetDefinition =
        { Key = MemoWidgetKey
          Name = "Memo"
          TargetType = Unchecked.defaultof<_>
          CreateView =
            fun (widget, treeContext, envContext, parentNode) ->

                let memoData = getMemoData widget

                let memoizedWidget = memoData.CreateWidget memoData.KeyData

                let memoizedDef = WidgetDefinitionStore.get memoizedWidget.Key

                let struct (node, view) =
                    memoizedDef.CreateView(memoizedWidget, treeContext, envContext, parentNode)

                // store widget that was used to produce this node
                // to pass it to reconciler later on
                node.MemoizedWidget <- Some memoizedWidget

                match tryGetNestedMemo memoizedWidget with
                | ValueSome inner when memoData.MapMsg.IsSome || inner.MapMsg.IsSome -> failUnsupportedNesting()
                | _ -> ()

                if memoData.MapMsg.IsSome then
                    applyMapMsg memoData.MapMsg memoizedWidget node

                struct (node, view)
          AttachView = fun (_widget, _treeContext, _envContext, _parentNode, _view) -> failwith "Memo widget cannot be attached" }

    WidgetDefinitionStore.set MemoWidgetKey widgetDefinition
