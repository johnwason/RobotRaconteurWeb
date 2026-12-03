using System;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: GetRandomString passed Length - 1 as the exclusive upper bound of Random.Next, so the last
    // character of the alphabet ('9') was never generated
    public static class RandomStringTests
    {
        public static void RunTestRandomStringUsesWholeAlphabet()
        {
            const string alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var node = new RobotRaconteurNode();
            try
            {
                string s = node.GetRandomString(100000);
                RRAssert.AreEqual(s.Length, 100000);
                RRAssert.IsTrue(s.All(c => alphabet.IndexOf(c) >= 0));
                // Each character is missing from 100000 draws with probability (61/62)^100000, effectively zero
                foreach (char c in alphabet)
                {
                    if (s.IndexOf(c) < 0)
                    {
                        Console.WriteLine("RandomStringTests: character '" + c + "' never generated");
                    }
                    RRAssert.IsTrue(s.IndexOf(c) >= 0);
                }
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("RandomStringTests.RunTestRandomStringUsesWholeAlphabet passed");
        }
    }
}
