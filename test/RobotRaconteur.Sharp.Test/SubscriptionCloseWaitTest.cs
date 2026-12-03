using System;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-LT-16): ServiceSubscription.Close did not wake GetDefaultClientWait, so a wait with no
    // timeout (the default cancellation token) never returned after the subscription was closed
    public static class SubscriptionCloseWaitTest
    {
        public static async Task TestCloseWakesGetDefaultClientWait()
        {
            var node = new RobotRaconteurNode();
            try
            {
                node.RegisterTransport(new TcpTransport(node));
                var sub = node.SubscribeService(new string[] { "rr+tcp://127.0.0.1:1/?service=nothing" });
                var wait = sub.GetDefaultClientWait<object>();
                var try_wait = sub.TryGetDefaultClientWait<object>();
                await Task.Delay(200);
                sub.Close();
                RRAssert.IsTrue(await Task.WhenAny(wait, Task.Delay(5000)) == wait);
                RRAssert.IsTrue(wait.IsFaulted);
                RRAssert.IsTrue(await Task.WhenAny(try_wait, Task.Delay(5000)) == try_wait);
                RRAssert.IsFalse(try_wait.Result.Item1);

                // A wait that starts after Close does not block either
                var wait2 = sub.GetDefaultClientWait<object>();
                RRAssert.IsTrue(await Task.WhenAny(wait2, Task.Delay(5000)) == wait2);
                RRAssert.IsTrue(wait2.IsFaulted);
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("SubscriptionCloseWaitTest.TestCloseWakesGetDefaultClientWait passed");
        }
    }
}
