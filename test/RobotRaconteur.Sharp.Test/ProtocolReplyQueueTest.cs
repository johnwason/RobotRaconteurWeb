using System;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-HS-2): a peer has at most one protocol request (StreamOp, EndpointCheckCapability)
    // outstanding, it waits for the reply before it sends the next. A peer that kept sending EndpointCheckCapability
    // without reading made the node queue one reply per request (the member name is echoed), so the send queue and
    // memory grew for as long as it kept sending. The node must close such a connection.
    public static class ProtocolReplyQueueTest
    {
        public static async Task RunTestProtocolReplyOneAtATime()
        {
            var node = new RobotRaconteurNode();
            node.NodeID = NodeID.NewUniqueID();
            try
            {
                var t = new TcpTransport(node);
                t.StartServer(0);
                node.RegisterTransport(t);

                using (var c = await RawStreamClient.Connect(t, 4096))
                {
                    var r = await c.CreateConnection();
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.None);
                    await c.Send(c.NewMessage(MessageEntryType.ConnectClient, "", "RobotRaconteurServiceIndex", 1234, 0, node.NodeID));
                    r = await c.Receive();
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.None);
                    uint server_ep = r.header.SenderEndpoint;

                    var req = c.NewMessage(MessageEntryType.EndpointCheckCapability, new string('a', 4000), "", 1234, server_ep, node.NodeID);
                    var data = RawStreamClient.Serialize(req);

                    // Flood without reading (about 12 MB of replies, more than the socket buffers hold); the writes stop when
                    // the server stops reading or closes
                    var flood = Task.Run(async () =>
                    {
                        try
                        {
                            for (int i = 0; i < 3000; i++)
                            {
                                await c.stream.WriteAsync(data, 0, data.Length);
                            }
                        }
                        catch (Exception) { }
                    });
                    await Task.WhenAny(flood, Task.Delay(15000));

                    RRAssert.IsTrue(await c.WaitClosed(5000));
                }
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("ProtocolReplyQueueTest.RunTestProtocolReplyOneAtATime passed");
        }
    }
}
