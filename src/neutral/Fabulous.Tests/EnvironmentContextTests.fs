namespace Fabulous.Tests

open Fabulous
open NUnit.Framework

[<TestFixture>]
type ``EnvironmentContext tests``() =
    [<TestCase("theme")>]
    [<TestCase("theme{dark}")>]
    member _.``Set logs the context id, key and value``(name: string) =
        let messages = ResizeArray<string>()

        let logger =
            { Log = fun (_, message) -> messages.Add(message)
              MinLogLevel = LogLevel.Debug }

        let context = new EnvironmentContext(logger)
        let key = EnvironmentKey<int>(name)

        context.Set(key, 42)

        Assert.AreEqual($"EnvironmentContext '{context.Id}' set value '{name}' to '42'", messages[messages.Count - 1])
        Assert.AreEqual(42, context.Get(key))
