using System;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-RD-21): the server applied the CreateConnection capabilities (message version 4)
    // before checking the target node, so a rejected CreateConnection still switched the connection, and it accepted
    // CreateConnection again on a live connection and replaced the connection's remote NodeID
    public static class CreateConnectionNodeCheckTest
    {
        static async Task<int> ReadVersion(RawStreamClient c)
        {
            var b = new byte[10];
            int n = 0;
            using (var cancel = new CancellationTokenSource(5000))
            {
                while (n < 10)
                {
                    int r = await c.stream.ReadAsync(b, n, 10 - n, cancel.Token);
                    if (r == 0) throw new Exception("closed");
                    n += r;
                }
            }
            return BitConverter.ToUInt16(b, 8);
        }

        public static async Task TestCreateConnectionNodeCheck()
        {
            var node = new RobotRaconteurNode();
            node.NodeID = NodeID.NewUniqueID();
            try
            {
                var t = new TcpTransport(node);
                t.StartServer(0);
                node.RegisterTransport(t);

                using (var c = await RawStreamClient.Connect(t))
                {
                    // For another node, offering message version 4: rejected, and the connection stays at version 2
                    var m = c.NewMessage(MessageEntryType.StreamOp, "CreateConnection", "", 0, 0, NodeID.NewUniqueID());
                    m.entries[0].AddElement("capabilities", new uint[] {
                        (uint)TransportCapabilityCode.Message2BasicPage | (uint)TransportCapabilityCode.Message2BasicEnable,
                        (uint)TransportCapabilityCode.Message4BasicPage | (uint)TransportCapabilityCode.Message4BasicEnable });
                    await c.Send(m);
                    RRAssert.AreEqual(await ReadVersion(c), 2);
                    var rest = new byte[65536];
                    await c.stream.ReadAsync(rest, 0, rest.Length);
                    await c.Send(c.NewMessage(MessageEntryType.ConnectionTest, ""));
                    RRAssert.AreEqual(await ReadVersion(c), 2);
                }

                using (var c = await RawStreamClient.Connect(t))
                {
                    var r = await c.CreateConnection();
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.None);
                    // The same client may send it again; another node may not take over the connection
                    r = await c.CreateConnection();
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.None);
                    var m = c.NewMessage(MessageEntryType.StreamOp, "CreateConnection");
                    m.header.SenderNodeID = NodeID.NewUniqueID();
                    await c.Send(m);
                    r = await c.Receive();
                    RRAssert.AreEqual(r.entries[0].Error, MessageErrorType.NodeNotFound);
                }
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("CreateConnectionNodeCheckTest.TestCreateConnectionNodeCheck passed");
        }
    }
}
