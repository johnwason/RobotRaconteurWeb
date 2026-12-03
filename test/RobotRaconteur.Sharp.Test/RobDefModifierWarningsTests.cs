using System;
using System.Collections.Generic;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: VerifyModifiers had copy-paste errors compared with Core. "urgent" reported and set the
    // "nolock" state, the "option pipe <name> unreliable" duplicate test was inverted, and "nolockread" was accepted
    // where only "nolock" is allowed
    public static class RobDefModifierWarningsTests
    {
        static List<string> VerifyWarnings(string body, string stdver = "0.10")
        {
            var parse_warnings = new List<Exception>();
            var def = new ServiceDefinition();
            def.FromString("service example.modifiers\n\nstdver " + stdver + "\n\n" + body, ref parse_warnings);
            var warnings = new List<Exception>();
            ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } }, ref warnings);
            return warnings.Select(x => x.Message).ToList();
        }

        static void ExpectNone(string body, string stdver = "0.10")
        {
            var w = VerifyWarnings(body, stdver);
            if (w.Count != 0)
            {
                Console.WriteLine("Unexpected warnings for " + body + ": " + string.Join("; ", w));
            }
            RRAssert.AreEqual(w.Count, 0);
        }

        static void ExpectWarning(string body, string text, string stdver = "0.10")
        {
            var w = VerifyWarnings(body, stdver);
            if (!w.Any(x => x.Contains(text)))
            {
                Console.WriteLine("Missing warning \"" + text + "\" for " + body + ": " + string.Join("; ", w));
            }
            RRAssert.IsTrue(w.Any(x => x.Contains(text)));
        }

        public static void RunTestModifierWarnings()
        {
            // urgent
            ExpectNone("object O\nproperty double p [urgent,nolock]\nend\n");
            ExpectWarning("object O\nproperty double p [urgent,urgent]\nend\n", "[urgent]");

            // unreliable: only an option for the same pipe duplicates the modifier (option needs stdver < 0.9.2)
            ExpectNone("object O\noption pipe other unreliable\npipe double p [unreliable]\npipe double other\nend\n", "0.9");
            ExpectWarning("object O\noption pipe p unreliable\npipe double p [unreliable]\nend\n", "[unreliable]", "0.9");

            // nolockread is only valid on properties and memories
            ExpectNone("object O\nproperty double p [nolockread]\nend\n");
            ExpectWarning("object O\nfunction void f() [nolockread]\nend\n", "Unknown member modifier");

            Console.WriteLine("RobDefModifierWarningsTests.RunTestModifierWarnings passed");
        }
    }
}
