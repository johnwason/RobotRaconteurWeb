using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-UA-10): an rr+ws connect that timed out waiting for the HTTP upgrade left the
    // ClientWebSocket connecting, so its socket stayed open until the peer closed it (one per attempt)
    public static class WebSocketConnectTimeoutTest
    {
        public static async Task TestWebSocketConnectTimeoutClosesSocket()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var node = new RobotRaconteurNode();
            try
            {
                var t = new TcpTransport(node);
                t.DefaultConnectTimeout = 1000;
                node.RegisterTransport(t);
                var accept = listener.AcceptTcpClientAsync();
                var connect = node.ConnectService("rr+ws://127.0.0.1:" + port + "/?service=nothing");
                using (var peer = await accept)
                {
                    bool failed = false;
                    try
                    {
                        await connect;
                    }
                    catch (Exception)
                    {
                        failed = true;
                    }
                    RRAssert.IsTrue(failed);
                    // The peer never answers the upgrade: the client must close its socket
                    var s = peer.GetStream();
                    var buf = new byte[4096];
                    bool closed = false;
                    using (var cancel = new CancellationTokenSource(5000))
                    {
                        try
                        {
                            while (await s.ReadAsync(buf, 0, buf.Length, cancel.Token) > 0) { }
                            closed = true;
                        }
                        catch (IOException) { closed = true; }
                        catch (OperationCanceledException) { }
                    }
                    RRAssert.IsTrue(closed);
                }
            }
            finally
            {
                node.Shutdown();
                listener.Stop();
            }
            Console.WriteLine("WebSocketConnectTimeoutTest.TestWebSocketConnectTimeoutClosesSocket passed");
        }

        // Same for BrowserWebSocketTransport, which did not have the fix
        public static async Task TestBrowserWebSocketConnectTimeoutClosesSocket()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var node = new RobotRaconteurNode();
            try
            {
                var t = new BrowserWebSocketTransport(node);
                t.DefaultConnectTimeout = 1000;
                node.RegisterTransport(t);
                var accept = listener.AcceptTcpClientAsync();
                var connect = node.ConnectService("rr+ws://127.0.0.1:" + port + "/?service=nothing");
                using (var peer = await accept)
                {
                    bool failed = false;
                    try
                    {
                        await connect;
                    }
                    catch (Exception)
                    {
                        failed = true;
                    }
                    RRAssert.IsTrue(failed);
                    // The peer never answers the upgrade: the client must close its socket
                    var s = peer.GetStream();
                    var buf = new byte[4096];
                    bool closed = false;
                    using (var cancel = new CancellationTokenSource(5000))
                    {
                        try
                        {
                            while (await s.ReadAsync(buf, 0, buf.Length, cancel.Token) > 0) { }
                            closed = true;
                        }
                        catch (IOException) { closed = true; }
                        catch (OperationCanceledException) { }
                    }
                    RRAssert.IsTrue(closed);
                }
            }
            finally
            {
                node.Shutdown();
                listener.Stop();
            }
            Console.WriteLine("WebSocketConnectTimeoutTest.TestBrowserWebSocketConnectTimeoutClosesSocket passed");
        }
    }
}
