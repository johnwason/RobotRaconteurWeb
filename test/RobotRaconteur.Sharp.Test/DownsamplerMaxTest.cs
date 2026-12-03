using System;
using System.Reflection;
using com.robotraconteur.testing.TestService3;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-UA-1): BroadcastDownsampler computed the period as uint downsample + 1, which wraps
    // to 0 for uint.MaxValue, and step_count % 0 threw DivideByZeroException in the broadcaster predicate. Services
    // commonly pass a client-writable downsample property to SetClientDownsample
    public static class DownsamplerMaxTest
    {
        public static void TestDownsampleMaxValue()
        {
            using (var nodes = new TestNodeConfig("testprog", false, false, true))
            {
                var ctx = nodes.node.RegisterService("downsampler_max1", "com.robotraconteur.testing.TestService3", new testroot3_impl());
                var d = new BroadcastDownsampler(ctx, uint.MaxValue);
                d.SetClientDownsample(123, uint.MaxValue);
                var wire = typeof(BroadcastDownsampler).GetMethod("wire_predicate", BindingFlags.NonPublic | BindingFlags.Instance);
                var pipe = typeof(BroadcastDownsampler).GetMethod("pipe_predicate", BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (uint ep in new uint[] { 123, 456 })
                {
                    wire.Invoke(d, new object[] { null, ep });
                    pipe.Invoke(d, new object[] { null, ep, 1 });
                }
            }
            Console.WriteLine("DownsamplerMaxTest.TestDownsampleMaxValue passed");
        }
    }
}
