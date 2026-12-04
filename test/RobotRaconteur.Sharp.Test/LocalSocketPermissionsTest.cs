using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: LocalTransport left the server socket with the umask permissions. Core makes a public socket
    // group accessible (S_IRWXU | S_IRWXG) so other users in the group can connect, and a private socket owner only
    public static class LocalSocketPermissionsTest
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

        static UnixFileMode StartAndGetSocketMode(string root, string dirname, bool public_)
        {
            var node = new RobotRaconteurNode();
            try
            {
                node.NodeDirectories = MakeDirs(root, dirname);
                var t = new LocalTransport(node);
                node.RegisterTransport(t);
                t.StartServerAsNodeName("local_perm_" + dirname, public_);
                var socks = Directory.GetFiles(root, "*.sock", SearchOption.AllDirectories);
                RRAssert.AreEqual(socks.Length, 1);
                // The callers skip Windows; OperatingSystem.IsWindows() is the guard the platform analyzer recognizes
                return OperatingSystem.IsWindows() ? 0 : File.GetUnixFileMode(socks[0]);
            }
            finally
            {
                node.Shutdown();
            }
        }

        public static void RunTestLocalSocketPermissions()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return;
            }
            var probe_node = new RobotRaconteurNode();
            bool supported = new LocalTransport(probe_node).IsLocalTransportSupported;
            probe_node.Shutdown();
            if (!supported)
            {
                return;
            }

            const UnixFileMode group_other = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
                | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
            const UnixFileMode group_rw = UnixFileMode.GroupRead | UnixFileMode.GroupWrite;

            // Keep the roots short: the socket path must fit in sun_path (108 bytes)
            string root1 = Path.Combine(Path.GetTempPath(), "rrsp" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string root2 = Path.Combine(Path.GetTempPath(), "rrsp" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                var private_mode = StartAndGetSocketMode(root1, "p", false);
                RRAssert.AreEqual((int)(private_mode & group_other), 0);
                RRAssert.IsTrue((private_mode & UnixFileMode.UserWrite) != 0);

                // The administrator creates the public directory for each user allowed to run public servers
                string search = Path.Combine(root2, "sys_run", "transport", "local");
                Directory.CreateDirectory(Path.Combine(search, Environment.UserName));
                // Pre-create the shared layout too, so the test does not depend on which of the two directories the
                // server uses (the search path itself, or the per-user directory below it)
                foreach (var sub in new[] { "by-nodeid", "by-nodename", "socket" })
                {
                    Directory.CreateDirectory(Path.Combine(search, sub));
                }
                var public_mode = StartAndGetSocketMode(root2, "s", true);
                RRAssert.AreEqual((int)(public_mode & group_rw), (int)group_rw);
                RRAssert.AreEqual((int)(public_mode & (UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)), 0);
            }
            finally
            {
                foreach (var r in new[] { root1, root2 })
                {
                    try
                    {
                        Directory.Delete(r, true);
                    }
                    catch (Exception) { }
                }
            }
            Console.WriteLine("LocalSocketPermissionsTest.RunTestLocalSocketPermissions passed");
        }
    }
}
