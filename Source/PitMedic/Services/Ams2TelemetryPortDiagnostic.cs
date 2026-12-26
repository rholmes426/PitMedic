using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

namespace PitMedic.Services;

// On-demand, local-only inspection. A bound UDP socket is evidence, not a proven conflict.
internal static class Ams2TelemetryPortDiagnostic
{
    internal const string Id = "ams2-moza-simhub-udp-conflict";
    internal const int Port = 5606;
    internal const string Title = "MOZA / SimHub telemetry is missing";
    internal const string Description = "Check UDP port 5606 while AMS2 and your telemetry apps are running. This reads current local listeners only; it does not stop apps, change ports, or modify your settings.";
    private const uint InsufficientBuffer = 122;
    private const int MaxTableBytes = 4 * 1024 * 1024;
    private const int MaxDisplayedRows = 24;

    internal sealed record Endpoint(IPAddress Address, uint Pid);
    internal sealed record FamilySnapshot(bool Ipv6, IReadOnlyList<Endpoint>? Endpoints);

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetExtendedUdpTable(IntPtr table, ref uint size,
        [MarshalAs(UnmanagedType.Bool)] bool order, uint addressFamily, int tableClass, uint reserved);

    internal static string Check() => Format(ReadFamily(false, Port), ReadFamily(true, Port), ProcessLabel);

    internal static FamilySnapshot ReadFamily(bool ipv6, int port)
    {
        if (!OperatingSystem.IsWindows()) return new(ipv6, null);
        uint size = 0;
        // AF_INET / AF_INET6; UDP_TABLE_OWNER_PID = 1.
        var family = ipv6 ? 23u : 2u;
        var result = GetExtendedUdpTable(IntPtr.Zero, ref size, false, family, 1, 0);
        if (result != InsufficientBuffer) return new(ipv6, null);
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (size < 4 || size > MaxTableBytes) return new(ipv6, null);
            uint capacity = size;
            var table = Marshal.AllocHGlobal((int)capacity);
            try
            {
                result = GetExtendedUdpTable(table, ref size, false, family, 1, 0);
                if (result == InsufficientBuffer) continue;
                if (result != 0 || size < 4 || size > capacity) return new(ipv6, null);
                var bytes = new byte[(int)size];
                Marshal.Copy(table, bytes, 0, bytes.Length);
                return new(ipv6, Parse(bytes, ipv6, port));
            }
            finally { Marshal.FreeHGlobal(table); }
        }
        return new(ipv6, null);
    }

    // All fields are DWORDs except the 16-byte IPv6 address. The table starts
    // with the DWORD count; network-order port occupies the first two bytes.
    // IPv6 scope ID is network order; process IDs and count are host order.
    internal static Endpoint[]? Parse(ReadOnlySpan<byte> table, bool ipv6, int port)
    {
        var rowLength = ipv6 ? 28 : 12;
        if (port is < 1 or > 65535 || table.Length < 4 || table.Length > MaxTableBytes) return null;
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(table);
        if (count > (uint)((table.Length - 4) / rowLength)) return null;
        var endpoints = new List<Endpoint>();
        for (int i = 0; i < (int)count; i++)
        {
            var row = table.Slice(4 + i * rowLength, rowLength);
            int portOffset = ipv6 ? 20 : 4;
            if (BinaryPrimitives.ReadUInt16BigEndian(row[portOffset..]) != port) continue;
            var address = ipv6
                ? new IPAddress(row[..16], BinaryPrimitives.ReadUInt32BigEndian(row[16..]))
                : new IPAddress(row[..4]);
            endpoints.Add(new(address, BinaryPrimitives.ReadUInt32LittleEndian(row[(portOffset + 4)..])));
        }
        return endpoints.Distinct().ToArray();
    }

    private static string? ProcessLabel(uint pid)
    {
        if (pid == 0 || pid > int.MaxValue) return null;
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return process.ProcessName; // Snapshot label only; an exited PID may have been reused.
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception
            or NotSupportedException or UnauthorizedAccessException) { return null; }
    }

    internal static string Format(FamilySnapshot v4, FamilySnapshot v6, Func<uint, string?> processLabel)
    {
        var text = new StringBuilder("UDP 5606 — local listeners (snapshot)\n");
        foreach (var snapshot in new[] { v4, v6 })
        {
            string family = snapshot.Ipv6 ? "IPv6" : "IPv4";
            if (snapshot.Endpoints is null) { text.AppendLine(family + ": unavailable"); continue; }
            if (snapshot.Endpoints.Count == 0) { text.AppendLine(family + ": no listener found"); continue; }
            foreach (var item in snapshot.Endpoints.Take(MaxDisplayedRows))
            {
                string? name = processLabel(item.Pid);
                text.AppendLine($"{family}: {new IPEndPoint(item.Address, Port)} · PID {item.Pid} · {name ?? "process name unavailable"}");
            }
            if (snapshot.Endpoints.Count > MaxDisplayedRows) text.AppendLine($"{family}: additional listeners not shown");
        }
        text.AppendLine().AppendLine("A listener or shared port does not prove a conflict. Process names are best-effort snapshot labels.")
            .Append("If FFB works but telemetry does not, check AMS2's Project CARS 2 shared memory and UDP protocol, and UDP frequency 1. If SimHub is the intended listener, follow MOZA's forwarding instructions to a separate local port. No changes were made.");
        return text.ToString();
    }
}
