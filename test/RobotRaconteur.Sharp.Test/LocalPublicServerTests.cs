using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: a public LocalTransport server (StartServerAsNodeName(name, true)) put its socket and info files
    // directly in the public search path (<system_run_dir>/transport/local) instead of the per-user directory below
    // it (Core GetTransportPublicSocketPath). Clients only search the per-user directories, so they never found it
    public static class LocalPublicServerTests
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

        public static async Task RunTestPublicServerFound()
        {
            var probe_node = new RobotRaconteurNode();
            bool supported = new LocalTransport(probe_node).IsLocalTransportSupported;
            probe_node.Shutdown();
            if (!supported)
            {
                return;
            }
            // On Windows the public directory is used only when the system run directory is owned by SYSTEM or
            // LocalService, which a test temp directory is not
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            // Keep the root short: the public socket path must fit in sun_path (108 bytes)
            string root = Path.Combine(Path.GetTempPath(), "rrlp" + Guid.NewGuid().ToString("N").Substring(0, 8));
            // The administrator creates the public directory for each user allowed to run public servers
            Directory.CreateDirectory(Path.Combine(root, "sys_run", "transport", "local", NodeDirectoriesUtil_GetLogonUserName()));

            var server_node = new RobotRaconteurNode();
            var client_node = new RobotRaconteurNode();
            try
            {
                server_node.NodeDirectories = MakeDirs(root, "server");
                client_node.NodeDirectories = MakeDirs(root, "client");

                var server_transport = new LocalTransport(server_node);
                server_node.RegisterTransport(server_transport);
                server_transport.StartServerAsNodeName("local_public_test", true);

                var client_transport = new LocalTransport(client_node);
                client_node.RegisterTransport(client_transport);

                var detected = await client_transport.GetDetectedNodes(default(CancellationToken));
                RRAssert.IsTrue(detected.Any(x => x.NodeID == server_node.NodeID));

                var c = await client_node.ConnectService("rr+local:///?nodename=local_public_test&service=RobotRaconteurServiceIndex");
                await client_node.DisconnectService(c);
            }
            finally
            {
                client_node.Shutdown();
                server_node.Shutdown();
                try
                {
                    Directory.Delete(root, true);
                }
                catch (Exception) { }
            }
            Console.WriteLine("LocalPublicServerTests.RunTestPublicServerFound passed");
        }

        // Same as NodeDirectoriesUtil.GetLogonUserName (internal)
        static string NodeDirectoriesUtil_GetLogonUserName()
        {
            return Environment.UserName;
        }
    }
}
