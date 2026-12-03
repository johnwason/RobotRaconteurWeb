using System;
using System.Collections.Generic;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: the NodeName setter logged the old value (still null) instead of the new name
    public static class NodeNameLogTest
    {
        class CaptureHandler : ILogRecordHandler
        {
            public List<string> messages = new List<string>();
            public void Log(RRLogRecord record)
            {
                lock (messages)
                {
                    messages.Add(record.Message);
                }
            }
        }

        public static void RunTestNodeNameLogged()
        {
            var node = new RobotRaconteurNode();
            var handler = new CaptureHandler();
            node.SetLogRecordHandler(handler);
            node.LogLevel = RobotRaconteur_LogLevel.Info;
            try
            {
                node.NodeName = "node_name_log_test";
                lock (handler.messages)
                {
                    RRAssert.IsTrue(handler.messages.Contains("RobotRaconteurNode NodeName configured with node_name_log_test"));
                }
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("NodeNameLogTest.RunTestNodeNameLogged passed");
        }
    }
}
