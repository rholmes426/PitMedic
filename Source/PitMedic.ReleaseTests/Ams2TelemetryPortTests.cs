using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using PitMedic.Services;

internal static class Ams2TelemetryPortTests
{
    internal static void Run()
    {
        static void Check(bool result, string message)
        {
            if (!result) throw new Exception("AMS2 telemetry diagnostic: " + message);
        }

        // Two IPv4 rows, only one on AMS2's documented UDP port.
        byte[] v4 = new byte[4 + 2 * 12];
        BinaryPrimitives.WriteUInt32LittleEndian(v4, 2);
        v4[4] = 127; v4[7] = 1;
        BinaryPrimitives.WriteUInt16BigEndian(v4.AsSpan(8), 5606);
        BinaryPrimitives.WriteUInt32LittleEndian(v4.AsSpan(12), 42);
        BinaryPrimitives.WriteUInt16BigEndian(v4.AsSpan(20), 5607);
        var ipv4 = Ams2TelemetryPortDiagnostic.Parse(v4, false, 5606);
        Check(ipv4 is { Length: 1 } && ipv4[0].Pid == 42 && ipv4[0].Address.Equals(IPAddress.Loopback), "IPv4 filtering and byte order");

        byte[] v6 = new byte[4 + 28];
        BinaryPrimitives.WriteUInt32LittleEndian(v6, 1);
        v6[4] = 0xfe; v6[5] = 0x80; v6[19] = 1;
        BinaryPrimitives.WriteUInt32BigEndian(v6.AsSpan(20), 7);
        BinaryPrimitives.WriteUInt16BigEndian(v6.AsSpan(24), 5606);
        BinaryPrimitives.WriteUInt32LittleEndian(v6.AsSpan(28), 99);
        var ipv6 = Ams2TelemetryPortDiagnostic.Parse(v6, true, 5606);
        Check(ipv6 is { Length: 1 } && ipv6[0].Address.ScopeId == 7 && ipv6[0].Pid == 99, "IPv6 scope, port and PID");
        Check(Ams2TelemetryPortDiagnostic.Parse(v6[..^1], true, 5606) is null, "truncated table");
        BinaryPrimitives.WriteUInt32LittleEndian(v6, uint.MaxValue);
        Check(Ams2TelemetryPortDiagnostic.Parse(v6, true, 5606) is null, "invalid row count");
        Check(Ams2TelemetryPortDiagnostic.Parse(new byte[4], false, 5606) is { Length: 0 }, "empty table");
        Check(Ams2TelemetryPortDiagnostic.Parse(new byte[3], false, 5606) is null, "short header");
        Check(Ams2TelemetryPortDiagnostic.Parse(v4, false, 0) is null, "invalid port");
        string unavailable = Ams2TelemetryPortDiagnostic.Format(new(false, null), new(true, []), _ => null);
        Check(unavailable.Contains("IPv4: unavailable") && unavailable.Contains("IPv6: no listener found")
            && unavailable.Contains("does not prove a conflict") && unavailable.Contains("No changes were made"), "honest partial/unavailable state");
        string labels = Ams2TelemetryPortDiagnostic.Format(new(false, ipv4), new(true, ipv6), pid => pid == 42 ? "Example" : null);
        Check(labels.Contains("127.0.0.1:5606") && labels.Contains("PID 42") && labels.Contains("Example")
            && labels.Contains("process name unavailable"), "endpoint and unknown name rendering");

        if (OperatingSystem.IsWindows())
        {
            using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            int port = ((IPEndPoint)listener.LocalEndPoint!).Port;
            var live = Ams2TelemetryPortDiagnostic.ReadFamily(false, port);
            Check(live.Endpoints?.Any(x => x.Pid == (uint)Environment.ProcessId && x.Address.Equals(IPAddress.Loopback)) == true,
                "real Windows listener table reports this process and ephemeral IPv4 socket");
            if (Socket.OSSupportsIPv6)
            {
                using var listener6 = new Socket(AddressFamily.InterNetworkV6, SocketType.Dgram, ProtocolType.Udp);
                listener6.Bind(new IPEndPoint(IPAddress.IPv6Loopback, 0));
                int port6 = ((IPEndPoint)listener6.LocalEndPoint!).Port;
                var live6 = Ams2TelemetryPortDiagnostic.ReadFamily(true, port6);
                Check(live6.Endpoints?.Any(x => x.Pid == (uint)Environment.ProcessId && x.Address.Equals(IPAddress.IPv6Loopback)) == true,
                    "real Windows listener table reports this process and ephemeral IPv6 socket");
            }
        }
        Console.WriteLine("AMS2 read-only UDP port diagnostic tests passed.");
    }
}
