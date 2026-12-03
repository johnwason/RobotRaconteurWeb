using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: a service client whose transport connection closed without DisconnectClient (process killed,
    // network lost, or a peer that only connects) stayed in the node and the service until the endpoint inactivity
    // timeout (10 minutes): ClientDisconnected was not reported and its session and locks stayed. Core removes the
    // endpoint when its connection closes.
    public static class EndpointRemovedOnCloseTest
    {
        public static async Task RunTestEndpointRemovedOnClose()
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
                int disconnected = 0;
                ctx.ServerServiceListener += (c, ev, p) =>
                {
                    if (ev == ServerServiceListenerEventType.ClientConnected) Interlocked.Increment(ref connected);
                    if (ev == ServerServiceListenerEventType.ClientDisconnected) Interlocked.Increment(ref disconnected);
                };

                using (var c = await RawStreamClient.Connect(t))
                {
                    await c.CreateConnection();
                    await c.Send(c.NewMessage(MessageEntryType.ConnectClient, "", "RobotRaconteurServiceIndex", 1234, 0, node.NodeID));
                    var r = await c.Receive();
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.None);
                }

                var end = DateTime.UtcNow.AddSeconds(10);
                while (Volatile.Read(ref disconnected) == 0 && DateTime.UtcNow < end)
                {
                    await Task.Delay(50);
                }
                RRAssert.AreEqual(Volatile.Read(ref connected), 1);
                RRAssert.AreEqual(Volatile.Read(ref disconnected), 1);

                // A client that disconnects properly is reported once, not again when its connection closes
                var client_node = new RobotRaconteurNode();
                try
                {
                    var ct = new TcpTransport(client_node);
                    client_node.RegisterTransport(ct);
                    var url = t.ServerListenUrls.First(x => !x.Contains("[")) + "&service=RobotRaconteurServiceIndex";
                    var stub = await client_node.ConnectService(url);
                    await client_node.DisconnectService(stub);
                }
                finally
                {
                    client_node.Shutdown();
                }
                await Task.Delay(1000);
                RRAssert.AreEqual(Volatile.Read(ref connected), 2);
                RRAssert.AreEqual(Volatile.Read(ref disconnected), 2);
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("EndpointRemovedOnCloseTest.RunTestEndpointRemovedOnClose passed");
        }
    }
}
