using System;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-UA-16): the 404 answer to a connection that is neither Robot Raconteur nor a
    // WebSocket upgrade had no blank line after its status line, so it was not a complete HTTP response
    public static class Http404ResponseTest
    {
        public static async Task TestHttp404HasBlankLine()
        {
            var node = new RobotRaconteurNode();
            try
            {
                var t = new TcpTransport(node);
                t.StartServer(0);
                node.RegisterTransport(t);
                var u = TransportUtil.ParseConnectionUrl(t.ServerListenUrls.First(x => !x.Contains("[")) + "&service=RobotRaconteurServiceIndex");
                using (var c = new TcpClient(AddressFamily.InterNetwork))
                {
                    await c.ConnectAsync("127.0.0.1", u.port);
                    var s = c.GetStream();
                    var req = Encoding.ASCII.GetBytes("HEAD / HTTP/1.1\r\n\r\n");
                    await s.WriteAsync(req, 0, req.Length);
                    var buf = new byte[4096];
                    int n = 0;
                    bool reset = false;
                    using (var cancel = new CancellationTokenSource(5000))
                    {
                        while (true)
                        {
                            int r;
                            try
                            {
                                r = await s.ReadAsync(buf, n, buf.Length - n, cancel.Token);
                            }
                            catch (System.IO.IOException e) when (e.InnerException is SocketException se &&
                                                                  se.SocketErrorCode == SocketError.ConnectionReset)
                            {
                                // The server closes without reading the request, which resets the connection. On
                                // Windows the reset can discard the response before it is read
                                reset = true;
                                break;
                            }
                            if (r == 0) break;
                            n += r;
                        }
                    }
                    if (reset && n == 0)
                    {
                        Console.WriteLine("Http404ResponseTest.TestHttp404HasBlankLine skipped: connection reset before the response was read");
                        return;
                    }
                    var resp = Encoding.ASCII.GetString(buf, 0, n);
                    RRAssert.IsTrue(resp.StartsWith("HTTP/1.1 404"));
                    RRAssert.IsTrue(resp.EndsWith("\r\n\r\n"));
                }
            }
            finally
            {
                node.Shutdown();
            }
            Console.WriteLine("Http404ResponseTest.TestHttp404HasBlankLine passed");
        }
    }
}
