using System;
using System.Threading.Tasks;
using com.robotraconteur.testing.TestService1;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: a second WireClient.Connect threw "Already connected" inside the try, and its catch cleared the
    // live connection. The first connection stopped receiving values and a third Connect succeeded
    public static class WireClientDoubleConnectTest
    {
        public static async Task RunTestDoubleConnectKeepsConnection()
        {
            using (var nodes = new TestNodeConfig("testprog", false, false, true))
            {
                var r = (testroot)await nodes.client_node.ConnectService(nodes.GetServiceUrl("RobotRaconteurTestService"));

                var c1 = await r.w1.Connect();
                await RRAssert.ThrowsExceptionAsync<InvalidOperationException>(async () => await r.w1.Connect());
                await RRAssert.ThrowsExceptionAsync<InvalidOperationException>(async () => await r.w1.Connect());

                // The first connection is still the active one: the service echoes the out value back to it
                c1.OutValue = new double[] { 42.0 };
                RRAssert.IsTrue(await c1.WaitInValueValid(5000));
                RRAssert.AreEqual(c1.InValue[0], 42.0);

                await c1.Close();
                await nodes.client_node.DisconnectService(r);
            }
            Console.WriteLine("WireClientDoubleConnectTest.RunTestDoubleConnectKeepsConnection passed");
        }
    }
}
