using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: a discovery announce for an already detected node overwrote its NodeName, also with null when
    // the packet carries no name (an announce for a NodeID-only URL), so the detected node lost its name until the next
    // named announce. Core keeps the known name
    public static class DiscoveryNodeNameTests
    {
        public static void TestAnnounceWithoutNameKeepsNodeName()
        {
            var node = new RobotRaconteurNode();
            try
            {
                string id = "6b0c2f4e-8d1a-4f3b-a5e7-2c9d0b1e3f4a";
                string url = "rr+tcp://127.0.0.1:1/?nodeid=" + id + "&service=RobotRaconteurServiceIndex";
                string seed = "Robot Raconteur Node Discovery Packet\n";

                node.NodeAnnouncePacketReceived(seed + id + ",disc_name_test\n" + url + "\n");
                RRAssert.AreEqual(node.DiscoveredNodes["{" + id + "}"].NodeName, "disc_name_test");

                node.NodeAnnouncePacketReceived(seed + id + "\n" + url + "\n");
                RRAssert.AreEqual(node.DiscoveredNodes["{" + id + "}"].NodeName, "disc_name_test");
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("DiscoveryNodeNameTests.TestAnnounceWithoutNameKeepsNodeName passed");
        }
    }
}
