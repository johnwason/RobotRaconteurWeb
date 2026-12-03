using System;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: PipeSubscription.Close never set the closed flag that TryReceivePacketWait checks, so a wait
    // pending at Close, or started after it, threw TaskCanceledException instead of returning false (as Core and
    // WireSubscription.WaitInValueValid do)
    public static class PipeSubscriptionCloseWaitTest
    {
        public static async Task TestCloseEndsTryReceivePacketWait()
        {
            var node = new RobotRaconteurNode();
            try
            {
                node.RegisterTransport(new TcpTransport(node));
                var sub = node.SubscribeService(new string[] { "rr+tcp://127.0.0.1:1/?service=nothing" });
                var p1 = sub.SubscribePipe<double>("p1");
                var t1 = p1.TryReceivePacketWait(-1);
                await Task.Delay(200);

                p1.Close();
                RRAssert.IsTrue(await Task.WhenAny(t1, Task.Delay(5000)) == t1);
                RRAssert.IsFalse((await t1).Item1);

                // A wait started after Close returns at once
                var t2 = p1.TryReceivePacketWait(-1);
                RRAssert.IsTrue(await Task.WhenAny(t2, Task.Delay(5000)) == t2);
                RRAssert.IsFalse((await t2).Item1);

                sub.Close();
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("PipeSubscriptionCloseWaitTest.TestCloseEndsTryReceivePacketWait passed");
        }
    }
}
