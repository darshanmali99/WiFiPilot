using System;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
namespace WiFiPilot
{
internal class Radio
{
    public byte[] Mac;
    public string Band;
    public int Signal, Channel;
    public static string Frequency(int mhz, out int ch)
    {
        ch = 0;
        if (mhz == 2484)
        {
            ch = 14;
            return "2.4";
        }
        if (mhz >= 2412 && mhz <= 2472)
        {
            ch = (mhz - 2407) / 5;
            return "2.4";
        }
        if (mhz >= 5000 && mhz < 5925)
        {
            ch = (mhz - 5000) / 5;
            return "5";
        }
        if (mhz >= 5925 && mhz <= 7125)
        {
            ch = mhz == 5935 ? 2 : (mhz - 5950) / 5;
            return "6";
        }
        return "?";
    }
}
internal sealed class Link : Radio
{
    public Guid Id;
    public IPAddress Gateway;
    public string Name, Profile, Phy;
    public byte[] Ssid;
    public bool Personal;
    public string SwitchNote;
    public double Rx, Tx;
    public List<Radio> Visible = new List<Radio>();
    public bool Same(Link b)
    {
        return b != null && Id == b.Id && Profile == b.Profile && Ssid.SequenceEqual(b.Ssid);
    }
    public bool Stable(Link b)
    {
        return Same(b) && Mac.SequenceEqual(b.Mac) && Band == b.Band;
    }
    public Radio Target(string band)
    {
        return Visible.Where(r => r.Band == band).OrderByDescending(r => r.Signal).FirstOrDefault();
    }
    public bool CanRequest(string band)
    {
        return Personal && Profile.Length > 0 &&
               (band == "Auto" || ((band == "5" || band == "2.4") && band != Band && Target(band) != null));
    }
}
internal static class SwitchSupport
{
    // Windows authenticates with the existing profile; the app never reads its key.
    internal static string Reason(string profile, int mode, int bssType, int secure, int oneX, int auth, int cipher)
    {
        if (String.IsNullOrEmpty(profile) || mode != 0)
            return "Save this Wi-Fi network in Windows, then reconnect and refresh.";
        if (bssType != 1)
            return "Band selection needs a normal Wi-Fi access point connection.";
        if (oneX != 0 || auth == 3 || auth == 6 || auth == 8 || auth == 11)
            return "This appears to be an enterprise Wi-Fi profile. Choose the band in Windows or ask your network administrator.";
        if (secure == 0 || cipher == 0)
            return "This Wi-Fi connection has no supported encryption. Choose the band in Windows.";
        if (auth != 4 && auth != 7 && auth != 9)
            return "This Wi-Fi security type is not supported for band selection. Choose the band in Windows.";
        return null;
    }
}
internal sealed class Wifi : IDisposable
{
    IntPtr handle;
    static readonly IntPtr Z = IntPtr.Zero;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Request
    {
        public int mode;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string profile;
        public IntPtr ssid, list;
        public int type, flags;
    }
    [DllImport("wlanapi.dll")]
    static extern int WlanOpenHandle(int v, IntPtr z, out int api, out IntPtr h);
    [DllImport("wlanapi.dll")]
    static extern int WlanCloseHandle(IntPtr h, IntPtr z);
    [DllImport("wlanapi.dll")]
    static extern int WlanQueryInterface(IntPtr h, ref Guid id, int opcode, IntPtr z, out int size, out IntPtr data,
                                         IntPtr type);
    [DllImport("wlanapi.dll")]
    static extern void WlanFreeMemory(IntPtr p);
    [DllImport("wlanapi.dll")]
    static extern int WlanScan(IntPtr h, ref Guid id, IntPtr ssid, IntPtr ie, IntPtr z);
    [DllImport("wlanapi.dll")]
    static extern int WlanGetNetworkBssList(IntPtr h, ref Guid id, IntPtr ssid, int type, int secure, IntPtr z,
                                            out IntPtr list);
    [DllImport("wlanapi.dll")]
    static extern int WlanConnect(IntPtr h, ref Guid id, ref Request req, IntPtr z);
    public Wifi()
    {
        int ver;
        Check(WlanOpenHandle(2, Z, out ver, out handle));
    }
    public void Dispose()
    {
        if (handle != Z)
            WlanCloseHandle(handle, Z);
        handle = Z;
    }
    static void Check(int err)
    {
        if (err == 5)
            throw new InvalidOperationException("Windows blocked Wi-Fi details. Check Settings > Privacy & security " +
                                                "> Location and desktop app access.");
        if (err != 0)
            throw new InvalidOperationException("Windows Wi-Fi service returned code " + err +
                                                ". Check the connection and refresh.");
    }
    static byte[] Bytes(IntPtr p, int offset, int length)
    {
        var b = new byte[length];
        Marshal.Copy(IntPtr.Add(p, offset), b, 0, length);
        return b;
    }
    static int I(IntPtr p, int off)
    {
        return Marshal.ReadInt32(p, off);
    }
    public Link Read(bool scan)
    {
        var nics = NetworkInterface.GetAllNetworkInterfaces()
                       .Where(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 &&
                                   n.OperationalStatus == OperationalStatus.Up)
                       .ToList();
        if (nics.Count != 1)
            throw new InvalidOperationException("Connect one Wi-Fi adapter in Windows, then click Refresh.");
        var nic = nics[0];
        Guid id = new Guid(nic.Id);
        if (scan)
        {
            Check(WlanScan(handle, ref id, Z, Z, Z));
            Thread.Sleep(3800);
        }
        int size;
        IntPtr p;
        Check(WlanQueryInterface(handle, ref id, 7, Z, out size, out p, Z));
        var a = new Link { Id = id, Band = "?" };
        try
        {
            // WLAN_CONNECTION_ATTRIBUTES has fixed-width inline arrays (no pointers).
            if (size < 604 || I(p, 0) != 1 || I(p, 520) < 1 || I(p, 520) > 32)
                throw new InvalidOperationException("No active Wi-Fi connection. Refresh after reconnecting.");
            a.Profile = Marshal.PtrToStringUni(IntPtr.Add(p, 8), 256).Split('\0')[0];
            a.Ssid = Bytes(p, 524, I(p, 520));
            a.Name = new string(Encoding.UTF8.GetString(a.Ssid)
                                    .Where(c => !char.IsControl(c) && Char.GetUnicodeCategory(c) !=
                                                                          System.Globalization.UnicodeCategory.Format)
                                    .ToArray());
            a.Mac = Bytes(p, 560, 6);
            int phy = I(p, 568);
            a.Phy = phy == 7    ? "802.11n"
                    : phy == 8  ? "802.11ac"
                    : phy == 10 ? "802.11ax"
                    : phy == 11 ? "802.11be"
                                : "802.11";
            a.Signal = Math.Max(0, Math.Min(100, I(p, 576)));
            a.Rx = (uint)I(p, 580) / 1000.0;
            a.Tx = (uint)I(p, 584) / 1000.0;
            a.SwitchNote = SwitchSupport.Reason(a.Profile, I(p, 4), I(p, 556), I(p, 588), I(p, 592),
                                                I(p, 596), I(p, 600));
            a.Personal = a.SwitchNote == null;
        }
        finally
        {
            WlanFreeMemory(p);
        }
        a.Gateway = nic.GetIPProperties()
                        .GatewayAddresses.Select(g => g.Address)
                        .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork);
        // Scope the BSS query to the active raw SSID. Never request profile XML or keys.
        IntPtr name = Marshal.AllocHGlobal(36);
        try
        {
            Marshal.Copy(new byte[36], 0, name, 36);
            Marshal.WriteInt32(name, a.Ssid.Length);
            Marshal.Copy(a.Ssid, 0, IntPtr.Add(name, 4), a.Ssid.Length);
            int result = WlanGetNetworkBssList(handle, ref id, name, 1, a.Personal ? 1 : 0, Z, out p);
            if (result == 0)
            {
                try
                {
                    int total = I(p, 0), count = I(p, 4);
                    for (int i = 0; i < count && i < 2048; i++)
                    {
                        // WLAN_BSS_ENTRY is 360 bytes. Ignore variable beacon information.
                        int at = 8 + 360 * i;
                        if (at + 360 > total)
                            break;
                        if (I(p, at) != a.Ssid.Length || !Bytes(p, at + 4, a.Ssid.Length).SequenceEqual(a.Ssid))
                            continue;
                        int ch;
                        var band = Radio.Frequency(I(p, at + 92) / 1000, out ch);
                        var r =
                            new Radio { Mac = Bytes(p, at + 40, 6), Band = band, Channel = ch, Signal = I(p, at + 60) };
                        if (r.Signal < 0 || r.Signal > 100 || band == "?")
                            continue;
                        if (r.Mac.SequenceEqual(a.Mac))
                        {
                            a.Band = band;
                            a.Channel = ch;
                        }
                        if (a.Personal && (Marshal.ReadInt16(p, at + 88) & 16) != 0)
                            a.Visible.Add(r);
                    }
                }
                finally
                {
                    WlanFreeMemory(p);
                }
            }
        }
        finally
        {
            Marshal.FreeHGlobal(name);
        }
        if (a.Channel == 0 && WlanQueryInterface(handle, ref id, 8, Z, out size, out p, Z) == 0)
        {
            try
            {
                if (size >= 4)
                    a.Channel = I(p, 0);
            }
            finally
            {
                WlanFreeMemory(p);
            }
        }
        return a;
    }
    public Link Switch(Link original, string band)
    {
        Link a = Read(true);
        if (!original.Same(a) || !a.CanRequest(band))
            throw new InvalidOperationException("Network or band availability changed. Refresh before trying again.");
        IntPtr b = Z;
        try
        {
            if (band != "Auto")
            {
                byte[] list = { 0x80, 1, 18, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
                Array.Copy(a.Target(band).Mac, 0, list, 12, 6);
                b = Marshal.AllocHGlobal(list.Length);
                Marshal.Copy(list, 0, b, list.Length);
            }
            var req = new Request { profile = a.Profile, type = 1, list = b };
            Check(WlanConnect(handle, ref a.Id, ref req, Z));
        }
        finally
        {
            if (b != Z)
                Marshal.FreeHGlobal(b);
        }
        for (int i = 0; i < 6; i++)
        {
            Thread.Sleep(2000);
            Link actual = null;
            try
            {
                actual = Read(false);
            }
            catch (InvalidOperationException)
            {
            }
            if (actual == null)
                continue;
            if (!original.Same(actual))
                throw new InvalidOperationException("The active network changed. Check Windows Wi-Fi.");
            if (i >= 1 && (band == "Auto" || band == actual.Band))
                return actual;
        }
        throw new InvalidOperationException("Switch not confirmed. Check Wi-Fi in Windows and reconnect if needed.");
    }
}
}
