using System;
using System.Collections.Generic;
using System.Text;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-FS-4): the uniqueness checks compared every name with every other name. The enum
    // check runs when a definition is parsed, so a large definition pulled from a service cost the client time
    // quadratic in its size (200000 enum values took more than 30 s).
    public static class RobDefUniqueNamesTests
    {
        static ServiceDefinition Parse(string body)
        {
            var def = new ServiceDefinition();
            def.FromString("service example.uniquenames\n\nstdver 0.10\n\n" + body);
            return def;
        }

        public static void RunTestUniqueNames()
        {
            var sb = new StringBuilder();
            sb.Append("enum E\n");
            for (int i = 0; i < 200000; i++)
            {
                sb.Append("v").Append(i).Append(" = ").Append(i).Append(",\n");
            }
            // cSpell: ignore vlast
            sb.Append("vlast = -1\nend\n\nobject O\n");
            for (int i = 0; i < 100000; i++)
            {
                sb.Append("property double p").Append(i).Append("\n");
            }
            sb.Append("end\n");
            var start = DateTime.UtcNow;
            var def = Parse(sb.ToString());
            ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } });
            RRAssert.IsTrue((DateTime.UtcNow - start).TotalSeconds < 20);

            // Duplicates are still rejected
            string[] invalid_defs = {
                "enum E\na = 1,\nb = 2,\na = 3\nend\n",
                "enum E\na = 1,\nb = 2,\nc = 1\nend\n",
                "object O\nfunction void f(double a, int32 b, double a)\nend\n",
                "object O\nconstant double a 1\nproperty double b\nproperty double a\nend\n",
                "struct S\nconstant double a 1\nfield double b\nfield double a\nend\n",
                "constant double a 1\nstruct a\nfield double b\nend\n",
                "struct S\nfield double b\nend\nobject S\nend\n",
            };
            foreach (var d in invalid_defs)
            {
                bool rejected = false;
                try
                {
                    var def2 = Parse(d);
                    ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def2.Name, def2 } });
                }
                catch (ServiceDefinitionParseException)
                {
                    rejected = true;
                }
                catch (ServiceDefinitionVerifyException)
                {
                    rejected = true;
                }
                RRAssert.IsTrue(rejected);
            }
            Console.WriteLine("RobDefUniqueNamesTests.RunTestUniqueNames passed");
        }
    }
}
