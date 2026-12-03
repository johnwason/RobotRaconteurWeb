using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using com.robotraconteur.testing.TestService3;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-UA-8): CallGeneratorNext refreshed the generator, and for a close/abort request
    // scheduled it for destruction, before checking that the request came from the client that owns it. Another client
    // of the same object got "Invalid generator" but had already scheduled the owner's generator for destruction.
    public static class GeneratorOwnerTest
    {
        public static async Task TestGeneratorOwnerCheckedFirst()
        {
            using (var nodes = new TestNodeConfig("testprog", false, false, true))
            {
                var ctx = nodes.node.RegisterService("gen_owner1", "com.robotraconteur.testing.TestService3", new testroot3_impl());
                var a = (testroot3)await nodes.client_node.ConnectService(nodes.GetServiceUrl("gen_owner1"));
                var b = (testroot3)await nodes.client_node.ConnectService(nodes.GetServiceUrl("gen_owner1"));

                var ga = await a.gen_func1();
                await ga.Next();

                var skels = (Dictionary<string, ServiceSkel>)typeof(ServerContext)
                    .GetField("skels", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ctx);
                ServiceSkel root;
                lock (skels)
                {
                    root = skels[ctx.ServiceName];
                }
                var generators = (IDictionary)typeof(ServiceSkel)
                    .GetField("generators", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(root);
                int index;
                GeneratorServerBase gen;
                lock (generators)
                {
                    RRAssert.AreEqual(generators.Count, 1);
                    index = (int)generators.Keys.Cast<object>().First();
                    gen = (GeneratorServerBase)generators[index];
                }

                var client_endpoints = (Dictionary<uint, ServerEndpoint>)typeof(ServerContext)
                    .GetField("client_endpoints", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ctx);
                ServerEndpoint other;
                lock (client_endpoints)
                {
                    RRAssert.AreEqual(client_endpoints.Count, 2);
                    other = client_endpoints.Values.First(x => x.LocalEndpoint != gen.Endpoint);
                }

                var last_access = typeof(GeneratorServerBase).GetField("last_access_time", BindingFlags.NonPublic | BindingFlags.Instance);
                var before = DateTime.UtcNow - TimeSpan.FromMinutes(1);
                last_access.SetValue(gen, before);

                // The other client aborts the owner's generator
                var m = new MessageEntry(MessageEntryType.GeneratorNextReq, "gen_func1");
                m.ServicePath = ctx.ServiceName;
                m.AddElement("index", new int[] { index });
                m.Error = MessageErrorType.OperationAborted;
                await RRAssert.ThrowsExceptionAsync<InvalidOperationException>(() => root.CallGeneratorNext(m, other));

                RRAssert.AreEqual((DateTime)last_access.GetValue(gen), before);
                await ga.Next();

                await nodes.client_node.DisconnectService(a);
                await nodes.client_node.DisconnectService(b);
            }
            Console.WriteLine("GeneratorOwnerTest.TestGeneratorOwnerCheckedFirst passed");
        }
    }
}
