using System;
using System.Collections.Generic;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: node setup (and the TcpTransport port sharer) logged without passing the node. A record without
    // a node is dropped by RRLogFuncs.Log, so these messages never reached the node log
    public static class NodeSetupLogRecordTest
    {
        class CaptureHandler : ILogRecordHandler
        {
            public List<RRLogRecord> records = new List<RRLogRecord>();
            public void Log(RRLogRecord record)
            {
                lock (records)
                {
                    records.Add(record);
                }
            }
        }

        public static void RunTestNodeSetupLogsToNode()
        {
            var node = new RobotRaconteurNode();
            var handler = new CaptureHandler();
            node.SetLogRecordHandler(handler);
            try
            {
                using (var setup = new RobotRaconteurNodeSetup(node, null, false, "log_record_test", 0,
                    RobotRaconteurNodeSetupFlags.EnableIntraTransport, RobotRaconteurNodeSetupFlags.None,
                    new string[] { "--robotraconteur-log-level=TRACE" }))
                {
                    List<string> messages;
                    lock (handler.records)
                    {
                        messages = handler.records.Select(x => x.Message).ToList();
                    }
                    RRAssert.IsTrue(messages.Any(x => x.StartsWith("Setting up RobotRaconteurNode")));
                    RRAssert.IsTrue(messages.Contains("Node setup complete"));
                }
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("NodeSetupLogRecordTest.RunTestNodeSetupLogsToNode passed");
        }
    }
}
