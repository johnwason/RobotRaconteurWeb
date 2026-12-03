using System;
using System.Collections.Generic;
using System.Text;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: VerifyConstantStruct added every visited constant to one shared parent list and never removed
    // it, so a struct constant that uses the same constant in two fields was rejected as recursive. With that fixed,
    // a chain where each constant uses the earlier one twice must not be walked once per path (Core CORE-FS-1)
    public static class RobDefConstantStructTests
    {
        static bool Verifies(string text)
        {
            var d = new ServiceDefinition();
            d.FromString(text);
            try
            {
                ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { d.Name, d } });
                return true;
            }
            catch (ServiceDefinitionVerifyException)
            {
                return false;
            }
        }

        public static void RunTestConstantStructChain()
        {
            var sb = new StringBuilder("service example.constantchain\n\nstdver 0.10\n\nconstant double c0 1.0\nconstant struct s0 {a: c0, b: c0}\n");
            for (int i = 1; i < 40; i++)
            {
                sb.Append("constant struct s" + i + " {a: s" + (i - 1) + ", b: s" + (i - 1) + "}\n");
            }
            var start = DateTime.UtcNow;
            RRAssert.IsTrue(Verifies(sb.ToString()));
            RRAssert.IsTrue((DateTime.UtcNow - start).TotalSeconds < 10);

            // A recursive struct constant is still rejected
            RRAssert.IsFalse(Verifies("service example.constantcycle\n\nstdver 0.10\n\nconstant double c0 1.0\n"
                + "constant struct s0 {a: c0, b: s2}\nconstant struct s1 {a: s0, b: s0}\n"
                + "constant struct s2 {a: s1, b: s1}\nconstant struct s3 {a: s2, b: s2}\n"));
            RRAssert.IsFalse(Verifies("service example.constantself\n\nstdver 0.10\n\nconstant struct s0 {a: s0}\n"));
            Console.WriteLine("RobDefConstantStructTests.RunTestConstantStructChain passed");
        }
    }
}
