using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: member parameter and modifier lists were parsed by a regex that matched the first element and
    // the whole rest of the line, and then recursed on the rest: one stack frame per element and quadratic time. A
    // pulled service definition with a long list overflowed the stack of the thread pool thread and killed the
    // process (same as Core CORE-FS-2).
    public static class RobDefCommaListTests
    {
        static bool ParseMember(string member, out List<string> modifiers, out int param_count)
        {
            modifiers = null;
            param_count = -1;
            var def = new ServiceDefinition();
            try
            {
                def.FromString("service example.commalist\n\nstdver 0.10\n\nobject O\n" + member + "\nend\n");
            }
            catch (ServiceDefinitionParseException)
            {
                return false;
            }
            var m = def.Objects["O"].Members.Values.First();
            modifiers = m.Modifiers;
            if (m is FunctionDefinition f)
            {
                param_count = f.Parameters.Count;
            }
            return true;
        }

        static bool ParseMember(string member)
        {
            return ParseMember(member, out var _, out var _);
        }

        public static void RunTestMemberCommaLists()
        {
            // The accepted forms are unchanged
            RRAssert.IsTrue(ParseMember("function void f()", out var _, out var c0));
            RRAssert.AreEqual(c0, 0);
            RRAssert.IsTrue(ParseMember("function void f(  )", out var _, out var c1));
            RRAssert.AreEqual(c1, 0);
            RRAssert.IsTrue(ParseMember("function void f( double a ,double[3,3] b,  varvalue{string} c )", out var _, out var c3));
            RRAssert.AreEqual(c3, 3);
            RRAssert.IsFalse(ParseMember("function void f(double a,)"));
            RRAssert.IsFalse(ParseMember("function void f(double a, )"));
            RRAssert.IsFalse(ParseMember("function void f(,double a)"));
            RRAssert.IsFalse(ParseMember("function void f(double a,,double b)"));
            RRAssert.IsFalse(ParseMember("function void f(double a double b)"));
            RRAssert.IsFalse(ParseMember("function void f(double a;)"));

            RRAssert.IsTrue(ParseMember("property double p [readonly]", out var m1, out var _));
            RRAssert.AreEqual(m1.Count, 1);
            RRAssert.AreEqual(m1[0], "readonly");
            RRAssert.IsTrue(ParseMember("property double p [ readonly ,urgent(1, 2), nolock,]", out var m2, out var _));
            RRAssert.AreEqual(m2.Count, 3);
            RRAssert.AreEqual(m2[0], "readonly");
            RRAssert.AreEqual(m2[1], "urgent(1, 2)");
            RRAssert.AreEqual(m2[2], "nolock");
            RRAssert.IsFalse(ParseMember("property double p [readonly ]"));
            RRAssert.IsFalse(ParseMember("property double p [,readonly]"));
            RRAssert.IsFalse(ParseMember("property double p [readonly,,nolock]"));
            RRAssert.IsFalse(ParseMember("property double p [readonly nolock]"));
            RRAssert.IsFalse(ParseMember("property double p [readonly_]"));
            RRAssert.IsFalse(ParseMember("property double p []"));

            // Long lists, on a thread with a 1 MB stack (thread pool threads are not much larger). Before the fix the
            // modifier list overflowed the stack, which ends the process
            Exception err = null;
            var th = new Thread(() =>
            {
                try
                {
                    var mods = "property double p [" + string.Join(",", Enumerable.Repeat("a", 400000)) + "]";
                    RRAssert.IsTrue(ParseMember(mods, out var lm, out var _));
                    RRAssert.AreEqual(lm.Count, 400000);

                    var pars = "function void f(" + string.Join(", ", Enumerable.Range(0, 3000).Select(i => "double a" + i)) + ")";
                    RRAssert.IsTrue(ParseMember(pars, out var _, out var pc));
                    RRAssert.AreEqual(pc, 3000);
                }
                catch (Exception e)
                {
                    err = e;
                }
            }, 1024 * 1024);
            var start = DateTime.UtcNow;
            th.Start();
            th.Join();
            if (err != null) throw err;
            // Quadratic before the fix: 40000 modifiers alone took 2.5 s
            RRAssert.IsTrue((DateTime.UtcNow - start).TotalSeconds < 20);
            Console.WriteLine("RobDefCommaListTests.RunTestMemberCommaLists passed");
        }
    }
}
