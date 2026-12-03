using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;

namespace RobotRaconteurSharp.Test
{
    // A raw Robot Raconteur stream peer for protocol tests: writes and reads version 2 messages on a TCP socket
    public class RawStreamClient : IDisposable
    {
        public readonly TcpClient client;
        public readonly NetworkStream stream;
        public readonly NodeID node_id = NodeID.NewUniqueID();

        RawStreamClient(TcpClient c)
        {
            client = c;
            stream = c.GetStream();
        }

        // receive_buffer > 0 sets a small socket receive buffer, for a peer that stops reading
        public static async Task<RawStreamClient> Connect(TcpTransport t, int receive_buffer = 0)
        {
            var u = TransportUtil.ParseConnectionUrl(t.ServerListenUrls.First(x => !x.Contains("[")) + "&service=RobotRaconteurServiceIndex");
            var c = new TcpClient(AddressFamily.InterNetwork);
            if (receive_buffer > 0) c.Client.ReceiveBufferSize = receive_buffer;
            await c.ConnectAsync("127.0.0.1", u.port).ConfigureAwait(false);
            return new RawStreamClient(c);
        }

        public Message NewMessage(MessageEntryType type, string member, string service_path = "", uint sender_ep = 0, uint receiver_ep = 0, NodeID receiver = null)
        {
            var m = new Message();
            m.header = new MessageHeader();
            m.header.SenderNodeID = node_id;
            m.header.ReceiverNodeID = receiver ?? NodeID.Any;
            m.header.SenderEndpoint = sender_ep;
            m.header.ReceiverEndpoint = receiver_ep;
            var e = new MessageEntry(type, member);
            e.ServicePath = service_path;
            m.entries.Add(e);
            return m;
        }

        public static byte[] Serialize(Message m)
        {
            uint size = m.ComputeSize();
            var ms = new MemoryStream();
            using (var w = new ArrayBinaryWriter(ms, (int)size))
            {
                m.Write(w);
            }
            return ms.ToArray();
        }

        public Task Send(params Message[] m)
        {
            var b = m.SelectMany(x => Serialize(x)).ToArray();
            return stream.WriteAsync(b, 0, b.Length);
        }

        async Task<bool> ReadExactly(byte[] b, int offset, int count, CancellationToken cancel)
        {
            int n = 0;
            while (n < count)
            {
                int r = await stream.ReadAsync(b, offset + n, count - n, cancel).ConfigureAwait(false);
                if (r == 0) return false;
                n += r;
            }
            return true;
        }

        // The next message, or null when the peer closed the connection
        public async Task<Message> Receive(int timeout_ms = 5000)
        {
            using (var cancel = new CancellationTokenSource(timeout_ms))
            {
                try
                {
                    var head = new byte[8];
                    if (!await ReadExactly(head, 0, 8, cancel.Token).ConfigureAwait(false)) return null;
                    int size = BitConverter.ToInt32(head, 4);
                    var b = new byte[size];
                    Array.Copy(head, b, 8);
                    if (!await ReadExactly(b, 8, size - 8, cancel.Token).ConfigureAwait(false)) return null;
                    var ms = new MemoryStream(b);
                    var r = new ArrayBinaryReader(ms, size);
                    var m = new Message();
                    m.Read(r);
                    return m;
                }
                catch (OperationCanceledException)
                {
                    throw new TimeoutException("No message received");
                }
                catch (IOException)
                {
                    return null;
                }
            }
        }

        // CreateConnection with the node, returns the reply
        public async Task<Message> CreateConnection()
        {
            await Send(NewMessage(MessageEntryType.StreamOp, "CreateConnection")).ConfigureAwait(false);
            return await Receive().ConfigureAwait(false);
        }

        // Read until the peer closes the connection; false if it stays open for timeout_ms
        public async Task<bool> WaitClosed(int timeout_ms = 5000)
        {
            var end = DateTime.UtcNow.AddMilliseconds(timeout_ms);
            while (DateTime.UtcNow < end)
            {
                try
                {
                    var m = await Receive((int)Math.Max(1, (end - DateTime.UtcNow).TotalMilliseconds)).ConfigureAwait(false);
                    if (m == null) return true;
                }
                catch (TimeoutException)
                {
                    return false;
                }
            }
            return false;
        }

        public void Dispose()
        {
            client.Dispose();
        }
    }
}
