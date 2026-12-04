using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: LocalTransport.StartServerAsNodeID threw NotImplementedException, and there was no overload
    // with the public parameter Core has (StartServerAsNodeID(nodeid, public_))
    public static class LocalServerAsNodeIDTest
    {
        static NodeDirectories MakeDirs(string root, string name)
        {
            return new NodeDirectories()
            {
                system_data_dir = Path.Combine(root, "sys_data"),
                system_config_dir = Path.Combine(root, "sys_config"),
                system_state_dir = Path.Combine(root, "sys_state"),
                system_cache_dir = Path.Combine(root, "sys_cache"),
                system_run_dir = Path.Combine(root, "sys_run"),
                user_data_dir = Path.Combine(root, name, "data"),
                user_config_dir = Path.Combine(root, name, "config"),
                user_state_dir = Path.Combine(root, name, "state"),
                user_cache_dir = Path.Combine(root, name, "cache"),
                user_run_dir = Path.Combine(root, name, "run"),
            };
        }

        public static async Task RunTestLocalServerAsNodeID()
        {
            var probe_node = new RobotRaconteurNode();
            bool supported = new LocalTransport(probe_node).IsLocalTransportSupported;
            probe_node.Shutdown();
            if (!supported)
            {
                return;
            }

            // Keep the root short: the socket path must fit in sun_path (108 bytes)
            string root = Path.Combine(Path.GetTempPath(), "rrsn" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var nodeid = NodeID.NewUniqueID();

            var server_node = new RobotRaconteurNode();
            var server2_node = new RobotRaconteurNode();
            var public_node = new RobotRaconteurNode();
            var client_node = new RobotRaconteurNode();
            try
            {
                // Private server, found and connected by NodeID
                server_node.NodeDirectories = MakeDirs(root, "u");
                var server_transport = new LocalTransport(server_node);
                server_node.RegisterTransport(server_transport);
                server_transport.StartServerAsNodeID(nodeid);
                RRAssert.IsTrue(server_node.NodeID == nodeid);
                RRAssert.AreEqual(server_node.NodeName, "");
                string by_nodeid = Path.Combine(root, "u", "run", "transport", "local", "by-nodeid");
                RRAssert.IsTrue(File.Exists(Path.Combine(by_nodeid, nodeid.ToString("D") + ".info")));
                RRAssert.IsTrue(!Directory.Exists(Path.Combine(root, "u", "run", "transport", "local", "by-nodename"))
                    || Directory.GetFiles(Path.Combine(root, "u", "run", "transport", "local", "by-nodename")).Length == 0);

                client_node.NodeDirectories = MakeDirs(root, "u");
                var client_transport = new LocalTransport(client_node);
                client_node.RegisterTransport(client_transport);
                var detected = await client_transport.GetDetectedNodes(default(CancellationToken));
                RRAssert.IsTrue(detected.Any(x => x.NodeID == nodeid));
                var c = await client_node.ConnectService("rr+local:///?nodeid=" + nodeid.ToString("D") + "&service=RobotRaconteurServiceIndex");
                await client_node.DisconnectService(c);

                // The same NodeID cannot be used twice
                server2_node.NodeDirectories = MakeDirs(root, "u");
                var server2_transport = new LocalTransport(server2_node);
                server2_node.RegisterTransport(server2_transport);
                bool threw = false;
                try
                {
                    server2_transport.StartServerAsNodeID(nodeid);
                }
                catch (NodeIDAlreadyInUse)
                {
                    threw = true;
                }
                RRAssert.IsTrue(threw);

                // Public server: the administrator creates the public directory for each allowed user. On Windows the
                // public directory is used only when the system run directory is owned by SYSTEM or LocalService,
                // which a test temp directory is not
                if (OperatingSystem.IsWindows())
                {
                    Console.WriteLine("LocalServerAsNodeIDTest.RunTestLocalServerAsNodeID passed (public server part skipped on Windows)");
                    return;
                }
                string search = Path.Combine(root, "sys_run", "transport", "local");
                Directory.CreateDirectory(Path.Combine(search, Environment.UserName));
                // Pre-create the shared layout too, so the test does not depend on which of the two directories the
                // server uses (the search path itself, or the per-user directory below it)
                foreach (var sub in new[] { "by-nodeid", "by-nodename", "socket" })
                {
                    Directory.CreateDirectory(Path.Combine(search, sub));
                }
                var public_id = NodeID.NewUniqueID();
                public_node.NodeDirectories = MakeDirs(root, "p");
                var public_transport = new LocalTransport(public_node);
                public_node.RegisterTransport(public_transport);
                public_transport.StartServerAsNodeID(public_id, true);
                RRAssert.IsTrue(public_node.NodeID == public_id);
                RRAssert.IsTrue(Directory.GetFiles(search, public_id.ToString("D") + ".info", SearchOption.AllDirectories).Length == 1);
            }
            finally
            {
                client_node.Shutdown();
                public_node.Shutdown();
                server2_node.Shutdown();
                server_node.Shutdown();
                try
                {
                    Directory.Delete(root, true);
                }
                catch (Exception) { }
            }
            Console.WriteLine("LocalServerAsNodeIDTest.RunTestLocalServerAsNodeID passed");
        }
    }
}
