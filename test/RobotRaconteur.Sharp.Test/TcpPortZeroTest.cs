using System;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-SS-4): StartServer(0) bound the IPv4 and IPv6 listeners separately with port 0, so
    // they listened on different ports
    public static class TcpPortZeroTest
    {
        public static void TestPortZeroSamePort()
        {
            var node = new RobotRaconteurNode();
            try
            {
                var t = new TcpTransport(node);
                t.StartServer(0);
                node.RegisterTransport(t);
                var ports = t.ServerListenUrls.Select(x => TransportUtil.ParseConnectionUrl(x + "&service=x").port).Distinct().ToArray();
                Console.WriteLine("TcpPortZeroTest urls: " + string.Join(" ", t.ServerListenUrls));
                RRAssert.AreEqual(ports.Length, 1);
                RRAssert.IsTrue(ports[0] != 0);
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("TcpPortZeroTest.TestPortZeroSamePort passed");
        }
    }
}
