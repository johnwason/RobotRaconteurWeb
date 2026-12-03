using System;
using System.Threading.Tasks;
using com.robotraconteur.testing.TestService1;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core ServiceTest.MultiDimMemorySplitAboveTwoDims): a split multidim memory transfer with two
    // or more dimensions above the split dimension lost the carry into the next dimension and requested the same
    // block forever
    public static class MultiDimMemorySplitCarryTest
    {
        static async Task WithTimeout(Task t, string what)
        {
            if (await Task.WhenAny(t, Task.Delay(20000)) != t)
            {
                throw new Exception("MultiDimMemorySplitCarryTest: " + what + " did not finish");
            }
            await t;
        }

        public static async Task RunTestSplitAboveTwoDims()
        {
            using (var nodes = new TestNodeConfig("testprog", false, false, true))
            {
                var r = (testroot)await nodes.client_node.ConnectService(nodes.GetServiceUrl("RobotRaconteurTestService"));

                var pos = new ulong[] { 1, 2, 3, 0, 0 };
                var bufpos = new ulong[] { 0, 0, 0, 0, 0 };
                var count = new ulong[] { 2, 2, 2, 1, 1 };
                var dims = new uint[] { 2, 2, 2, 1, 1 };

                // Fill the region with known values in one transfer
                var src = new double[8];
                for (int i = 0; i < 8; i++) src[i] = 100.0 + i;
                await r.m2.Write(pos, new MultiDimArray(dims, src), bufpos, count);

                // One element per block: the split dimension is 0 and dimensions 1 and 2 must be iterated
                nodes.client_node.MemoryMaxTransferSize = sizeof(double);
                try
                {
                    var split = new MultiDimArray(dims, new double[8]);
                    for (int i = 0; i < 8; i++) ((double[])split.Array_)[i] = -1.0;
                    await WithTimeout(r.m2.Read(pos, split, bufpos, count), "split read");
                    for (int i = 0; i < 8; i++) RRAssert.AreEqual(((double[])split.Array_)[i], src[i]);

                    var src2 = new double[8];
                    for (int i = 0; i < 8; i++) src2[i] = 200.0 + i;
                    await WithTimeout(r.m2.Write(pos, new MultiDimArray(dims, src2), bufpos, count), "split write");

                    nodes.client_node.MemoryMaxTransferSize = 102400;
                    var after = new MultiDimArray(dims, new double[8]);
                    await r.m2.Read(pos, after, bufpos, count);
                    for (int i = 0; i < 8; i++) RRAssert.AreEqual(((double[])after.Array_)[i], src2[i]);
                }
                finally
                {
                    nodes.client_node.MemoryMaxTransferSize = 102400;
                }

                await nodes.client_node.DisconnectService(r);
            }
            Console.WriteLine("MultiDimMemorySplitCarryTest.RunTestSplitAboveTwoDims passed");
        }
    }
}
