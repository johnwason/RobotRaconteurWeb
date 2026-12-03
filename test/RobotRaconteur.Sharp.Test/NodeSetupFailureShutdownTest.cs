using System;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-LT-4): when DoSetup threw (here the TCP port is in use), the constructor threw with
    // the local transport and the rest of what DoSetup had started still running, and no instance to Dispose
    public static class NodeSetupFailureShutdownTest
    {
        public static void TestNodeShutDownWhenSetupFails()
        {
            var l4 = new TcpListener(IPAddress.Any, 0);
            l4.Start();
            int port = ((IPEndPoint)l4.LocalEndpoint).Port;
            TcpListener l6 = null;
            try
            {
                l6 = new TcpListener(IPAddress.IPv6Any, port);
                l6.Server.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only, true);
                l6.Start();
            }
            catch (Exception)
            {
                l6 = null;
            }

            var node = new RobotRaconteurNode();
            bool threw = false;
            try
            {
                using (new RobotRaconteurNodeSetup(node, new ServiceFactory[0], false, "nodesetupfailtest", (ushort)port,
                    RobotRaconteurNodeSetupFlags.EnableIntraTransport | RobotRaconteurNodeSetupFlags.IntraTransportStartServer
                    | RobotRaconteurNodeSetupFlags.EnableTcpTransport | RobotRaconteurNodeSetupFlags.TcpTransportStartServer))
                {
                }
            }
            catch (Exception)
            {
                threw = true;
            }
            var token = (CancellationTokenSource)typeof(RobotRaconteurNode)
                .GetField("shutdown_token", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(node);
            bool shut_down = token.IsCancellationRequested;
            node.Shutdown();
            l4.Stop();
            l6?.Stop();
            RRAssert.IsTrue(threw);
            RRAssert.IsTrue(shut_down);
            Console.WriteLine("NodeSetupFailureShutdownTest.TestNodeShutDownWhenSetupFails passed");
        }
    }
}
