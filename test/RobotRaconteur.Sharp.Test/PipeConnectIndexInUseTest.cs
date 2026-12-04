using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using experimental.pipe_sub_test;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSubTest.Pipes
{
    public static class PipeConnectIndexInUseTest
    {
        // Regression test: when the service returned a pipe index the client already had connected, PipeClient.Connect
        // threw the .NET ArgumentException from Dictionary.Add. Core throws ProtocolException("Pipe index already in
        // use"). A misbehaving service is emulated by removing the index from the service's endpoint table
        public static async Task TestPipeConnectIndexInUse()
        {
            var server_id = new NodeID("5c3e9a17-0b4d-4f62-8a1e-7d29c6b0e3f5");
            var client_node = new RobotRaconteurNode();
            using (var client_setup = new RobotRaconteurNodeSetup(client_node, null, true, null, 0, testservice_impl.intra_client_flags))
            using (var server = new TestServiceImpl("server1", server_id))
            {
                var cancel = new CancellationTokenSource(10000);
                var c = (testobj)await client_node.ConnectService("rr+intra:///?nodeid=" + server_id.ToString("D") + "&service=test_service", cancel: cancel.Token);

                var ep1 = await c.testpipe2.Connect(5, cancel.Token);
                RRAssert.AreEqual(ep1.Index, 5);

                var server_pipe = server.obj.testpipe2;
                var f = server_pipe.GetType().GetField("pipeendpoints", BindingFlags.Instance | BindingFlags.NonPublic);
                var l = server_pipe.GetType().GetField("pipeendpointlock", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(server_pipe);
                lock (l)
                {
                    foreach (IDictionary d in ((IDictionary)f.GetValue(server_pipe)).Values)
                    {
                        d.Remove(5);
                    }
                }

                bool threw_protocol = false;
                try
                {
                    await c.testpipe2.Connect(5, cancel.Token);
                }
                catch (ProtocolException)
                {
                    threw_protocol = true;
                }
                RRAssert.IsTrue(threw_protocol);

                // The first endpoint is still registered on the client
                var cf = c.testpipe2.GetType().GetField("pipeendpoints", BindingFlags.Instance | BindingFlags.NonPublic);
                var client_eps = (IDictionary)cf.GetValue(c.testpipe2);
                RRAssert.IsTrue(ReferenceEquals(client_eps[5], ep1));

                await client_node.DisconnectService(c);
            }
            Console.WriteLine("PipeConnectIndexInUseTest.TestPipeConnectIndexInUse passed");
        }
    }
}
