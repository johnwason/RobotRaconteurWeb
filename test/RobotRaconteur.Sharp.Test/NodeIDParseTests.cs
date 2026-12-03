using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: NodeID parsing searched for a UUID anywhere in the string (Regex.Match without anchors), so
    // text around a valid UUID was accepted. Core matches the whole string
    public static class NodeIDParseTests
    {
        public static void RunTestNodeIDParseWholeString()
        {
            const string u = "8b2ec1a6-6d3a-4b27-9a41-1f0b5c7d2e93";
            NodeID n;

            RRAssert.IsTrue(NodeID.TryParse(u, out n));
            RRAssert.AreEqual(n.ToString("D"), u);
            RRAssert.IsTrue(NodeID.TryParse("{" + u + "}", out n));
            RRAssert.AreEqual(n.ToString("D"), u);
            RRAssert.IsTrue(NodeID.TryParse(u.ToUpperInvariant(), out n));
            RRAssert.IsTrue(NodeID.TryParse("{0}", out n));
            RRAssert.IsTrue(n.IsAnyNode);

            string[] invalid = {
                "x" + u,
                u + "x",
                "nodeid=" + u + "&service=a",
                u + "-0000",
                "{" + u + "}}",
                " " + u,
            };
            foreach (var s in invalid)
            {
                RRAssert.IsFalse(NodeID.TryParse(s, out n));
                bool threw = false;
                try
                {
                    new NodeID(s);
                }
                catch (InvalidOperationException)
                {
                    threw = true;
                }
                RRAssert.IsTrue(threw);
            }

            Console.WriteLine("NodeIDParseTests.RunTestNodeIDParseWholeString passed");
        }
    }
}
