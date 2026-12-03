using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-RD-49): IsConnected threw "Subscription not found" for an unknown name; its null
    // check was dead. It returns false, as IsEnabled does
    public static class SubscriptionManagerIsConnectedTest
    {
        public static void TestIsConnectedUnknownName()
        {
            var node = new RobotRaconteurNode();
            try
            {
                var m = new ServiceSubscriptionManager(node);
                RRAssert.IsFalse(m.IsConnected("nope"));
                RRAssert.IsFalse(m.IsEnabled("nope"));
                m.Close();
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("SubscriptionManagerIsConnectedTest.TestIsConnectedUnknownName passed");
        }
    }
}
