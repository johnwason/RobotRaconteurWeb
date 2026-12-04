using System;
using System.Threading;
using System.Threading.Tasks;
using experimental.wire_sub_test;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSubTest.Wires
{
    public static class WireUnicastValueNotSetTest
    {
        // WireUnicastReceiver.GetInValue and the PeekOutValue request handler threw InvalidOperationException when no
        // value was set; Core and the WireConnection getters throw ValueNotSetException
        public static async Task TestWireUnicastValueNotSet()
        {
            var server_id = new NodeID("2f6a0d1c-7e4b-4c39-9b8e-5d1a3c7f0b62");
            var client_node = new RobotRaconteurNode();
            using (var client_node_setup = new RobotRaconteurNodeSetup(client_node, null, true, null, 0, testservice_impl.intra_client_flags))
            using (var server = new TestServiceImpl("server1", server_id))
            {
                var cancel = new CancellationTokenSource(10000);
                var c = (testobj)await client_node.ConnectService("rr+intra:///?nodeid=" + server_id.ToString("D") + "&service=test_service", cancel: cancel.Token);

                // Service side, no value received yet
                bool threw = false;
                try
                {
                    server.obj.TestWire2.GetInValue(out var ts, out var ep);
                }
                catch (ValueNotSetException)
                {
                    threw = true;
                }
                RRAssert.IsTrue(threw);

                // Client peek, sent to the service as a WirePeekOutValueReq
                threw = false;
                try
                {
                    await c.testwire2.PeekOutValue(cancel.Token);
                }
                catch (ValueNotSetException)
                {
                    threw = true;
                }
                RRAssert.IsTrue(threw);

                // Still works once a value is set
                await c.testwire2.PokeOutValue(7.0, cancel.Token);
                RRAssert.AreEqual(server.obj.TestWire2.GetInValue(out var ts2, out var ep2), 7.0);
                RRAssert.AreEqual((await c.testwire2.PeekOutValue(cancel.Token)).Item1, 7.0);

                await client_node.DisconnectService(c);
            }
            Console.WriteLine("WireUnicastValueNotSetTest.TestWireUnicastValueNotSet passed");
        }
    }
}
