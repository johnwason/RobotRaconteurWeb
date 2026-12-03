using System;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-RD-46): ServiceSubscriptionManager.Init created (and started) each subscription
    // before adding it, so a duplicate name threw from Dictionary.Add with the new subscription already running and
    // unreachable from the manager, and the entries before it added
    public static class SubscriptionManagerInitDuplicateTest
    {
        public static void TestInitDuplicateName()
        {
            var node = new RobotRaconteurNode();
            try
            {
                var t = new TcpTransport(node);
                node.RegisterTransport(t);
                var m = new ServiceSubscriptionManager(node);
                ServiceSubscriptionManagerDetails D(string name) => new ServiceSubscriptionManagerDetails()
                {
                    Name = name,
                    ConnectionMethod = ServiceSubscriptionManagerConnectionMethod.Url,
                    Urls = new string[] { "rr+tcp://127.0.0.1:1/?service=nothing" },
                    Enabled = true
                };
                bool threw = false;
                try
                {
                    m.Init(new ServiceSubscriptionManagerDetails[] { D("a"), D("b"), D("a") });
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                RRAssert.IsTrue(threw);
                RRAssert.AreEqual(m.SubscriptionNames.Length, 0);
                m.Close();
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("SubscriptionManagerInitDuplicateTest.TestInitDuplicateName passed");
        }
    }
}
