using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: IPNodeDiscovery never assigned last_request_send_time, so a discovery request made while a
    // request burst was running was dropped. Core stamps the request and, when the burst ends within a second of
    // it, sends a follow-up burst of 3 requests after 5 s. The Sharp follow-up timer was 5 ms with count 0, so it
    // would have spun for a second instead. The sent packets cannot be observed offline (they are broadcast), so
    // the test checks the timer state through reflection
    public static class DiscoveryRequestFollowupTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        static async Task<bool> WaitFor(Func<bool> f, int timeout_ms)
        {
            var end = DateTime.UtcNow.AddMilliseconds(timeout_ms);
            while (!f())
            {
                if (DateTime.UtcNow > end) return false;
                await Task.Delay(20).ConfigureAwait(false);
            }
            return true;
        }

        public static async Task TestDiscoveryRequestFollowup()
        {
            var node = new RobotRaconteurNode();
            node.NodeID = NodeID.NewUniqueID();
            var t = new TcpTransport(node);
            node.RegisterTransport(t);
            try
            {
                t.EnableNodeDiscoveryListening(IPNodeDiscoveryFlags.IPv4Broadcast);
                object disc = typeof(TcpTransport).GetField("node_discovery", F).GetValue(t);
                var dt = disc.GetType();
                var timer_f = dt.GetField("discovery_request_timer", F);
                var last_f = dt.GetField("last_request_send_time", F);
                var handle_m = dt.GetMethod("HandleRequestTimer", F);
                Func<object> timer = () =>
                {
                    lock (disc)
                    {
                        return timer_f.GetValue(disc);
                    }
                };

                // Enabling listening starts a burst; a request during the burst is stamped
                RRAssert.IsTrue(timer() != null);
                t.SendDiscoveryRequest();
                DateTime last;
                lock (disc)
                {
                    last = (DateTime)last_f.GetValue(disc);
                }
                RRAssert.IsTrue((DateTime.UtcNow - last) < TimeSpan.FromSeconds(2));

                // Let the bursts finish
                RRAssert.IsTrue(await WaitFor(() => timer() == null, 20000));

                // End of a burst (count 1 -> 0) with a request in its last second: one follow-up timer, due in 5 s
                lock (disc)
                {
                    last_f.SetValue(disc, DateTime.UtcNow);
                }
                handle_m.Invoke(disc, new object[] { 1 });
                RRAssert.IsTrue(await WaitFor(() => timer() != null, 5000));
                var followup = timer();
                var end = DateTime.UtcNow.AddMilliseconds(3500);
                while (DateTime.UtcNow < end)
                {
                    RRAssert.IsTrue(ReferenceEquals(timer(), followup));
                    await Task.Delay(50).ConfigureAwait(false);
                }

                // The follow-up burst runs and then stops
                RRAssert.IsTrue(await WaitFor(() => timer() == null, 15000));
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("DiscoveryRequestFollowupTest.TestDiscoveryRequestFollowup passed");
        }
    }
}
