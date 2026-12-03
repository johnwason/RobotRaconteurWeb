using System;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: an exception thrown by a periodic WallTimer handler escaped the PeriodicTask loop, so the
    // timer never fired again while IsRunning still reported true. Core logs the exception and keeps the timer running
    public static class PeriodicTimerExceptionTest
    {
        public static async Task TestPeriodicTimerSurvivesHandlerException()
        {
            var node = new RobotRaconteurNode();
            try
            {
                int fired = 0;
                var timer = new WallTimer(50, ev =>
                {
                    if (Interlocked.Increment(ref fired) == 1)
                    {
                        throw new InvalidOperationException("handler failure");
                    }
                }, false, node);
                timer.Start();
                await Task.Delay(1000);
                RRAssert.IsTrue(timer.IsRunning);
                RRAssert.IsTrue(Volatile.Read(ref fired) >= 3);
                timer.Stop();
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("PeriodicTimerExceptionTest.TestPeriodicTimerSurvivesHandlerException passed");
        }
    }
}
