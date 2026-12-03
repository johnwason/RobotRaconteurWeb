using System;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-RA-5 class): a oneshot WallTimer run read the timer's current CancellationTokenSource
    // after its delay, so after Stop() and Start() the stopped run fired early (one period after the first Start) and
    // cancelled the restarted run
    public static class OneshotTimerRestartTest
    {
        public static async Task TestOneshotStopStart()
        {
            var node = new RobotRaconteurNode();
            try
            {
                int fired = 0;
                var timer = new WallTimer(1000, ev => Interlocked.Increment(ref fired), true, node);
                timer.Start();
                await Task.Delay(500);
                timer.Stop();
                timer.Start();
                await Task.Delay(750);
                // The first run would have fired 500 ms after the restart
                RRAssert.AreEqual(Volatile.Read(ref fired), 0);
                await Task.Delay(750);
                RRAssert.AreEqual(Volatile.Read(ref fired), 1);
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("OneshotTimerRestartTest.TestOneshotStopStart passed");
        }
    }
}
