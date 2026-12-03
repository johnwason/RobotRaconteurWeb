using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-UA-12): the pid and info files were opened without truncation and written from
    // offset 0, so a longer file left by an earlier process kept its tail: old pid digits after the new pid, old info
    // lines after the new ones
    public static class NodeDirectoriesTruncateTests
    {
        static string ReadShared(string path)
        {
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var r = new StreamReader(f))
            {
                return r.ReadToEnd();
            }
        }

        public static void RunTestStaleFilesTruncated()
        {
            if (Environment.OSVersion.Platform != PlatformID.Unix)
            {
                return;
            }
            var util = typeof(NodeDirectoriesFD).Assembly.GetType("RobotRaconteurSharp.NodeDirectoriesUtil");
            var create_pid = util.GetMethod("CreatePidFile", BindingFlags.Public | BindingFlags.Static);
            var create_info = util.GetMethod("CreateInfoFile", BindingFlags.Public | BindingFlags.Static);
            var dir = Path.Combine(Path.GetTempPath(), "rr_truncate_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var pid_path = Path.Combine(dir, "test.pid");
                File.WriteAllText(pid_path, "123456789012345678901234567890");
                using ((IDisposable)create_pid.Invoke(null, new object[] { pid_path, false }))
                {
                    var pid = ReadShared(pid_path).Trim();
                    RRAssert.AreEqual(pid, Environment.ProcessId.ToString());
                }

                var info_path = Path.Combine(dir, "test.info");
                File.WriteAllText(info_path, "nodename: stale\nstale_key: " + new string('x', 200) + "\n");
                using ((IDisposable)create_info.Invoke(null, new object[] { info_path, new Dictionary<string, string> { { "nodename", "fresh" } }, false }))
                {
                    var info = ReadShared(info_path);
                    RRAssert.IsFalse(info.Contains("stale"));
                    RRAssert.IsTrue(info.Contains("nodename: fresh"));
                }
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
            Console.WriteLine("NodeDirectoriesTruncateTests.RunTestStaleFilesTruncated passed");
        }
    }
}
