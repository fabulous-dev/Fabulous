namespace Fabulous.Tests

open System
open System.Threading.Tasks
open Fabulous
open NUnit.Framework

[<TestFixture>]
type ``Cmd combinator tests``() =
    let collect (cmd: Cmd<'msg>) =
        let messages = ResizeArray<'msg>()
        CmdTestsHelper.execute messages.Add cmd
        List.ofSeq messages

    let fail (_: int) : int = failwith "boom"

    let succeedAsync value = async { return value + 1 }
    let failAsync (_: int) : Async<int> = async { return failwith "boom" }

    // Tasks run on the thread pool, so wait for the dispatched message instead of sleeping
    let firstMessage (cmd: Cmd<'msg>) =
        let completion =
            TaskCompletionSource<'msg>(TaskCreationOptions.RunContinuationsAsynchronously)

        CmdTestsHelper.execute completion.SetResult cmd
        completion.Task.WaitAsync(TimeSpan.FromSeconds(10.))

    [<Test>]
    member _.``Cmd.batch keeps the order of the commands``() =
        let cmd =
            Cmd.batch [ Cmd.ofMsg 1; Cmd.none; Cmd.batch [ Cmd.ofMsg 2; Cmd.ofMsg 3 ] ]

        Assert.That(collect cmd, Is.EqualTo([ 1; 2; 3 ]))

    [<Test>]
    member _.``Cmd.map transforms every dispatched message``() =
        let cmd = Cmd.batch [ Cmd.ofMsg 1; Cmd.ofMsg 2 ] |> Cmd.map string

        Assert.That(collect cmd, Is.EqualTo([ "1"; "2" ]))

    [<Test>]
    member _.``Cmd.ofMsgOption only dispatches Some``() =
        Assert.That(collect(Cmd.ofMsgOption(Some 1)), Is.EqualTo([ 1 ]))
        Assert.That(collect(Cmd.ofMsgOption None), Is.Empty)

    [<Test>]
    member _.``Cmd.OfFunc maps success and error``() =
        let succeed value = value + 1

        Assert.That(collect(Cmd.OfFunc.either succeed 1 string (fun ex -> ex.Message)), Is.EqualTo([ "2" ]))
        Assert.That(collect(Cmd.OfFunc.either fail 1 string (fun ex -> ex.Message)), Is.EqualTo([ "boom" ]))
        Assert.That(collect(Cmd.OfFunc.perform succeed 1 string), Is.EqualTo([ "2" ]))
        Assert.That(collect(Cmd.OfFunc.perform fail 1 string), Is.Empty)
        Assert.That(collect(Cmd.OfFunc.attempt ignore 1 (fun ex -> ex.Message)), Is.Empty)
        Assert.That(collect(Cmd.OfFunc.attempt (fail >> ignore) 1 (fun ex -> ex.Message)), Is.EqualTo([ "boom" ]))

    [<Test>]
    member _.``Cmd.OfAsyncImmediate maps success and error``() =
        let error (ex: exn) = ex.Message

        Assert.That(collect(Cmd.OfAsyncImmediate.either succeedAsync 1 string error), Is.EqualTo([ "2" ]))
        Assert.That(collect(Cmd.OfAsyncImmediate.either failAsync 1 string error), Is.EqualTo([ "boom" ]))
        Assert.That(collect(Cmd.OfAsyncImmediate.perform succeedAsync 1 string), Is.EqualTo([ "2" ]))
        Assert.That(collect(Cmd.OfAsyncImmediate.perform failAsync 1 string), Is.Empty)
        Assert.That(collect(Cmd.OfAsyncImmediate.attempt succeedAsync 1 error), Is.Empty)
        Assert.That(collect(Cmd.OfAsyncImmediate.attempt failAsync 1 error), Is.EqualTo([ "boom" ]))

    [<Test>]
    member _.``Cmd.OfAsyncWith.performOption only dispatches Some``() =
        let run result =
            Cmd.OfAsyncWith.performOption Async.StartImmediate (fun () -> async { return result }) () string
            |> collect

        Assert.That(run(Some 1), Is.EqualTo([ "1" ]))
        Assert.That(run None, Is.Empty)

    [<Test>]
    member _.``Cmd.OfTask maps success and error``() =
        task {
            let succeed value = Task.FromResult(value + 1)

            let failTask (_: int) =
                Task.FromException<int>(InvalidOperationException "boom")

            let error (ex: exn) = ex.Message

            let! success = firstMessage(Cmd.OfTask.either succeed 1 string error)
            let! failure = firstMessage(Cmd.OfTask.either failTask 1 string error)
            let! performed = firstMessage(Cmd.OfTask.perform succeed 1 string)

            let failUnit (_: int) =
                Task.FromException<unit>(InvalidOperationException "boom")

            let! attempted = firstMessage(Cmd.OfTask.attempt failUnit 1 error)

            Assert.That([ success; failure; performed; attempted ], Is.EqualTo([ "2"; "boom"; "2"; "boom" ]))
        }
