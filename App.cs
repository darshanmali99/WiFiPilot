using System;
using System.Reflection;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

[assembly:AssemblyTitle("WiFiPilot")]
[assembly:AssemblyVersion("0.3.0.0")]
namespace WiFiPilot
{
internal class App
{
    internal Window window;
    Link current;
    Result last, shown;
    bool busy, reveal;
    CancellationTokenSource stop;
    T Find<T>(string name)
        where T : class
    {
        return window.FindName(name) as T;
    }
    Button B(string name)
    {
        return Find<Button>(name);
    }
    TextBlock L(string name)
    {
        return Find<TextBlock>(name);
    }
    void Put(string name, string text)
    {
        var target = window.FindName(name);
        if (target is TextBox)
            ((TextBox)target).Text = text;
        else
            ((TextBlock)target).Text = text;
    }
    internal App()
    {
        using (var x = Assembly.GetExecutingAssembly().GetManifestResourceStream("Layout")) window =
            (Window)XamlReader.Load(x);
        window.MinWidth = Math.Min(window.MinWidth, SystemParameters.WorkArea.Width - 6);
        window.Height = Math.Min(window.Height, SystemParameters.WorkArea.Height - 6);
        window.Width = Math.Min(window.Width, SystemParameters.WorkArea.Width - 6);
        Find<Grid>("Meter").SizeChanged += (s, e) => Meter();
        Find<TextBox>("Phone").TextChanged += (s, e) => ComparePhone();
        Find<TextBox>("Plan").TextChanged += (s, e) => UpdateAdvice();
        Welcome();
        B("Reveal").Click += (s, e) =>
        {
            reveal = !reveal;
            Display();
        };
        B("Refresh").Click += (s, e) => Execute("Refresh");
        B("Local").Click += (s, e) => Execute("Local");
        B("Run").Click += (s, e) =>
        {
            if (stop != null)
                stop.Cancel();
            else
                Execute("Speed");
        };
        foreach (string band in new[] { "2.4", "5", "Auto" })
        {
            var btn = B(band == "5" ? "Five" : band == "Auto" ? "Auto" : "Two");
            btn.Click += (s, e) =>
            {
                if (busy || current == null || !current.CanRequest(band))
                    return;
                string what = band == "Auto" ? "Let Windows choose the band" : ("Try " + band + " GHz");
                if (MessageBox.Show(
                        window,
                        what + (" on your current Wi-Fi?\n\nThis may interrupt calls or downloads. Windows will use " +
                                "the current saved profile. It may switch back later. No router settings change."),
                        "WiFiPilot   /   Confirm switch", MessageBoxButton.YesNo, MessageBoxImage.Question,
                        MessageBoxResult.No) == MessageBoxResult.Yes)
                    Execute(band);
            };
        }
        window.Closing += (s, e) =>
        {
            if (stop != null)
                stop.Cancel();
        };
        window.ContentRendered += (s, e) =>
        {
            if (current == null && !busy)
                Execute("Refresh");
        };
        Display();
    }
    string Option(string band)
    {
        var r = current.Target(band);
        return band + " GHz   " + (r == null ? "—" : r.Signal + "%");
    }
    internal void Set(Link a)
    {
        if (current == null || !current.Same(a))
        {
            reveal = false;
            last = null;
        }
        current = a;
        Display();
    }
    void Display()
    {
        var a = current;
        bool ready = a != null && !busy;
        B("Refresh").IsEnabled = !busy;
        B("Reveal").IsEnabled = a != null;
        B("Run").IsEnabled = ready || stop != null;
        B("Run").Content = stop == null ? "Run speed test" : "Cancel test";
        Find<TextBox>("Plan").IsEnabled = !busy;
        B("Local").IsEnabled = ready;
        B("Two").IsEnabled = ready && a.CanRequest("2.4");
        B("Five").IsEnabled = ready && a.CanRequest("5");
        B("Auto").IsEnabled = ready && a.CanRequest("Auto");
        B("Reveal").Content = reveal ? "Hide name" : "Show name";
        Put("Network", a == null ? "Wi-Fi details unavailable" : reveal ? a.Name : "Connected Wi-Fi");
        Put("Signal", a == null ? ""
                                : a.Signal + "% signal   ·   " +
                                      (a.Signal < 45   ? "Weak"
                                       : a.Signal < 70 ? "Fair"
                                                       : "Strong"));
        Meter();
        Find<ProgressBar>("Progress").Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        Put("Details",
            a == null
                ? "Connect to Wi-Fi, then select Refresh."
                : String.Format("{0}    ·    Channel {1}    ·    {2}    ·    Wi-Fi link   ↓ {3:0.#}   ↑ {4:0.#} Mbps",
                                a.Band == "?" ? "Band unknown" : a.Band + " GHz",
                                a.Channel == 0 ? "—" : a.Channel.ToString(), a.Phy, a.Rx, a.Tx));
        Put("Available", a == null     ? "Waiting for connection"
                         : !a.Personal ? "Read-only"
                                       : Option("2.4") + "      " + Option("5"));
        Put("BandHint", a == null ? "No router login required."
                        : !a.Personal
                            ? "Switching requires a saved WPA2 or WPA3 Personal profile with supported encryption."
                            : "Try 5 GHz near the router or 2.4 GHz for range. Windows can switch back automatically.");
    }
    static System.Windows.Media.Brush Color(string c)
    {
        return (System.Windows.Media.Brush) new System.Windows.Media.BrushConverter().ConvertFromString(c);
    }
    void Guidance(string title, string why, string next, string laptop, string tag, bool warn)
    {
        Put("Verdict", title);
        Put("Evidence", why);
        Put("Advice", next);
        Put("Laptop", laptop);
        Put("Category", tag);
        Find<Border>("Tag").Background = Color(warn ? "#483721" : "#1D4045");
        L("Category").Foreground = Color(warn ? "#FFCF85" : "#77F1CF");
        Find<Border>("FindingPanel").BorderBrush = Color(warn ? "#795F39" : "#295350");
        L("NextLabel").Foreground = L("Category").Foreground;
    }
    void Welcome()
    {
        Guidance("Check your connection", "A local test checks Wi-Fi. A speed test also measures your internet.",
                 "Pause large transfers. Stay in one spot and choose Run speed test.",
                 "After a full test, compare with a phone to see if only this laptop is slow.", "Ready", false);
    }
    void Meter()
    {
        var fill = Find<Border>("Fill");
        fill.Width = Find<Grid>("Meter").ActualWidth * (current == null ? 0 : current.Signal) / 100.0;
        fill.Background = L("Signal").Foreground =
            Color(current != null && current.Signal < 45 ? "#FFCA80" : "#67EACE");
    }
    void TimingRow(string prefix, Timing t)
    {
        bool ok = t != null && t.Times.Count > 0;
        string[] values = ok ? new[] { t.Average.ToString("0.#") + " ms", t.Times.Max() + " ms",
                                       t.Times.Count > 1 ? t.Jitter.ToString("0.#") + " ms" : "—",
                                       t.Times.Count + "/20", (20 - t.Times.Count) * 5 + "%" }
                             : new[] { "—", "—", "—", t == null ? "—" : "0/20", "—" };
        for (int i = 0; i < 5; i++)
        {
            var label = L(prefix + (i + 1));
            label.Text = values[i];
            bool mark = t != null && (i >= 3 && t.Times.Count < 20 ||
                                      ok && (i == 0 && t.Average > (prefix == "Router" ? 30 : 120) ||
                                             i == 1 && t.Times.Max() > (prefix == "Router" ? 150 : 300) ||
                                             i == 2 && t.Jitter > (prefix == "Router" ? 25 : 40)));
            label.Foreground = Color(mark ? "#FFCD85" : "#DAE6F8");
            label.FontWeight = mark ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }
    static bool Positive(string s, out double n)
    {
        return double.TryParse(s.Trim(), System.Globalization.NumberStyles.AllowDecimalPoint,
                               System.Globalization.CultureInfo.CurrentCulture, out n) &&
               n > 0 && n <= 100000;
    }
    void ComparePhone()
    {
        var s = Find<TextBox>("Phone").Text.Trim();
        double phone;
        Put("CompareMessage", s == "" ? "Enter the phone’s download speed for a comparison."
                              : Positive(s, out phone) && shown != null && shown.Comparable
                                  ? Finding.Compare(shown.Down.Value, phone)
                                  : "Use a positive number in Mbps.");
    }
    void UpdateAdvice()
    {
        if (shown == null)
            return;
        double plan = 0;
        string s = Find<TextBox>("Plan").Text;
        if (shown.Online && !String.IsNullOrWhiteSpace(s) && !Positive(s, out plan))
        {
            Put("PlanHint", "Check plan speed");
            Guidance("Check the plan value", "The plan is optional.",
                     "Enter a positive download speed in Mbps or leave it blank.",
                     "The plan only affects how your result is explained.", "Check", true);
            return;
        }
        string ratio = shown.PlanText(plan);
        Put("PlanHint", ratio != ""        ? ratio
                        : !shown.Online    ? "Router check only"
                        : shown.Changed    ? "Connection changed"
                        : shown.OtherRoute ? "Check active network"
                                           : "Streaming and browsing");
        L("PlanHint").Foreground =
            Color(plan > 0 && shown.Comparable && shown.Down.Value < plan * 0.75 ? "#FFCD85" : "#8AEDD8");
        var f = shown.Diagnose(plan);
        Guidance(f.Title, f.Reason, f.Action, f.Laptop,
                 f.Warning      ? "Check this"
                 : shown.Online ? "Speed test"
                                : "Local test",
                 f.Warning);
    }
    void Range(string key, Series series)
    {
        var label = L(key + "Range");
        label.Visibility = series == null || !series.Median.HasValue ? Visibility.Collapsed : Visibility.Visible;
        if (label.Visibility == Visibility.Visible)
        {
            label.Text = "Range   " + series.Range;
            label.Foreground = Color(series.Variable ? "#FFCD85" : "#B5C5D6");
            label.ToolTip =
                "Three rounds in Mbps    " + String.Join("  /  ", series.Values.Select(n => n.ToString("0.00")));
        }
        else
        {
            label.Text = "";
            label.ToolTip = null;
        }
    }
    void Clear()
    {
        Range("Down", null);
        Range("Up", null);
        shown = null;
        L("PlanHint").Foreground = Color("#8AEDD8");
        Put("Download", "—");
        Put("Upload", "—");
        Put("DownSub", "Receiving data");
        Put("UpSub", "Sending data");
        Put("PlanHint", "Streaming and browsing");
        Put("UpHint", "Video calls and backups");
        TimingRow("Router", null);
        TimingRow("Remote", null);
        L("Previous").Visibility = Visibility.Collapsed;
        var panel = Find<Expander>("ComparePanel");
        panel.IsExpanded = false;
        panel.Visibility = Visibility.Collapsed;
        Find<TextBox>("Phone").Clear();
    }
    internal static string Speed(double? v)
    {
        return v.HasValue ? v.Value.ToString("0.00") : "—";
    }
    string Sub(double? v, bool online)
    {
        return v.HasValue ? (v.Value / 8).ToString("0.00") + " MB/s" : online ? "Unavailable" : "Local test only";
    }
    internal void Results(Result x, double plan)
    {
        Clear();
        Set(x.End);
        if (plan > 0)
            Find<TextBox>("Plan").Text = plan.ToString();
        shown = x;
        if (!x.Changed)
        {
            Range("Down", x.Downloads);
            Range("Up", x.Uploads);
        }
        Put("Download", Speed(x.Down));
        Put("Upload", Speed(x.Up));
        Put("DownSub", Sub(x.Down, x.Online));
        Put("UpSub", Sub(x.Up, x.Online));
        Put("UpHint", x.Online ? "Video calls and backups" : "Router check only");
        TimingRow("Router", x.Start.Gateway == null ? null : x.Local);
        TimingRow("Remote", x.Online ? x.Internet : null);
        UpdateAdvice();
        Put("Status", DateTime.Now.ToString("HH:mm:ss") + "   ·   " +
                          (x.Changed  ? "Connection changed"
                           : x.Online ? (x.Down.HasValue && x.Up.HasValue ? "Median of 3 rounds" : "Incomplete test")
                                      : "Local test"));
        if (x.Comparable)
        {
            Find<Expander>("ComparePanel").Visibility = Visibility.Visible;
            ComparePhone();
            if (last != null && last.End.Same(x.End))
            {
                L("Previous").Visibility = Visibility.Visible;
                double change = x.Down.Value - last.Down.Value;
                string delta = change.ToString("+0.00;-0.00;0.00");
                Put("Previous", "Previous" + (last.End.Band == "?" ? "" : " (" + last.End.Band + " GHz)") + "   ↓ " +
                                    Speed(last.Down) + "   ↑ " + Speed(last.Up) + " Mbps    ·    Download " + delta +
                                    " Mbps");
            }
            last = x;
        }
    }

    async void Execute(string op)
    {
        if (busy)
            return;
        bool test = op == "Speed" || op == "Local";
        double plan = 0;
        string entered = Find<TextBox>("Plan").Text.Trim();
        if (op == "Speed" && entered != "" && !Positive(entered, out plan))
        {
            Guidance("Check your plan", "Enter a number in Mbps or leave this field blank.",
                     "An example for a 30 Mbps plan is 30.", "This field is optional.", "Check", true);
            return;
        }
        busy = true;
        if (test)
            stop = new CancellationTokenSource();
        Clear();
        Display();
        Put("Status", test ? "Starting checks…" : "Checking Wi-Fi…");
        Guidance(test ? "Testing your connection" : "Checking Wi-Fi",
                 test ? "Stay in this room while we measure the connection."
                      : "Looking for available bands on this laptop.",
                 test ? "Pause downloads and stay in one spot." : "Wait for the signal reading before running a test.",
                 "We’ll show guidance after a test.", "Working", false);
        try
        {
            if (test)
            {
                var ct = stop.Token;
                var expected = current;
                Result x = await Task.Run(
                    () => Test.Run(op == "Speed", expected,
                                   msg => window.Dispatcher.InvokeAsync(() => Put("Status", msg + "…")), ct));
                ct.ThrowIfCancellationRequested();
                if (!expected.Stable(x.Start))
                    x.Changed = true;
                Results(x, plan);
            }
            else
            {
                var a = await Task.Run(() =>
                                       {
                                           using (var wifi = new Wifi())
                                           {
                                               return op == "Refresh" ? wifi.Read(true) : wifi.Switch(current, op);
                                           }
                                       });
                Set(a);
                Put("Status", "Ready   ·   " + DateTime.Now.ToString("HH:mm:ss"));
                Welcome();
                if (op != "Refresh")
                    Put("Advice", "Windows reports " + (a.Band == "?" ? "a connection" : a.Band + " GHz") +
                                      ". Run a speed test now to compare.");
            }
        }
        catch (OperationCanceledException)
        {
            Put("Status", "Cancelled");
            Welcome();
            Put("Advice", "Test cancelled. Run another test when ready.");
        }
        catch (Exception e)
        {
            Set(null);
            Put("Status", "Check connection");
            Guidance("Check your connection",
                     e is InvalidOperationException ? e.Message : "Windows could not read Wi-Fi details.",
                     "Check the Wi-Fi menu in Windows, then select Refresh.",
                     "Check that Wi-Fi is on and airplane mode is off.", "Check", true);
        }
        finally
        {
            if (stop != null)
                stop.Dispose();
            stop = null;
            busy = false;
            Display();
        }
    }
    [STAThread]
    public static void Main()
    {
        try
        {
            var app = new Application();
            var ui = new App();
            app.Run(ui.window);
        }
        catch (Exception)
        {
            MessageBox.Show("WiFiPilot could not start. Check that Windows has .NET Framework 4.8 installed.",
                            "WiFiPilot");
        }
    }
}
}
