using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression tests (Core CORE-FS-1, CORE-FS-3, CORE-FS-13): the verifier and the pod size and namedarray count
    // helpers walked every path through the referenced types (2^N steps for a chain where each type uses the earlier
    // one twice), a namedarray could get an element count of 0, and the recursion checks compared unqualified names
    public static class RobDefTypeWalkTests
    {
        static Dictionary<string, ServiceDefinition> Defs(params string[] texts)
        {
            var defs = new Dictionary<string, ServiceDefinition>();
            foreach (var t in texts)
            {
                var d = new ServiceDefinition();
                d.FromString(t);
                defs.Add(d.Name, d);
            }
            return defs;
        }

        static bool VerifyThrows(Dictionary<string, ServiceDefinition> defs)
        {
            try
            {
                ServiceDefinitionUtil.VerifyServiceDefinitions(defs);
                return false;
            }
            catch (ServiceDefinitionVerifyException)
            {
                return true;
            }
        }

        static string TypeChain(string keyword, int count)
        {
            var sb = new StringBuilder();
            sb.Append("service example.typechain" + keyword + "\n\nstdver 0.10\n\n");
            sb.Append(keyword + " P0\nfield double a\nend\n\n");
            for (int i = 1; i < count; i++)
            {
                sb.Append(keyword + " P" + i + "\nfield P" + (i - 1) + " a\nfield P" + (i - 1) + " b\nend\n\n");
            }
            return sb.ToString();
        }

        public static void RunTestTypeWalks()
        {
            var start = DateTime.UtcNow;

            // implements chain: each object implements all the earlier ones
            var sb = new StringBuilder("service example.implementschain\n\nstdver 0.10\n\n");
            for (int i = 0; i < 40; i++)
            {
                sb.Append("object O" + i + "\n");
                for (int j = 0; j < i; j++) sb.Append("implements O" + j + "\n");
                sb.Append("end\n\n");
            }
            ServiceDefinitionUtil.VerifyServiceDefinitions(Defs(sb.ToString()));
            // An inherited type that is not implemented directly is still rejected
            RRAssert.IsTrue(VerifyThrows(Defs("service example.implementsmissing\n\nstdver 0.10\n\n"
                + "object A\nend\n\nobject B\nimplements A\nend\n\nobject C\nimplements B\nend\n\nobject D\nimplements B\nimplements A\nend\n")));
            RRAssert.IsTrue(VerifyThrows(Defs("service example.implementscycle\n\nstdver 0.10\n\n"
                + "object A\nimplements B\nend\n\nobject B\nimplements A\nend\n")));

            // pod and namedarray chains
            var pods = Defs(TypeChain("pod", 40));
            ServiceDefinitionUtil.VerifyServiceDefinitions(pods);
            var nas = Defs(TypeChain("namedarray", 40));
            // 2^39 elements does not fit in an int: rejected, quickly
            RRAssert.IsTrue(VerifyThrows(nas));
            var nas20 = Defs(TypeChain("namedarray", 20));
            ServiceDefinitionUtil.VerifyServiceDefinitions(nas20);
            var c19 = ServiceDefinitionUtil.GetNamedArrayElementTypeAndCount(nas20.Values.First().NamedArrays["P19"], nas20);
            RRAssert.AreEqual(c19.Item2, 1 << 19);

            // The memoized pod size is the same as the size along every path
            var small = Defs(TypeChain("pod", 3));
            var sd = small.Values.First();
            int s0 = ServiceDefinitionUtil.EstimatePodPackedElementSize(sd.Pods["P0"], small);
            int s1 = ServiceDefinitionUtil.EstimatePodPackedElementSize(sd.Pods["P1"], small);
            int s2 = ServiceDefinitionUtil.EstimatePodPackedElementSize(sd.Pods["P2"], small);
            RRAssert.AreEqual(s0, 16 + 2 + 16 + 1 + 8);
            RRAssert.AreEqual(s1, 16 + 2 + 2 * (16 + 1 + 23 + s0));
            RRAssert.AreEqual(s2, 16 + 2 + 2 * (16 + 1 + 23 + s1));
            int s39 = ServiceDefinitionUtil.EstimatePodPackedElementSize(pods.Values.First().Pods["P20"], pods);
            RRAssert.IsTrue(s39 > 0);

            RRAssert.IsTrue((DateTime.UtcNow - start).TotalSeconds < 10);

            // A zero length field, or a count that does not fit, is rejected (it gave a count of 0)
            RRAssert.IsTrue(VerifyThrows(Defs("service example.namedarrayzero\n\nstdver 0.10\n\nnamedarray N\nfield double[0] a\nend\n")));
            RRAssert.IsTrue(VerifyThrows(Defs("service example.namedarraywrap\n\nstdver 0.10\n\n"
                + "namedarray N1\nfield double[65536] a\nend\nnamedarray N2\nfield N1[65536] a\nend\n"
                + "namedarray N3\nfield N2[65536] a\nend\nnamedarray N4\nfield N3[65536] a\nend\n")));
            var valid = Defs("service example.validnamedarray\n\nstdver 0.10\n\n"
                + "namedarray V\nfield double x\nfield double[3] y\nend\nnamedarray T\nfield V[2] v\nfield V w\nfield double s\nend\n");
            ServiceDefinitionUtil.VerifyServiceDefinitions(valid);
            RRAssert.AreEqual(ServiceDefinitionUtil.GetNamedArrayElementTypeAndCount(valid.Values.First().NamedArrays["T"], valid).Item2, 13);

            // A pod or namedarray holding a type with the same name from another definition is not recursive
            var same = Defs("service example.samename1\n\nstdver 0.10\n\npod A\nfield double x\nend\n\nnamedarray V\nfield double x\nfield double y\nend\n",
                "service example.samename2\n\nstdver 0.10\n\nimport example.samename1\n\npod A\nfield example.samename1.A a\nend\n\n"
                + "namedarray V\nfield example.samename1.V v\nfield double z\nend\n");
            ServiceDefinitionUtil.VerifyServiceDefinitions(same);
            RRAssert.AreEqual(ServiceDefinitionUtil.GetNamedArrayElementTypeAndCount(same["example.samename2"].NamedArrays["V"], same).Item2, 3);

            // Recursion is still detected; the pod size of a recursive pod throws instead of overflowing the stack
            var rec = Defs("service example.podrec\n\nstdver 0.10\n\npod A\nfield B b\nend\npod B\nfield A a\nend\n");
            RRAssert.IsTrue(VerifyThrows(rec));
            bool size_threw = false;
            try
            {
                ServiceDefinitionUtil.EstimatePodPackedElementSize(rec.Values.First().Pods["A"], rec);
            }
            catch (ServiceDefinitionException)
            {
                size_threw = true;
            }
            RRAssert.IsTrue(size_threw);
            // cSpell: ignore narec
            RRAssert.IsTrue(VerifyThrows(Defs("service example.narec\n\nstdver 0.10\n\nnamedarray A\nfield B b\nend\nnamedarray B\nfield A a\nend\n")));

            Console.WriteLine("RobDefTypeWalkTests.RunTestTypeWalks passed");
        }
    }
}
