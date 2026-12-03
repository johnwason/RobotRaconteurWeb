using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-FS-15): an out-of-range --robotraconteur-tcp-port was cast to ushort without a
    // check, so 70000 listened on port 4464 and -1 on 65535
    public static class NodeSetupTcpPortRangeTest
    {
        public static void TestTcpPortOutOfRange()
        {
            foreach (var port in new string[] { "70000", "-1" })
            {
                var node = new RobotRaconteurNode();
                bool threw = false;
                try
                {
                    using (new RobotRaconteurNodeSetup(node, new ServiceFactory[0], false, "porttest", 0,
                        RobotRaconteurNodeSetupFlags.EnableTcpTransport | RobotRaconteurNodeSetupFlags.TcpTransportStartServer,
                        RobotRaconteurNodeSetupFlags.TcpPortOverride, new string[] { "--robotraconteur-tcp-port=" + port }))
                    {
                    }
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                finally
                {
                    node.Shutdown();
                }
                RRAssert.IsTrue(threw);
            }
            Console.WriteLine("NodeSetupTcpPortRangeTest.TestTcpPortOutOfRange passed");
        }
    }
}
