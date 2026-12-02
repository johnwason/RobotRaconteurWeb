using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-RD-4): a connection takes one client endpoint. A second ConnectClient on the same
    // connection was answered by SpecialRequest, which created and registered a ServerEndpoint, before the transport
    // saw that the connection already had an endpoint and closed it. The new endpoint stayed in the node and the
    // service until the endpoint inactivity timeout (10 minutes), unauthenticated and outside any limit. Messages are
    // processed concurrently, so two ConnectClients sent together both reached SpecialRequest; a ConnectClient with
    // both endpoints 0 also passes the connection's endpoint check.
    public static class ConnectClientOnceTest
    {
        public static async Task RunTestConnectClientOnce()
        {
            var node = new RobotRaconteurNode();
            node.NodeID = NodeID.NewUniqueID();
            try
            {
                var t = new TcpTransport(node);
                t.StartServer(0);
                node.RegisterTransport(t);
                var ctx = node.GetService("RobotRaconteurServiceIndex");
                int connected = 0;
                ctx.ServerServiceListener += (c, ev, p) =>
                {
                    if (ev == ServerServiceListenerEventType.ClientConnected) Interlocked.Increment(ref connected);
                };

                // Two ConnectClients in one write
                using (var c = await RawStreamClient.Connect(t))
                {
                    var r = await c.CreateConnection();
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.None);
                    await c.Send(c.NewMessage(MessageEntryType.ConnectClient, "", "RobotRaconteurServiceIndex", 1234, 0, node.NodeID),
                                 c.NewMessage(MessageEntryType.ConnectClient, "", "RobotRaconteurServiceIndex", 1234, 0, node.NodeID));
                    // The second is refused (error reply, or the connection is closed)
                    await c.WaitClosed(2000);
                }
                await Task.Delay(200);
                RRAssert.AreEqual(Volatile.Read(ref connected), 1);

                // A second ConnectClient with both endpoints 0 after the first has been answered
                using (var c = await RawStreamClient.Connect(t))
                {
                    await c.CreateConnection();
                    await c.Send(c.NewMessage(MessageEntryType.ConnectClient, "", "RobotRaconteurServiceIndex", 1235, 0, node.NodeID));
                    var r = await c.Receive();
                    RRAssert.AreEqual(r.entries[0].EntryType, MessageEntryType.ConnectClientRet);
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.None);
                    await c.Send(c.NewMessage(MessageEntryType.ConnectClient, "", "RobotRaconteurServiceIndex", 0, 0, node.NodeID));
                    await c.WaitClosed(2000);
                }
                await Task.Delay(200);
                RRAssert.AreEqual(Volatile.Read(ref connected), 2);
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("ConnectClientOnceTest.RunTestConnectClientOnce passed");
        }
    }
}
