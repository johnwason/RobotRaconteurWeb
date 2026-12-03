using System;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-FS-12): the lines joined by a line continuation were counted as one line, so every
    // later line number in members and parse/verify errors was too low
    public static class RobDefContinuationTests
    {
        public static void RunTestLineContinuationLineNumbers()
        {
            string def_text = "service example.continuation\n" // 1
                            + "\n"                             // 2
                            + "stdver 0.10\n"                  // 3
                            + "\n"                             // 4
                            + "constant double[] c {1, \\\n"   // 5
                            + " 2}\n"                          // 6
                            + "object O\n"                     // 7
                            + "function void f(double a, \\\n" // 8
                            + "  double b, \\\n"               // 9
                            + "  double c)\n"                  // 10
                            + "property double p\n"            // 11
                            + "end\n";                         // 12
            var def = new ServiceDefinition();
            def.FromString(def_text);
            RRAssert.AreEqual(def.Objects.Count, 1);
            RRAssert.AreEqual(def.Objects["O"].ParseInfo.LineNumber, 7);
            RRAssert.AreEqual(def.Objects["O"].Members.Count, 2);

            var def2 = new ServiceDefinition();
            try
            {
                def2.FromString(def_text + "struct S\nfield !bad\nend\n");
                RRAssert.Fail();
            }
            catch (ServiceDefinitionParseException e)
            {
                RRAssert.AreEqual(e.ParseInfo.LineNumber, 14);
            }
            Console.WriteLine("RobDefContinuationTests.RunTestLineContinuationLineNumbers passed");
        }
    }
}
