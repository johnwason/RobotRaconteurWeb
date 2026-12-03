using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-FS-16): the implicit value after int.MaxValue overflowed to int.MinValue
    public static class RobDefEnumOverflowTests
    {
        public static void RunTestEnumImplicitValueOverflow()
        {
            bool rejected = false;
            try
            {
                new ServiceDefinition().FromString("service example.enumoverflow\n\nstdver 0.10\n\nenum E\na = 2147483647,\nb\nend\n");
            }
            catch (ServiceDefinitionParseException)
            {
                rejected = true;
            }
            RRAssert.IsTrue(rejected);

            var def = new ServiceDefinition();
            def.FromString("service example.enumoverflow\n\nstdver 0.10\n\nenum E\na = 2147483646,\nb\nend\n");
            RRAssert.AreEqual(def.Enums["E"].Values[1].Value, 2147483647);
            Console.WriteLine("RobDefEnumOverflowTests.RunTestEnumImplicitValueOverflow passed");
        }
    }
}
