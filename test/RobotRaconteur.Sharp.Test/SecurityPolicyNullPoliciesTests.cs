using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using com.robotraconteur.testing.TestService1;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: RegisterService with a ServiceSecurityPolicy whose Policies is null (the default constructor
    // leaves it null) threw NullReferenceException in ServerContext.SetSecurityPolicy
    public static class SecurityPolicyNullPoliciesTests
    {
        public static async Task RunTestNullPolicies()
        {
            using (var nodes = new TestNodeConfig("testprog", false, false, true))
            {
                string authdata = "testuser1 0b91dec4fe98266a03b136b59219d0d6 objectlock";
                var policy = new ServiceSecurityPolicy(new PasswordFileUserAuthenticator(authdata), null);
                nodes.node.RegisterService("null_policies", "com.robotraconteur.testing.TestService1", new RobotRaconteurTest_testroot(null), policy);

                var cred1 = new Dictionary<string, object>() { { "password", "testpass1" } };
                var r = (testroot)await nodes.client_node.ConnectService(nodes.GetServiceUrl("null_policies"), "testuser1", cred1);
                await nodes.client_node.DisconnectService(r);
            }
            Console.WriteLine("SecurityPolicyNullPoliciesTests.RunTestNullPolicies passed");
        }
    }
}
