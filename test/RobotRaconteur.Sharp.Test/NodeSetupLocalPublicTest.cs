using System;
using System.IO;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: RobotRaconteurNodeSetup ignored the LocalTransportServerPublic flag (and the
    // --robotraconteur-local-server-public option): the call that passed it to StartServerAsNodeName was commented
    // out, so the LocalTransport server was always private
    public static class NodeSetupLocalPublicTest
    {
        public static void RunTestLocalServerPublicFlag()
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
            string root = Path.Combine(Path.GetTempPath(), "rrnp" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string public_root = Path.Combine(root, "sys_run", "transport", "local");
            Directory.CreateDirectory(Path.Combine(public_root, Environment.UserName));
            // Without the separate local-public-socket-path fix a public server uses <public_root> itself, where
            // nothing creates the socket/by-nodeid/by-nodename directories; create them so this test only depends
            // on the node setup flag being passed through
            foreach (var sub in new[] { "socket", "by-nodeid", "by-nodename" })
            {
                Directory.CreateDirectory(Path.Combine(public_root, sub));
            }
            var node = new RobotRaconteurNode();
            try
            {
                node.NodeDirectories = new NodeDirectories()
                {
                    system_data_dir = Path.Combine(root, "sys_data"),
                    system_config_dir = Path.Combine(root, "sys_config"),
                    system_state_dir = Path.Combine(root, "sys_state"),
                    system_cache_dir = Path.Combine(root, "sys_cache"),
                    system_run_dir = Path.Combine(root, "sys_run"),
                    user_data_dir = Path.Combine(root, "data"),
                    user_config_dir = Path.Combine(root, "config"),
                    user_state_dir = Path.Combine(root, "state"),
                    user_cache_dir = Path.Combine(root, "cache"),
                    user_run_dir = Path.Combine(root, "run"),
                };

                using (var setup = new RobotRaconteurNodeSetup(node, null, false, "nodesetup_public_test", 0,
                    RobotRaconteurNodeSetupFlags.EnableLocalTransport | RobotRaconteurNodeSetupFlags.LocalTransportStartServer
                    | RobotRaconteurNodeSetupFlags.LocalTransportServerPublic))
                {
                    string info_name = node.NodeID.ToString("D") + ".info";
                    bool in_public = Directory.EnumerateFiles(public_root, info_name, SearchOption.AllDirectories).Any();
                    bool in_private = Directory.Exists(Path.Combine(root, "run"))
                        && Directory.EnumerateFiles(Path.Combine(root, "run"), info_name, SearchOption.AllDirectories).Any();
                    RRAssert.IsTrue(in_public);
                    RRAssert.IsFalse(in_private);
                }
            }
            finally
            {
                node.Shutdown();
                try
                {
                    Directory.Delete(root, true);
                }
                catch (Exception) { }
            }
            Console.WriteLine("NodeSetupLocalPublicTest.RunTestLocalServerPublicFlag passed");
        }
    }
}
