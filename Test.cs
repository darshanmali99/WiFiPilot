using System;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace WiFiPilot
{
internal class Timing
{
    public List<long> Times = new List<long>();
    public double Average
    {
        get {
            return Times.Count == 0 ? double.NaN : Times.Average();
        }
    }
    public double Jitter
    {
        get {
            return Times.Count < 2 ? double.NaN : Times.Skip(1).Zip(Times, (x, y) => (double)Math.Abs(x - y)).Average();
        }
    }
    public string Row
    {
        get {
            if (Times.Count == 0)
                return "No replies    ·    Ping may be blocked";
            return String.Format(
                "{0:0.#} ms avg    ·    {1} ms peak    ·    {2} jitter    ·    {3}/20 replies    ·    {4}% loss",
                Average, Times.Max(), Times.Count > 1 ? Jitter.ToString("0.#") + " ms" : "—", Times.Count,
                (20 - Times.Count) * 5);
        }
    }
    public void PingOnce(IPAddress ip)
    {
        if (ip == null)
            return;
        try
        {
            using (var ping = new Ping())
            {
                var reply = ping.Send(ip, 800);
                if (reply.Status == IPStatus.Success)
                    Times.Add(reply.RoundtripTime);
            }
        }
        catch (PingException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }
}
internal sealed class Result
{
    public Link Start, End;
    public bool Changed, Online, OtherRoute;
    public double? Down, Up;
    public Timing Local = new Timing(), Internet = new Timing();
    public Series Downloads = new Series(), Uploads = new Series();
    public bool Variable
    {
        get {
            return Downloads.Variable || Uploads.Variable;
        }
    }
    public bool Comparable
    {
        get {
            return !Variable && Online && !Changed && !OtherRoute && Down.HasValue && Up.HasValue;
        }
    }
    public string PlanText(double plan)
    {
        if (!Comparable || plan <= 0)
            return "";
        return String.Format("{0:0}% of {1:0.##} Mbps", 100 * Down.Value / plan, plan);
    }
    public Finding Diagnose(double plan)
    {
        if (Changed)
            return new Finding(
                "Wi-Fi changed during the test",
                "The laptop moved to another band or access point. These numbers may mix two connections.",
                "Stay in one spot. Click Refresh, then repeat the test.",
                "We need a steady connection to check the laptop.", true);
        if (OtherRoute && Online)
            return new Finding("Another connection is active",
                               "Ethernet, a VPN or another adapter may have carried the internet test.",
                               "Check the active connection. Use Local test to check just the Wi-Fi link.",
                               "These speeds alone cannot tell us how well the laptop’s Wi-Fi works.", true);
        if (Online && (!Down.HasValue || !Up.HasValue))
            return new Finding("The speed test was incomplete",
                               "A transfer did not finish. A dash means no reading was available.",
                               "Open a web page to check for a Wi-Fi sign-in screen. Then run the speed test again.",
                               "If websites work, the test service may be temporarily unreachable.", true);
        if (Variable)
            return new Finding(
                "Speeds varied across the test",
                "The fastest and slowest readings differed by over 30% of the middle reading. The cards show the " +
                "middle speeds.",
                "Pause background transfers and repeat in the same spot. Compare the ranges before changing bands.",
                "Variation alone does not show a laptop fault. Plan and device comparisons are paused for this run.",
                true);
        if (Start.Gateway == null || Local.Times.Count == 0)
            return new Finding(
                "Router delay is unknown",
                Start.Gateway == null ? "Windows did not report an IPv4 router address."
                                      : "The router did not answer any pings. Some routers block ping requests.",
                "Check whether a web page opens. If it does, use download and upload results to compare rooms.",
                "Missing replies alone do not show a laptop fault.", true);
        var two = End.Target("2.4");
        var five = End.Target("5");
        bool canTwo = End.CanRequest("2.4") && two != null && two.Signal >= End.Signal + 10;
        bool canFive = End.CanRequest("5") && five != null && five.Signal >= 50;
        bool slow = Online && plan > 0 && Down.Value < plan * 0.75;
        bool uneven = Local.Times.Count < 19 || Local.Average > 30 || Local.Jitter > 25 || Local.Times.Max() > 150;
        if (End.Signal < 45)
            return new Finding(
                "Weak Wi-Fi in this spot",
                String.Format("Signal was {0}%{1}. Distance or walls may be slowing the connection.", End.Signal,
                              End.Band == "?" ? "" : " on " + End.Band + " GHz"),
                canTwo ? "Try 2.4 GHz below. Its signal is " + two.Signal + "%. Repeat the same test here and compare."
                       : "Move closer to the router and repeat the same test. Compare the signal and delay.",
                "If it improves near the router, coverage is a likely factor. Test another device here too.", true);
        if (uneven)
            return new Finding(
                "Router replies were uneven",
                Local.Times.Count < 19
                    ? String.Format(
                          "The router answered {0} of 20 checks. This can be a sign of an unstable connection.",
                          Local.Times.Count)
                    : String.Format("Router replies took {0:0.#} ms on average and up to {1} ms. You may feel pauses.",
                                    Local.Average, Local.Times.Max()),
                canFive ? "Try 5 GHz below, then repeat the local test in this spot. Look for fewer delays."
                        : "Repeat Local test near the router. If delay drops, try a more open router position.",
                "Interference, the router or this laptop can all cause delays. Compare another device here.", true);
        if (Online && Internet.Times.Count == 0)
            return new Finding("Internet delay is unknown",
                               "Both speed tests worked. The internet server did not answer pings.",
                               "Use transfer speeds to compare rooms. Some networks filter ping requests.",
                               "The laptop reached the test service. Missing pings alone do not show a fault.", true);
        if (Online &&
            (Internet.Times.Count < 19 || Internet.Average > 120 || Internet.Jitter > 40 || Internet.Times.Max() > 300))
            return new Finding(
                "Internet replies were uneven",
                String.Format(
                    "The router responded steadily. The internet test got {0}/20 replies, averaging {1:0.#} ms.",
                    Internet.Times.Count, Internet.Average),
                "Pause large uploads and downloads. Repeat the test before a call or game.",
                "If other devices also lag beside the router, ask your provider to check the line.", true);
        if ((Online && Internet.Times.Count < 20) || Local.Times.Count < 20)
            return new Finding("A reply was missed",
                               "One or both paths returned 19 of 20 replies. One short test can vary.",
                               "Repeat in the same spot. Look for repeated losses before changing settings.",
                               "One missed reply cannot identify a faulty device.", true);
        if (End.Band == "2.4" && canFive && (!Online || plan <= 0 || slow))
            return new Finding(
                "Try 5 GHz in this room",
                "You’re on 2.4 GHz. This laptop also sees 5 GHz at " + five.Signal + "% signal.",
                "Choose 5 GHz below, confirm the switch and run a speed test. Keep the band that works better.",
                "Your router replied steadily. Compare both bands before changing laptop settings.", false);
        if (slow)
            return new Finding(
                "Download is below your plan",
                String.Format("You measured {0:0.#} of {1:0.##} Mbps. Your router replied steadily in this test.", Down,
                              plan),
                "Pause downloads and cloud backups. Retest near the router and compare a second device.",
                "If only this laptop stays slow, check Task Manager for apps using the network.", true);
        if (!Online)
            return new Finding(
                "Local Wi-Fi looks steady", "All 20 router checks came back. This test did not measure internet speed.",
                "Select Run speed test for download and upload. Try the same test in the room where you notice lag.",
                "The laptop reached your router reliably during this short test.", false);
        return new Finding(
            "Your connection looks steady", "All 20 checks reached the router and all 20 reached the internet server.",
            plan > 0 ? "Keep this band for now. Repeat in a slower room and compare download speed and delay."
                     : "Enter your plan speed to compare your download. Retest in the room where you notice lag.",
            "No clear laptop problem appeared in this test. If one app feels slow, compare a second app.", false);
    }
    public string Advice(double plan)
    {
        var f = Diagnose(plan);
        return PlanText(plan) + " " + f.Title + " " + f.Reason + " " + f.Action;
    }
}
internal sealed class Finding
{
    public readonly string Title, Reason, Action, Laptop;
    public readonly bool Warning;
    public Finding(string title, string reason, string action, string laptop, bool warning)
    {
        Title = title;
        Reason = reason;
        Action = action;
        Laptop = laptop;
        Warning = warning;
    }
    public static string Compare(double laptop, double phone)
    {
        if (laptop <= 0 || phone <= 0)
            return "Enter a positive download speed in Mbps.";
        if (laptop < phone * 0.75)
            return "The phone was faster. Repeat twice on the same band. If only the laptop stays slow, press Ctrl + " +
                   "Shift + Esc together. In Task Manager, open Processes and sort by Network. Pause large downloads " +
                   "you recognise.";
        if (phone < laptop * 0.75)
            return "This laptop was faster. Check the phone’s Wi-Fi band and repeat both tests. There is no sign " +
                   "here that the laptop is the slower device.";
        return "The two speeds are close. If both feel slow, test beside the router. Improvement there points to " +
               "coverage. If both stay slow, check with your provider.";
    }
}

internal sealed class Series
{
    public readonly List<double> Values = new List<double>();
    public double? Median
    {
        get {
            return Values.Count == 3 ? (double?)Values.OrderBy(n => n).ElementAt(1) : null;
        }
    }
    public bool Variable
    {
        get {
            return Median.HasValue && Values.Max() - Values.Min() > 0.30 * Median.Value;
        }
    }
    public string Range
    {
        get {
            return Median.HasValue ? String.Format("{0:0.##}–{1:0.##} Mbps", Values.Min(), Values.Max()) : "";
        }
    }
}
internal static class Test
{
    // Total payload across two concurrent requests. Target about 1.6 s per round.
    internal static int Payload(double rate)
    {
        return (int)Math.Max(250000, Math.Min(8000000, Math.Round(rate * 200000 / 2) * 2));
    }
    internal static double Rate(int bytes, double seconds)
    {
        return bytes * 8.0 / 1000000 / seconds;
    }
    static double? Round(bool send, int size, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        bool a = false, b = false;
        var timer = Stopwatch.StartNew();
        Parallel.Invoke(() => a = Transfer(send, size / 2, token), () => b = Transfer(send, size / 2, token));
        timer.Stop();
        token.ThrowIfCancellationRequested();
        if (!a || !b || timer.ElapsedTicks == 0)
            return null;
        return Rate(size, timer.Elapsed.TotalSeconds);
    }
    static void Measure(Result x, bool upload, Action sample, Action<string> report, CancellationToken token)
    {
        var series = upload ? x.Uploads : x.Downloads;
        string label = upload ? "Upload" : "Download";
        int size = 500000;
        for (int i = 0; i <= 3; i++)
        {
            report(label + (i == 0 ? " warm-up" : "   " + i + " of 3"));
            var rate = Round(upload, size, token);
            sample();
            if (x.Changed || !rate.HasValue)
                return;
            if (i > 0)
                series.Values.Add(rate.Value);
            size = Payload(rate.Value);
        }
    }
    internal static string Endpoint(bool send, int count)
    {
        return "https://speed.cloudflare.com/" +
               (send ? "__up" : "__down?bytes=" + count + "&run=" + Guid.NewGuid().ToString("N"));
    }
    static bool Transfer(bool send, int count, CancellationToken token)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

        var req = (HttpWebRequest)WebRequest.Create(Endpoint(send, count));
        req.Method = send ? "POST" : "GET";
        req.AllowAutoRedirect = false;
        req.Timeout = 30000;
        req.ReadWriteTimeout = 15000;
        req.UseDefaultCredentials = false;
        req.KeepAlive = true;
        req.AllowWriteStreamBuffering = false;
        req.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        if (send)
        {
            req.ContentLength = count;
            req.ContentType = "application/octet-stream";
        }
        byte[] buffer = new byte[65536];
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
        {
            timeout.CancelAfter(35000);
            using (timeout.Token.Register(req.Abort))
            {
                try
                {

                    if (send)
                        using (var output = req.GetRequestStream())
                        {
                            for (int n = count; n > 0; n -= buffer.Length)
                                output.Write(buffer, 0, Math.Min(n, buffer.Length));
                        }
                    using (var response = (HttpWebResponse)req.GetResponse())
                    {
                        if (response.StatusCode != HttpStatusCode.OK)
                            return false;
                        if (!send)
                            using (var input = response.GetResponseStream())
                            {
                                int n = 0, read;
                                while (n <= count && (read = input.Read(buffer, 0, buffer.Length)) > 0)
                                    n += read;
                                if (n != count)
                                    return false;
                            }
                        else
                            using (var ack = response.GetResponseStream())
                            {
                                int read, total = 0;
                                while ((read = ack.Read(buffer, 0, buffer.Length)) > 0)
                                {
                                    total += read;
                                    if (total > 65536)
                                        return false;
                                }
                            }
                        return true;
                    }
                }
                catch (WebException e)
                {
                    if (e.Response != null)
                        e.Response.Dispose();
                    return false;
                }
                catch (IOException)
                {
                    return false;
                }
                catch (ObjectDisposedException)
                {
                    return false;
                }
            }
        }
    }
    static bool Other(Link a)
    {
        return NetworkInterface.GetAllNetworkInterfaces().Any(
            n => n.OperationalStatus == OperationalStatus.Up &&
                 n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                 !String.Equals(n.Id, a.Id.ToString("B"), StringComparison.OrdinalIgnoreCase) &&
                 (n.NetworkInterfaceType == NetworkInterfaceType.Ppp ||
                  n.NetworkInterfaceType == NetworkInterfaceType.Tunnel ||
                  n.GetIPProperties().GatewayAddresses.Count > 0));
    }
    public static Result Run(bool online, Link expected, Action<string> report, CancellationToken token)
    {
        using (var w = new Wifi())
        {
            var x = new Result { Start = w.Read(false), Online = online };
            if (expected != null && !expected.Same(x.Start))
                throw new InvalidOperationException("Wi-Fi changed. Refresh before testing the new connection.");
            x.OtherRoute = Other(x.Start);
            Action sample = () =>
            {
                x.End = w.Read(false);
                x.OtherRoute |= Other(x.End);
                x.Changed |= !x.Start.Stable(x.End);
            };
            report("Checking response times");
            var remote = IPAddress.Parse("1.1.1.1");
            for (int i = 0; i < 20; i++)
            {
                token.ThrowIfCancellationRequested();
                Parallel.Invoke(() => x.Local.PingOnce(x.Start.Gateway), () =>
                                                                         {
                                                                             if (online)
                                                                                 x.Internet.PingOnce(remote);
                                                                         });
                if (i == 10)
                    sample();
                token.WaitHandle.WaitOne(200);
            }
            token.ThrowIfCancellationRequested();
            sample();
            if (online && !x.Changed)
            {
                Measure(x, false, sample, report, token);
                if (!x.Changed)
                    Measure(x, true, sample, report, token);
                if (!x.Changed)
                {
                    x.Down = x.Downloads.Median;
                    x.Up = x.Uploads.Median;
                }
            }
            x.OtherRoute |= Other(x.End);
            return x;
        }
    }
}
}
