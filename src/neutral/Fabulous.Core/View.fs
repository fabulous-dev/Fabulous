namespace Fabulous

module ViewHelpers =
    let canReuseView (prevWidget: Widget) (currWidget: Widget) =
        let prevKey = prevWidget.Key

        if not(prevKey = currWidget.Key) then
            false
        else if (prevKey = Memo.MemoWidgetKey) then
            Memo.canReuseMemoizedWidget prevWidget currWidget
        else if (prevKey = Component'.WidgetKey) then
            Component'.canReuseComponent prevWidget currWidget
        else
            true

module View =
    /// Avoid recomputing the whole subtree when the key doesn't change
    let lazy'<'msg, 'key, 'marker when 'msg: equality and 'key: equality>
        (fn: 'key -> WidgetBuilder<'msg, 'marker>)
        (key: 'key)
        : WidgetBuilder<'msg, Memo.Memoized<'marker>> =

        let memo: Memo.MemoData =
            { KeyData = box key
              KeyComparer = fun (prev: obj) (next: obj) -> unbox<'key> prev = unbox<'key> next
              CreateWidget = fun k -> fn(unbox<'key> k).Compile()
              KeyType = typeof<'key>
              MarkerType = typeof<'marker>
              MapMsg = ValueNone }

        WidgetBuilder<'msg, Memo.Memoized<'marker>>(Memo.MemoWidgetKey, Memo.MemoAttribute.WithValue(memo))

    /// Map the widget's message type to the parent's message type to allow for view composition
    let map (fn: 'oldMsg -> 'newMsg) (x: WidgetBuilder<'oldMsg, 'marker>) : WidgetBuilder<'newMsg, 'marker> =
        let compose (oldFn: obj -> obj) =
            fun (msg: obj) ->
                if not(isNull msg) && typeof<'newMsg>.IsAssignableFrom(msg.GetType()) then
                    box msg
                else
                    oldFn msg |> unbox<'oldMsg> |> fn |> box

        if x.Key = Memo.MemoWidgetKey then
            // A memo widget only holds its memo data, so the mapping is stored there
            let memo = Memo.getMemoData(x.Compile())

            let wrap =
                match memo.MapMsg with
                | ValueSome oldWrap -> oldWrap >> compose
                | ValueNone -> compose

            WidgetBuilder<'newMsg, 'marker>(x.Key, Memo.MemoAttribute.WithValue({ memo with MapMsg = ValueSome wrap }))
        else
            let replaceWith (oldAttr: ScalarAttribute) =
                { oldAttr with
                    Value = compose(unbox<obj -> obj> oldAttr.Value) }

            let defaultWith () = MapMsg.MapMsg.WithValue(compose id)

            let builder = x.AddOrReplaceScalar(MapMsg.MapMsg.Key, replaceWith, defaultWith)

            WidgetBuilder<'newMsg, 'marker>(builder.Key, builder.Attributes)

    /// Combine map and lazy. Map the widget's message type to the parent's message type, and then memoize it
    let inline lazyMap ([<InlineIfLambda>] mapFn: 'oldMsg -> 'newMsg) ([<InlineIfLambda>] viewFn: 'key -> WidgetBuilder<'oldMsg, 'marker>) (model: 'key) =
        lazy' (viewFn >> map mapFn) model
