using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace VLKT.Core;

public record RoomListing(string Address, int Port, int Players, string Name);

public sealed class RoomDiscovery : IDisposable
{
    public const int Port = 47777;
    private readonly bool _browse;
    private readonly Action<string> _log;
    private UdpClient? _socket;
    private IPAddress? _local, _broadcast;
    private double _retry;
    private int _interfaceIndex;
    private readonly Dictionary<(string, int), (RoomListing Room, double Seen)> _rooms = new();

    public RoomDiscovery(bool browse, Action<string> log) => (_browse, _log) = (browse, log);

    public static IPAddress Broadcast(IPAddress ip, IPAddress mask) =>
        new(ip.GetAddressBytes().Zip(mask.GetAddressBytes(), (a,b) => (byte)(a | ~b)).ToArray());

    private bool Open(double now)
    {
        if (_socket != null && now < _retry) return true;
        if (now < _retry) return false;
        _retry = now + 8;
        var adapter = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n =>
            n.OperationalStatus == OperationalStatus.Up &&
            (n.Name + n.Description).Contains("Radmin", StringComparison.OrdinalIgnoreCase));
        var address = adapter?.GetIPProperties().UnicastAddresses.FirstOrDefault(a =>
            a.Address.AddressFamily == AddressFamily.InterNetwork && a.Address.GetAddressBytes()[0] == 26);
        if (address == null) { Dispose(); _retry = now + 8; return false; }
        int index = adapter!.GetIPProperties().GetIPv4Properties().Index;
        if (_socket != null && address.Address.Equals(_local) && index == _interfaceIndex) return true;
        _interfaceIndex = index;
        Dispose();
        _retry = now + 8;
        _local = address.Address;
        _broadcast = Broadcast(_local, address.IPv4Mask);
        _socket = new UdpClient(AddressFamily.InterNetwork);
        _socket.Client.Blocking = false;
        if (_browse)
        {
            _socket.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.PacketInformation, true);
            _socket.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
        }
        else
        {
            _socket.EnableBroadcast = true;
            _socket.Client.Bind(new IPEndPoint(_local, 0));
        }
        _log($"[Room] Radmin {(_browse ? "browse" : "advertise")} UDP {Port}");
        return true;
    }

    public static RoomListing? Parse(string message, IPAddress source)
    {
        if (message.Length > 128 || source.AddressFamily != AddressFamily.InterNetwork ||
            source.GetAddressBytes()[0] != 26) return null;
        var parts = message.Split('|');
        if (parts.Length != 4 || parts[0] != $"VLKT/{NetProtocol.Version}" ||
            !int.TryParse(parts[1], out int port) || port is < 1 or > 65535 ||
            !int.TryParse(parts[2], out int players) || players is < 0 or > 4 ||
            parts[3].Length is < 1 or > 24 || parts[3].Any(char.IsControl)) return null;
        return new(source.ToString(), port, players, parts[3]);
    }

    public bool Tick(double now, int port = 0, int count = 0, string name = "")
    {
        foreach (var key in _rooms.Where(p => now - p.Value.Seen > 5).Select(p => p.Key).ToArray())
            _rooms.Remove(key);
        try
        {
            if (!Open(now)) return false;
            if (!_browse)
            {
                var packet = Encoding.UTF8.GetBytes($"VLKT/{NetProtocol.Version}|{port}|{count}|{name}");
                _socket!.Send(packet, packet.Length, new IPEndPoint(_broadcast!, Port));
                return true;
            }
            var socket = _socket!.Client;
            var buffer = new byte[256];
            for (int i = 0; i < 32 && socket.Poll(0, SelectMode.SelectRead); i++)
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                var flags = SocketFlags.None;
                int size = socket.ReceiveMessageFrom(buffer, 0, buffer.Length, ref flags, ref from, out var info);
                if (info.Interface != _interfaceIndex || !info.Address.Equals(_broadcast)) continue;
                var room = Parse(Encoding.UTF8.GetString(buffer, 0, size), ((IPEndPoint)from).Address);
                if (room != null) _rooms[(room.Address, room.Port)] = (room, now);
            }
            return true;
        }
        catch (Exception ex) when (ex is SocketException or NetworkInformationException or PlatformNotSupportedException)
        {
            _log($"[Room] {ex.Message}");
            Dispose();
            _retry = now + 8;
            return false;
        }
    }

    public IEnumerable<RoomListing> Rooms => _rooms.Values.Select(v => v.Room);
    public void Dispose()
    {
        _socket?.Dispose();
        _socket = null;
        _rooms.Clear();
        _retry = 0;
    }
}
