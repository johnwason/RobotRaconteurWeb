using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-RD-14): PipeBroadcaster kept every ack for a packet number it was not waiting for,
    // so a client sending acks for packets that were never sent grew forward_backlog without bound (and SendPacket
    // searched it for every packet)
    public static class PipeBroadcasterAckTest
    {
        public static void TestBogusAcksIgnored()
        {
            var bt = typeof(PipeBroadcaster<double>);
            var b = RuntimeHelpers.GetUninitializedObject(bt);
            var endpoints_field = bt.GetField("endpoints", BindingFlags.NonPublic | BindingFlags.Instance);
            endpoints_field.SetValue(b, Activator.CreateInstance(endpoints_field.FieldType));
            var cep_type = bt.GetNestedType("connected_endpoint", BindingFlags.NonPublic);
            if (cep_type.IsGenericTypeDefinition) cep_type = cep_type.MakeGenericType(typeof(double));
            var cep = Activator.CreateInstance(cep_type, new object[] { null });
            var ack = bt.GetMethod("PacketAckReceived", BindingFlags.NonPublic | BindingFlags.Instance);
            var forward_backlog = (IList)cep_type.GetField("forward_backlog").GetValue(cep);
            var active_sends = (IList)cep_type.GetField("active_sends").GetValue(cep);

            for (uint i = 0; i < 10000; i++)
            {
                ack.Invoke(b, new object[] { cep, 1000 + i });
            }
            RRAssert.AreEqual(forward_backlog.Count, 0);

            // An ack that arrives while its packet is still being sent is kept
            active_sends.Add(new object());
            ack.Invoke(b, new object[] { cep, 5u });
            RRAssert.AreEqual(forward_backlog.Count, 1);
            ack.Invoke(b, new object[] { cep, 6u });
            RRAssert.AreEqual(forward_backlog.Count, 1);
            Console.WriteLine("PipeBroadcasterAckTest.TestBogusAcksIgnored passed");
        }
    }
}
