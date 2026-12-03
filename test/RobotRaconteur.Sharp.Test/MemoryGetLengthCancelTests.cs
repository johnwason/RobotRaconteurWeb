using System;
using System.Threading;
using System.Threading.Tasks;
using com.robotraconteur.testing.TestService1;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: ArrayMemoryClient (and the pod and namedarray clients) GetLength dropped its CancellationToken,
    // so the request could not be cancelled
    public static class MemoryGetLengthCancelTests
    {
        public static async Task RunTestGetLengthCancel()
        {
            using (var nodes = new TestNodeConfig("testprog", false, false, true))
            {
                var r = (testroot)await nodes.client_node.ConnectService(nodes.GetServiceUrl("RobotRaconteurTestService"));

                var cancelled = new CancellationTokenSource();
                cancelled.Cancel();
                await RRAssert.ThrowsExceptionAsync<OperationCanceledException>(async () => await r.m1.GetLength(cancelled.Token));

                RRAssert.AreEqual(await r.m1.GetLength(), 100UL);
                await nodes.client_node.DisconnectService(r);
            }
            Console.WriteLine("MemoryGetLengthCancelTests.RunTestGetLengthCancel passed");
        }
    }
}
