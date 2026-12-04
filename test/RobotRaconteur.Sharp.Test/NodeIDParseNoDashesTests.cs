using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: NodeID parsing required the dashed 8-4-4-4-12 form. Core makes the dashes optional, so a
    // NodeID written with ToString("N") (32 hex digits) parses in Core but not here
    public static class NodeIDParseNoDashesTests
    {
        public static void RunTestNodeIDParseNoDashes()
        {
            const string u = "8b2ec1a6-6d3a-4b27-9a41-1f0b5c7d2e93";
            var expected = new NodeID(u);
            string n_form = expected.ToString("N");
            RRAssert.AreEqual(n_form.Length, 32);

            NodeID n;
            RRAssert.IsTrue(NodeID.TryParse(n_form, out n));
            RRAssert.IsTrue(n == expected);
            RRAssert.IsTrue(NodeID.TryParse("{" + n_form + "}", out n));
            RRAssert.IsTrue(n == expected);
            RRAssert.IsTrue(NodeID.TryParse(n_form.ToUpperInvariant(), out n));
            RRAssert.IsTrue(n == expected);
            RRAssert.IsTrue(new NodeID(n_form) == expected);

            // Still rejected: too short
            RRAssert.IsFalse(NodeID.TryParse(n_form.Substring(1), out n));

            Console.WriteLine("NodeIDParseNoDashesTests.RunTestNodeIDParseNoDashes passed");
        }
    }
}
