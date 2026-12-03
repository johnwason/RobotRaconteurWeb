using System;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-LT-14): WireSubscription.Close only cancelled its token; it did not mark the
    // subscription closed or wake WaitInValueValid, so WaitInValueValid(-1) never returned after the wire subscription
    // or its service subscription was closed (or the node shut down)
    public static class WireSubscriptionCloseWaitTest
    {
        public static async Task TestCloseWakesWaitInValueValid()
        {
            var node = new RobotRaconteurNode();
            try
            {
                node.RegisterTransport(new TcpTransport(node));
                var sub = node.SubscribeService(new string[] { "rr+tcp://127.0.0.1:1/?service=nothing" });
                var w1 = sub.SubscribeWire<double>("w1");
                var w2 = sub.SubscribeWire<double>("w2");
                var t1 = w1.WaitInValueValid();
                var t2 = w2.WaitInValueValid();
                await Task.Delay(200);

                w1.Close();
                RRAssert.IsTrue(await Task.WhenAny(t1, Task.Delay(5000)) == t1);
                RRAssert.IsFalse(t1.Result);

                // Closing the service subscription closes its wire subscriptions
                sub.Close();
                RRAssert.IsTrue(await Task.WhenAny(t2, Task.Delay(5000)) == t2);
                RRAssert.IsFalse(t2.Result);
                RRAssert.IsFalse(await w2.WaitInValueValid());
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("WireSubscriptionCloseWaitTest.TestCloseWakesWaitInValueValid passed");
        }
    }
}
