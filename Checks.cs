using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Net;
using System.Threading;
using System.Linq;
namespace WiFiPilot
{
class Checks
{
    static int count = 0;
    static void Expect(bool ok, string title)
    {
        if (!ok)
            throw new Exception(title);
        Console.WriteLine("PASS  " + title);
        count++;
    }
    static Link Demo()
    {
        var a = new Link { Profile = "sample",
                           Name = "Example",
                           Ssid = new byte[] { 1 },
                           Mac = new byte[] { 2 },
                           Signal = 76,
                           Band = "2.4",
                           Personal = true,
                           Channel = 6,
                           Phy = "802.11n",
                           Rx = 144.4,
                           Tx = 130,
                           Gateway = IPAddress.Loopback };
        a.Visible.Add(new Radio { Band = "5", Signal = 61 });
        a.Visible.Add(new Radio { Band = "2.4", Signal = 76 });
        return a;
    }
    static void Snapshot(App app, string name = "preview", int width = 1008, int height = 746)
    {
        var w = app.window;
        var view = (FrameworkElement)w.Content;
        var size = new Size(width, height);
        view.Measure(size);
        view.Arrange(new Rect(size));
        view.UpdateLayout();
        var bmp = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(view);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using (var output = File.Create("bin/" + name + ".png")) enc.Save(output);
    }
    [STAThread]
    public static void Main(string[] args)
    {
        var application = new Application();
        var ui = new App();
        var a = Demo();
        ui.Set(a);
        Expect(((TextBlock)ui.window.FindName("Network")).Text != "Example", "Network name hidden by default");
        Expect(a.CanRequest("5") && !a.CanRequest("2.4") && a.CanRequest("Auto"), "Only alternative bands offered");
        a.Personal = false;
        Expect(!a.CanRequest("5") && !a.CanRequest("Auto"), "Read-only when security is unsupported");
        a.Personal = true;
        a.Visible.Clear();
        Expect(!a.CanRequest("5"), "Absent band blocked");
        a = Demo();
        a.Profile = "";
        Expect(!a.CanRequest("5"), "Missing profile blocked");
        Expect(SwitchSupport.Reason("home", 0, 1, 1, 0, 7, 4) == null &&
                   SwitchSupport.Reason("home", 0, 1, 1, 0, 9, 8) == null &&
                   SwitchSupport.Reason("home", 0, 1, 1, 0, 4, 2) == null,
               "WPA2, WPA3 and WPA Personal profiles supported");
        Expect(SwitchSupport.Reason("", 0, 1, 1, 0, 7, 4).Contains("Save") &&
                   SwitchSupport.Reason("home", 0, 1, 1, 1, 6, 4).Contains("enterprise") &&
                   SwitchSupport.Reason("home", 0, 1, 0, 0, 1, 0).Contains("encryption"),
               "Read-only reason identifies profile, enterprise or open network");
        a = Demo();
        var other = Demo();
        other.Mac[0] = 3;
        Expect(a.Same(other) && !a.Stable(other), "Roaming detected");
        other.Ssid[0] = 2;
        Expect(!a.Same(other), "Different network isolated");
        int ch;
        Expect(Radio.Frequency(2412, out ch) == "2.4" && ch == 1 && Radio.Frequency(5765, out ch) == "5" && ch == 153 &&
                   Radio.Frequency(5955, out ch) == "6" && ch == 1,
               "Channel conversion");
        var x = new Result { Start = a, End = a, Online = false };
        Expect(x.Advice(0).Contains("block ping"), "No ping replies handled");
        x.Online = true;
        x.Local.Times.AddRange(Enumerable.Repeat(2L, 20));
        x.Internet.Times.AddRange(Enumerable.Repeat(17L, 20));
        Expect(x.Advice(0).Contains("did not finish") && App.Speed(null) == "—", "No made-up scores");
        x.Down = 25.18;
        x.Up = 12.33;
        Expect(x.Advice(30).Contains("84%"), "Optional plan comparison");
        x.Changed = true;
        Expect(x.Advice(30).Contains("changed"), "Unstable run flagged");
        x.Changed = false;
        x.OtherRoute = true;
        Expect(x.Advice(30).Contains("Ethernet"), "Competing route warning");
        x.OtherRoute = false;
        x.Local.Times.RemoveRange(0, 3);
        Expect(x.Advice(30).Contains("Router replies were uneven"), "Local instability flagged");
        x.Local.Times.AddRange(new long[] { 1, 1, 3 });
        ui.Results(x, 30);
        x = new Result { Start = a, End = a,         Online = true,        Down = 27.48,
                         Up = 14.2, Local = x.Local, Internet = x.Internet };
        x.Downloads.Values.AddRange(new[] { 26.14, 28.32, 27.48 });
        x.Uploads.Values.AddRange(new[] { 14.2, 13.9, 14.5 });
        ui.Results(x, 30);
        Snapshot(ui);
        Expect(Test.Endpoint(false, 250000).Contains("?bytes=250000&") &&
                   Test.Endpoint(false, 4000000).Contains("?bytes=4000000&"),
               "Download endpoint matches requested stream size");
        Expect(Test.Payload(0.01) == 250000 && Test.Payload(1000) == 8000000 && Test.Payload(20) == 4000000,
               "Adaptive payload bounds");
        Expect(Test.Rate(8000000, 2) == 32, "Combined bytes divided by elapsed time");
        Expect(x.Downloads.Median == 27.48 && !x.Variable, "Median independent of order");
        var partial = new Series();
        partial.Values.Add(10);
        partial.Values.Add(12);
        Expect(!partial.Median.HasValue, "Incomplete samples withheld");
        x.Downloads.Values[0] = 4;
        Expect(x.Variable && !x.Comparable && x.PlanText(30) == "" && x.Diagnose(30).Warning,
               "Outlier suppresses comparisons");
        x.Downloads.Values[0] = 26.14;
        Expect(((TextBlock)ui.window.FindName("Previous")).Visibility == Visibility.Visible, "Comparison shown");
        Expect(Finding.Compare(11, 29).Contains("phone was faster"), "Possible laptop-specific slowdown");
        Expect(Finding.Compare(29, 11).Contains("laptop was faster"), "Lower phone result");
        Expect(Finding.Compare(27, 29).Contains("close"), "Similar device results");
        Expect(x.Diagnose(30).Title.Contains("steady"), "Good plan result");
        var phone = (TextBox)ui.window.FindName("Phone");
        var panel = (Expander)ui.window.FindName("ComparePanel");
        panel.IsExpanded = true;
        phone.Text = "42";
        Expect(((TextBox)ui.window.FindName("CompareMessage")).Text.Contains("Task Manager"),
               "Phone input updates guidance");
        phone.Text = "bad";
        Expect(((TextBox)ui.window.FindName("CompareMessage")).Text.Contains("positive"),
               "Invalid phone speed handled");
        phone.Text = "42";
        Snapshot(ui, "phone", 1008, 956);
        x.Down = 14.82;
        ui.Results(x, 30);
        Expect(phone.Text == "" && !panel.IsExpanded, "Comparison clears on retest");
        Expect(x.Diagnose(30).Title.Contains("5 GHz"), "Recommend visible alternative when speed low");
        a = Demo();
        x = new Result { Start = a, End = a,         Online = true,        Down = 12.7,
                         Up = 8.1,  Local = x.Local, Internet = x.Internet };
        a.Band = "5";
        a.Signal = 37;
        a.Channel = 153;
        a.Phy = "802.11ac";
        a.Visible[0].Signal = 37;
        ui.Results(x, 30);
        Snapshot(ui, "weak", 864, 765);
        Expect(x.Diagnose(30).Action.Contains("2.4 GHz"), "Stronger range option for weak 5 GHz");
        a.Personal = false;
        Expect(!x.Diagnose(30).Action.Contains("2.4 GHz"), "Never suggest a disabled switch");
        a.Signal = 75;
        Expect(x.Diagnose(30).Title.Contains("below"), "Slow relative to plan");
        x.Internet.Times.RemoveRange(0, 3);
        Expect(x.Diagnose(30).Title.Contains("uneven"), "Internet delay distinguished");
        x.OtherRoute = true;
        ui.Results(x, 30);
        Expect(panel.Visibility == Visibility.Collapsed && x.PlanText(30) == "", "Skip comparisons on uncertain route");
        x.OtherRoute = false;
        x.Online = false;
        x.Down = null;
        x.Up = null;
        ui.Results(x, 0);
        Expect(((TextBlock)ui.window.FindName("Remote4")).Text == "—", "No internet score in local mode");
        Snapshot(ui, "local", 864, 675);
        if (args.Contains("live"))
        {
            using (var w = new Wifi())
            {
                var active = w.Read(true);
                Console.WriteLine("Live band " + active.Band + " GHz, visible radios " + active.Visible.Count);
                Expect(active.Name.Length > 0 && active.Channel > 0, "Live Wi-Fi details");
            }
            foreach (bool online in new[] { false, true })
            {
                var res = Test.Run(online, null, Console.WriteLine, CancellationToken.None);
                ui.Results(res, 0);
                if (online)
                {
                    Console.WriteLine("Bands " + res.Start.Band + " / " + res.End.Band + "   Down " +
                                      res.Downloads.Range + "   Up " + res.Uploads.Range);
                    Expect(!res.Changed && res.Downloads.Values.Count == 3 && res.Uploads.Values.Count == 3,
                           "Three rounds each on stable connection");
                }
                Console.WriteLine("Local " + res.Local.Row + "   Internet " + res.Internet.Row);
                Console.WriteLine("Down " + App.Speed(res.Down) + " Up " + App.Speed(res.Up) + " Mbps. " +
                                  res.Advice(0));
                Expect(online ? (res.Down > 0 && res.Up > 0)
                              : (!res.Down.HasValue && !res.Up.HasValue && res.Internet.Times.Count == 0),
                       "Mode online=" + online);
            }
        }
        Console.WriteLine(count + " checks passed.");
    }
}
}
