using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: SelectRemoteNodeURL ignored rr+intra and ranked plain rr+tcp loopback above rrs+tcp loopback.
    // Core and the method's documented order prefer intra, then local, hardware, secure, plain
    public static class SelectRemoteNodeURLTest
    {
        const string q = "/?nodeid=8b2ec1a6-6d3a-4b27-9a41-1f0b5c7d2e93&service=s";

        static void Check(string expected, params string[] others)
        {
            // Independent of the candidate order
            var a = new string[others.Length + 1];
            others.CopyTo(a, 0);
            a[others.Length] = expected;
            RRAssert.AreEqual(RobotRaconteurNode.SelectRemoteNodeURL(a), expected);
            a = new string[others.Length + 1];
            a[0] = expected;
            others.CopyTo(a, 1);
            RRAssert.AreEqual(RobotRaconteurNode.SelectRemoteNodeURL(a), expected);
        }

        public static void RunTestSelectRemoteNodeURLOrder()
        {
            Check("rr+intra://" + q, "rr+local://" + q, "rr+tcp://127.0.0.1:48653" + q);
            Check("rr+local://" + q, "rr+usb://" + q, "rrs+tcp://127.0.0.1:48653" + q);
            Check("rrs+tcp://127.0.0.1:48653" + q, "rr+tcp://127.0.0.1:48653" + q, "rr+tcp://[::1]:48653" + q);
            Check("rrs+tcp://[::1]:48653" + q, "rr+tcp://127.0.0.1:48653" + q, "rrs+tcp://localhost:48653" + q);
            Check("rrs+tcp://localhost:48653" + q, "rr+tcp://localhost:48653" + q, "rrs+tcp://[fe80::1%eth0]:48653" + q);
            Check("rrs+tcp://[fe80::1%eth0]:48653" + q, "rr+tcp://127.0.0.1:48653" + q, "rrs+tcp://192.168.1.2:48653" + q);
            Check("rrs+tcp://192.168.1.2:48653" + q, "rr+tcp://127.0.0.1:48653" + q, "rr+tcp://[fe80::1%eth0]:48653" + q);
            Check("rr+tcp://127.0.0.1:48653" + q, "rr+tcp://[::1]:48653" + q, "rr+tcp://192.168.1.2:48653" + q);
            Check("rr+tcp://[fe80::1%eth0]:48653" + q, "rr+tcp://192.168.1.2:48653" + q, "rr+ws://192.168.1.2:48653" + q);

            Console.WriteLine("SelectRemoteNodeURLTest.RunTestSelectRemoteNodeURLOrder passed");
        }
    }
}
