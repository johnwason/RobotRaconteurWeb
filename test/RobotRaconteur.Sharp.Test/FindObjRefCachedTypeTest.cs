using System;
using System.Threading;
using System.Threading.Tasks;
using com.robotraconteur.testing.TestService3;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-COV-2): FindObjRef with an object type returned a stub that was already cached for
    // the path without checking the type; only a fresh lookup checked it
    public static class FindObjRefCachedTypeTest
    {
        public static async Task TestCachedStubTypeChecked()
        {
            using (var nodes = new TestNodeConfig("testprog", false, false, true))
            {
                nodes.node.RegisterService("findobjref_type1", "com.robotraconteur.testing.TestService3", new testroot3_impl());
                var r = (testroot3)await nodes.client_node.ConnectService(nodes.GetServiceUrl("findobjref_type1"));
                var ctx = ((ServiceStub)(object)r).RRContext;

                var same = await ctx.FindObjRef("findobjref_type1", "com.robotraconteur.testing.TestService3.testroot3", default(CancellationToken));
                RRAssert.IsTrue(ReferenceEquals(same, r));
                await RRAssert.ThrowsExceptionAsync<ServiceException>(() =>
                    ctx.FindObjRef("findobjref_type1", "com.robotraconteur.testing.TestService3.nonexistent", default(CancellationToken)));

                await nodes.client_node.DisconnectService(r);
            }
            Console.WriteLine("FindObjRefCachedTypeTest.TestCachedStubTypeChecked passed");
        }
    }
}
