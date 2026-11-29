using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // TLS tests with a real node certificate. They run only when ROBOTRACONTEUR_TEST_TLS_CONFIG_DIR points to a
    // Robot Raconteur config directory with certificates/{nodeid}.p12 and nodeids/testprog_tls1, such as the CI
    // identities in robotraconteur-ci-containers/ubuntu/config/RobotRaconteur. The certificate is imported into the
    // current user's X509 "My" store, so only set the variable in a throwaway environment.
    public static class TlsTests
    {
        public static async Task RunTlsTests()
        {
            var config_dir = Environment.GetEnvironmentVariable("ROBOTRACONTEUR_TEST_TLS_CONFIG_DIR");
            if (string.IsNullOrEmpty(config_dir))
            {
                Console.WriteLine("TlsTests skipped: ROBOTRACONTEUR_TEST_TLS_CONFIG_DIR not set");
                return;
            }

            var server = CreateTlsServerNode(config_dir, 0, false);
            var node = server.Item1;
            var t = server.Item2;
            var nodeid = node.NodeID;

            var client_node = new RobotRaconteurNode();
            client_node.SetLogLevelFromEnvVariable();
            client_node.RegisterServiceType(new com.robotraconteur.testing.TestService1.com__robotraconteur__testing__TestService1Factory(client_node));
            client_node.RegisterServiceType(new com.robotraconteur.testing.TestService2.com__robotraconteur__testing__TestService2Factory(client_node));
            client_node.RegisterServiceType(new com.robotraconteur.testing.TestService3.com__robotraconteur__testing__TestService3Factory(client_node));
            client_node.RegisterServiceType(new com.robotraconteur.testing.TestService5.com__robotraconteur__testing__TestService5Factory(client_node));
            var client_t = new TcpTransport(client_node);
            client_node.RegisterTransport(client_t);

            try
            {
                var port = t.ResolvedListenerEndpoints.First(x => x.AddressFamily == AddressFamily.InterNetwork).Port;
                foreach (var scheme in new[] { "rrs+tcp", "rrs+ws" })
                {
                    var url_base = scheme + "://127.0.0.1:" + port + "/?nodeid=" + nodeid.ToString("D") + "&service=";
                    await TestSecureConnection(client_node, client_t, url_base + "RobotRaconteurTestService", nodeid);

                    var test = new ServiceTests(client_node, new[] { url_base + "RobotRaconteurTestService" },
                        new[] { url_base + "RobotRaconteurTestService_auth" },
                        new[] { url_base + "RobotRaconteurTestService2" });
                    await test.LoopbackTest();
                    await test.LoopbackTest2();
                    Console.WriteLine("TlsTests loopback over {0} passed", scheme);
                }
            }
            finally
            {
                client_node.Shutdown();
                node.Shutdown();
            }
        }

        // Test server node with the testprog_tls1 identity and certificate from config_dir
        static Tuple<RobotRaconteurNode, TcpTransport> CreateTlsServerNode(string config_dir, int port, bool require_tls)
        {
            var nodeid = new NodeID(File.ReadAllText(Path.Combine(config_dir, "nodeids", "testprog_tls1")).Trim());
            ImportNodeCertificate(Path.Combine(config_dir, "certificates", nodeid.ToString("B") + ".p12"));

            var node = new RobotRaconteurNode();
            node.SetLogLevelFromEnvVariable();
            node.NodeID = nodeid;
            node.RegisterServiceType(new com.robotraconteur.testing.TestService1.com__robotraconteur__testing__TestService1Factory(node));
            node.RegisterServiceType(new com.robotraconteur.testing.TestService2.com__robotraconteur__testing__TestService2Factory(node));
            node.RegisterServiceType(new com.robotraconteur.testing.TestService3.com__robotraconteur__testing__TestService3Factory(node));
            node.RegisterServiceType(new com.robotraconteur.testing.TestService5.com__robotraconteur__testing__TestService5Factory(node));
            var t = new TcpTransport(node);
            t.LoadTlsNodeCertificate();
            t.RequireTls = require_tls;
            t.StartServer(port);
            node.RegisterTransport(t);
            new RobotRaconteurTestServiceSupport(node).RegisterServices(t);
            new RobotRaconteurTestServiceSupport2(node).RegisterServices();
            new RobotRaconteurTestServiceSupport3(node).RegisterServices();
            return Tuple.Create(node, t);
        }

        // Test server for cross-library TLS tests: testprog_tls1 identity, TLS required, on the given port
        public static async Task RunTlsServer(string tcp_port)
        {
            var config_dir = Environment.GetEnvironmentVariable("ROBOTRACONTEUR_TEST_TLS_CONFIG_DIR");
            if (string.IsNullOrEmpty(config_dir))
                throw new InvalidOperationException("ROBOTRACONTEUR_TEST_TLS_CONFIG_DIR not set");
            var node = CreateTlsServerNode(config_dir, int.Parse(tcp_port), true).Item1;
            try
            {
                RRWebTest.WriteLine("Server started, press enter to quit");
                await Task.Run(() => Console.ReadLine());
            }
            finally
            {
                node.Shutdown();
            }
        }

        // Import the node certificate with its private key into "My", and the issuing CA certificates into "CA" so
        // the server can send the intermediate certificate in the TLS handshake
        static void ImportNodeCertificate(string p12_path)
        {
            var certs = new X509Certificate2Collection();
            certs.Import(p12_path, "", X509KeyStorageFlags.PersistKeySet | X509KeyStorageFlags.Exportable);
            using (var my = new X509Store("My", StoreLocation.CurrentUser))
            using (var ca = new X509Store("CA", StoreLocation.CurrentUser))
            {
                my.Open(OpenFlags.ReadWrite);
                ca.Open(OpenFlags.ReadWrite);
                foreach (var c in certs)
                {
                    if (c.HasPrivateKey)
                        my.Add(c);
                    else
                        ca.Add(c);
                }
            }
        }

        static async Task TestSecureConnection(RobotRaconteurNode client_node, TcpTransport client_t, string url, NodeID nodeid)
        {
            var obj = await client_node.ConnectService(url);
            try
            {
                RRAssert.IsTrue(client_t.IsTransportConnectionSecure(obj));
                RRAssert.IsTrue(client_t.IsSecurePeerIdentityVerified(obj));
                RRAssert.AreEqual(client_t.GetSecurePeerIdentity(obj), nodeid.ToString("B"));
                var r = await ((com.robotraconteur.testing.TestService1.testroot)obj).func3(1, 2);
                RRAssert.AreEqual(r, 3.0);
            }
            finally
            {
                await client_node.DisconnectService(obj);
            }
        }
    }
}
