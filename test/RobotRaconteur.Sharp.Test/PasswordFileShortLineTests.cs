using System;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-UA-5): a password file line with fewer than three columns threw
    // IndexOutOfRangeException, and a repeated user name an unexplained Dictionary error
    public static class PasswordFileShortLineTests
    {
        public static void RunTestPasswordFileShortLine()
        {
            string h = PasswordFileUserAuthenticator.MD5Hash("password1");
            foreach (var data in new string[] { "user1 " + h + "\n", "user1\n", "user1 " + h + " objectlock\nuser1 " + h + " objectlock\n" })
            {
                bool threw = false;
                try
                {
                    new PasswordFileUserAuthenticator(data);
                }
                catch (ArgumentException e)
                {
                    threw = e.Message.Contains("password file");
                }
                RRAssert.IsTrue(threw);
            }
            Console.WriteLine("PasswordFileShortLineTests.RunTestPasswordFileShortLine passed");
        }
    }
}
