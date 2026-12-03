using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSubTest.Wires
{
    public static class SubscriptionUpdateFilterTest
    {
        public static async Task TestUpdateServiceByTypeDisconnectsFiltered()
        {
            // UpdateServiceByType with a filter that excludes a connected service must disconnect it
            var cancel = new CancellationTokenSource(30000);
            var clientNode = new RobotRaconteurNode();
            var clientNodeSetup = new RobotRaconteurNodeSetup(clientNode, null, true, null, 0, testservice_impl.intra_client_flags);
            using (var server1 = new TestServiceImpl("server1", new NodeID("9d2e64a1-6f43-4a77-a2f7-0f0a8d1c5b33")))
            using (clientNodeSetup)
            {
                var types = new string[] { "experimental.wire_sub_test.testobj" };
                var sub = clientNode.SubscribeServiceByType(types);
                await sub.GetDefaultClientWait<object>(cancel.Token);
                RRAssert.AreEqual(sub.GetConnectedClients().Count, 1);

                var filter = new ServiceSubscriptionFilter();
                var n = new ServiceSubscriptionFilterNode();
                n.NodeName = "no_such_node";
                filter.Nodes = new ServiceSubscriptionFilterNode[] { n };
                sub.UpdateServiceByType(types, filter);

                var sw = Stopwatch.StartNew();
                while (sub.GetConnectedClients().Count != 0 && sw.ElapsedMilliseconds < 10000)
                {
                    await Task.Delay(10);
                }
                RRAssert.AreEqual(sub.GetConnectedClients().Count, 0);
                sub.Close();
            }
            Console.WriteLine("SubscriptionUpdateFilterTest.TestUpdateServiceByTypeDisconnectsFiltered passed");
        }

        public static async Task TestUpdateServiceByTypeKeepsMatchingClient()
        {
            // UpdateServiceByType marked every client for removal, including those that still match: a matching
            // client that then disconnected was removed and not reconnected (Core CORE-T6-D19)
            var cancel = new CancellationTokenSource(30000);
            var clientNode = new RobotRaconteurNode();
            var clientNodeSetup = new RobotRaconteurNodeSetup(clientNode, null, true, null, 0, testservice_impl.intra_client_flags);
            using (var server1 = new TestServiceImpl("server1", new NodeID("9d2e64a1-6f43-4a77-a2f7-0f0a8d1c5b33")))
            using (clientNodeSetup)
            {
                var types = new string[] { "experimental.wire_sub_test.testobj" };
                var sub = clientNode.SubscribeServiceByType(types);
                var c1 = await sub.GetDefaultClientWait<object>(cancel.Token);

                sub.UpdateServiceByType(types, null);
                await Task.Delay(1000);
                RRAssert.AreEqual(sub.GetConnectedClients().Count, 1);

                await clientNode.DisconnectService(c1);

                var sw = Stopwatch.StartNew();
                bool reconnected = false;
                while (sw.ElapsedMilliseconds < 15000)
                {
                    var clients = sub.GetConnectedClients();
                    if (clients.Count == 1 && !ReferenceEquals(clients.Values.First(), c1))
                    {
                        reconnected = true;
                        break;
                    }
                    await Task.Delay(50);
                }
                RRAssert.IsTrue(reconnected);
                sub.Close();
            }
            Console.WriteLine("SubscriptionUpdateFilterTest.TestUpdateServiceByTypeKeepsMatchingClient passed");
        }

        public static async Task TestUpdateServiceByTypeConnectsNewMatch()
        {
            // UpdateServiceByType scheduled the update of the detected services once per connected client: with no
            // client, a detected service that now matches was not connected until discovery next changed
            var cancel = new CancellationTokenSource(30000);
            var clientNode = new RobotRaconteurNode();
            var clientNodeSetup = new RobotRaconteurNodeSetup(clientNode, null, true, null, 0, testservice_impl.intra_client_flags);
            using (var server1 = new TestServiceImpl("server1", new NodeID("9d2e64a1-6f43-4a77-a2f7-0f0a8d1c5b33")))
            using (clientNodeSetup)
            {
                var sub = clientNode.SubscribeServiceByType(new string[] { "experimental.wire_sub_test.no_such_obj" });
                await Task.Delay(2000);
                RRAssert.AreEqual(sub.GetConnectedClients().Count, 0);

                sub.UpdateServiceByType(new string[] { "experimental.wire_sub_test.testobj" }, null);

                var sw = Stopwatch.StartNew();
                while (sub.GetConnectedClients().Count == 0 && sw.ElapsedMilliseconds < 10000)
                {
                    await Task.Delay(50);
                }
                RRAssert.AreEqual(sub.GetConnectedClients().Count, 1);
                sub.Close();
            }
            Console.WriteLine("SubscriptionUpdateFilterTest.TestUpdateServiceByTypeConnectsNewMatch passed");
        }
    }
}
