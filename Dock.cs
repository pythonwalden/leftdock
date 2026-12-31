using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using F = System.Windows.Forms;
using D = System.Drawing;

[assembly:System.Reflection.AssemblyVersion("1.0.1.0")]
class Entry
{
    public string name, path, group;
    public int cat;
    public Entry(string n, string p, int c, string g)
    {
        name = n;
        path = p;
        cat = c;
        group = g;
    }
}
class Dock : Window
{
    static string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    static string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
    static string startup =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "左屿 LeftDock.lnk");
    static string exe = F.Application.ExecutablePath;
    string[] cats = { "开发", "智能", "学习", "日常", "娱乐", "工具", "文件" };
    List<Entry> items = new List<Entry>();
    Dictionary<string, ImageSource> icons = new Dictionary<string, ImageSource>();
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Info
    {
        public IntPtr icon;
        public int index;
        public uint attrs;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string display;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string type;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string p, uint a, out Info i, uint size, uint flags);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    ImageSource IconFor(string p)
    {
        ImageSource src;
        if (icons.TryGetValue(p, out src))
            return src;
        Info i;
        SHGetFileInfo(p, 0, out i, (uint)Marshal.SizeOf(typeof(Info)), 0x100);
        if (i.icon == IntPtr.Zero)
            return null;
        try
        {
            src = Imaging.CreateBitmapSourceFromHIcon(
                i.icon, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            icons[p] = src;
            return src;
        }
        finally
        {
            DestroyIcon(i.icon);
        }
    }
    bool sample;
    void Scan()
    {
        items.Clear();
        if (sample)
        {
            string dir = Environment.SystemDirectory;
            foreach (var pair in new[] { "记事本|notepad", "计算器|calc", "字符映射表|charmap",
                                         "任务管理器|Taskmgr", "系统信息|msinfo32", "控制面板|control",
                                         "命令提示符|cmd", "资源监视器|resmon" })
            {
                var a = pair.Split('|');
                items.Add(new Entry(a[0], Path.Combine(dir, a[1] + ".exe"), 5,
                                    items.Count < 3   ? "常用工具"
                                    : items.Count < 6 ? "系统管理"
                                                      : "开发与诊断"));
            }
            current = 5;
            return;
        }
        foreach (var dir in new[] { desktop, common })
        {
            try
            {
                foreach (string p in Directory.GetFileSystemEntries(dir))
                {
                    try
                    {
                        var a = File.GetAttributes(p);
                        if ((a & (FileAttributes.Hidden | FileAttributes.System)) != 0)
                            continue;
                        string ext = Path.GetExtension(p).ToLowerInvariant();
                        string n = Path.GetFileName(p);
                        bool folder = (a & FileAttributes.Directory) != 0;
                        bool app = !folder && new[] { ".lnk", ".url", ".exe", ".appref-ms" }.Contains(ext);
                        if (app)
                            n = Path.GetFileNameWithoutExtension(p);
                        int c = 6;
                        string g = folder ? "文件夹" : "其他文件";
                        if (!app)
                        {
                            if (!folder)
                                g = ext == ".md" || ext == ".pdf" || ext.StartsWith(".doc") ||
                                            ext.StartsWith(".xls") || ext.StartsWith(".ppt") || ext == ".txt"
                                        ? "文档与笔记"
                                    : new[] { ".jpg", ".png", ".jpeg", ".webp", ".mp4", ".mov", ".gif" }
                                            .Contains(ext)
                                        ? "图片与视频"
                                        : "其他文件";
                        }
                        else if (Match(
                                     n,
                                     "Visual Studio Code|Cursor|Trae|ZCode|Harness|CC Switch|IDEA|PyCharm|Git"))
                        {
                            c = 0;
                            g = Match(n, "Switch|Harness") ? "开发助手" : "代码编辑";
                        }
                        else if (Match(n, "Blender|酷家乐|Photoshop"))
                        {
                            c = 0;
                            g = "设计与建模";
                        }
                        else if (Match(n, "DeepSeek|Kimi|智谱|ChatGPT|豆包|Claude"))
                        {
                            c = 1;
                            g = "AI 对话";
                        }
                        else if (Match(n, "Zotero|学习通|慕课|Anki|WPS|LibreOffice"))
                        {
                            c = 2;
                            g = Match(n, "Zotero")            ? "文献研究"
                                : Match(n, "WPS|LibreOffice") ? "办公套件"
                                                              : "课程与校园";
                        }
                        else if (Match(n, "微信|会议|日记|笔记|钉钉|飞书"))
                        {
                            c = 3;
                            g = Match(n, "微信|会议|钉钉|飞书") ? "沟通协作" : "记录与生活";
                        }
                        else if (Match(n, "哔哩|优酷|音乐|Steam|WeGame|加速器"))
                        {
                            c = 4;
                            g = Match(n, "Steam|WeGame|加速器") ? "游戏" : "影音与直播";
                        }
                        else
                        {
                            c = 5;
                            g = Match(n, "Chrome|夸克|网盘|Edge")          ? "浏览与云盘"
                                : Match(n, "ToDesk|远程|Clash")            ? "远程与网络"
                                : Match(n, "火绒|联想|分区|NVIDIA|PixPin") ? "系统与截图"
                                                                           : "其他应用";
                        }
                        items.Add(new Entry(n, p, c, g));
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
    static bool Match(string s, string pattern)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(
            s, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
    static Brush B(string s)
    {
        return (Brush) new BrushConverter().ConvertFromString("#" + s);
    }
    static TextBlock Label(string s, double size, string color)
    {
        return new TextBlock { Text = s,
                               FontSize = size,
                               Foreground = B(color),
                               VerticalAlignment = VerticalAlignment.Center,
                               HorizontalAlignment = HorizontalAlignment.Center,
                               TextTrimming = TextTrimming.CharacterEllipsis };
    }
    Border Shortcut(string name, string target, string tint, string shape)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal,
                                       HorizontalAlignment = HorizontalAlignment.Center,
                                       VerticalAlignment = VerticalAlignment.Center };
        var icon = new System.Windows.Shapes.Path { Data = Geometry.Parse(shape),
                                                    Stroke = B(tint),
                                                    StrokeThickness = 1.85,
                                                    StrokeLineJoin = PenLineJoin.Round,
                                                    StrokeStartLineCap = PenLineCap.Round,
                                                    StrokeEndLineCap = PenLineCap.Round };
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(icon);
        content.Children.Add(
            new Viewbox { Child = canvas, Width = 18, Height = 18, Margin = new Thickness(0, 0, 6, 0) });
        var text = Label(name, 12, "E4E8EF");
        content.Children.Add(text);
        var button = Hit(content, () => Launch(target), "12" + tint);
        button.Width = name == "桌面" ? 74 : 84;
        button.Height = 34;
        button.Margin = new Thickness(0, 0, 7, 0);
        button.BorderThickness = new Thickness(1);
        button.BorderBrush = B("21" + tint);
        button.MouseEnter += delegate
        {
            button.Background = B("2D" + tint);
            button.BorderBrush = B("70" + tint);
            text.Foreground = Brushes.White;
        };
        button.MouseLeave += delegate
        {
            button.BorderBrush = B("21" + tint);
            text.Foreground = B("E4E8EF");
        };
        return button;
    }
    static Border Hit(UIElement child, Action action, string bg = "00000000")
    {
        var b = new Border { Background = B(bg), CornerRadius = new CornerRadius(7), Child = child,
                             Cursor = System.Windows.Input.Cursors.Hand };
        b.MouseEnter += delegate
        {
            b.Background = B("363B44");
        };
        b.MouseLeave += delegate
        {
            b.Background = B(bg);
        };
        b.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            action();
        };
        return b;
    }
    Canvas nav = new Canvas();
    StackPanel list = new StackPanel();
    ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
    TextBox search = new TextBox();
    TextBlock hint = Label("搜索全部项目", 13, "A4ABB6"), count = Label("", 12, "929AA7");
    Border panel;
    TranslateTransform slide = new TranslateTransform();
    int current = 0;
    bool open, closing, menu, hide = true;
    F.NotifyIcon tray;
    IntPtr hidden;
    DateTime edge = DateTime.Now, away;
    DispatcherTimer timer = new DispatcherTimer();
    const double W = 394;
    Dock()
    {
        Title = "左屿 · LeftDock";
        Icon = Stars.Mark(48);
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        var root = new Grid { ClipToBounds = true };
        Content = root;
        panel = new Border { Width = W,
                             Background = B("F51B1E25"),
                             BorderBrush = B("38FFFFFF"),
                             BorderThickness = new Thickness(1),
                             CornerRadius = new CornerRadius(13),
                             RenderTransform = slide,
                             Visibility = Visibility.Collapsed };
        root.Children.Add(panel);
        var body = new DockPanel();
        panel.Child = body;
        var top = new DockPanel { Margin = new Thickness(14, 14, 12, 14) };
        DockPanel.SetDock(top, System.Windows.Controls.Dock.Top);
        body.Children.Add(top);
        var more = Hit(Label("•••", 15, "B5BCC7"), Menu);
        more.Width = 34;
        DockPanel.SetDock(more, System.Windows.Controls.Dock.Right);
        top.Children.Add(more);
        var box = new Grid();
        hint.HorizontalAlignment = HorizontalAlignment.Left;
        hint.IsHitTestVisible = false;
        search.Background = Brushes.Transparent;
        search.Foreground = Brushes.White;
        search.CaretBrush = Brushes.White;
        search.BorderThickness = new Thickness(0);
        search.VerticalContentAlignment = VerticalAlignment.Center;
        search.FontSize = 13;
        box.Children.Add(hint);
        box.Children.Add(search);
        var magnify = Label("\uE721", 14, "ABB2BB");
        magnify.FontFamily = new FontFamily("Segoe MDL2 Assets");
        magnify.HorizontalAlignment = HorizontalAlignment.Left;
        box.Children.Add(magnify);
        hint.Margin = search.Margin = new Thickness(23, 0, 0, 0);
        top.Children.Add(new Border { BorderBrush = B("15FFFFFF"), BorderThickness = new Thickness(1),
                                      Child = box, Margin = new Thickness(0, 0, 8, 0),
                                      Padding = new Thickness(12, 0, 8, 0), Height = 36,
                                      Background = B("292D35"), CornerRadius = new CornerRadius(7) });
        search.TextChanged += delegate
        {
            hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
            Render();
        };
        var foot = new DockPanel();
        var strip = new Border { Child = foot, Margin = new Thickness(14, 5, 14, 10),
                                 Padding = new Thickness(0, 10, 0, 0),
                                 BorderThickness = new Thickness(0, 1, 0, 0), BorderBrush = B("1DFFFFFF") };
        DockPanel.SetDock(strip, System.Windows.Controls.Dock.Bottom);
        body.Children.Add(strip);
        foot.Children.Add(
            Shortcut("此电脑", "shell:MyComputerFolder", "91C6FF",
                     "M4,4 H20 Q22,4 22,6 V16 Q22,18 20,18 H4 Q2,18 2,16 V6 Q2,4 4,4 Z M12,18 V21 M8,21 H16"));
        foot.Children.Add(
            Shortcut("桌面", desktop, "EACA8B",
                     "M2,8 V6 Q2,4 4,4 H9 L12,7 H20 Q22,7 22,9 V18 Q22,20 20,20 H4 Q2,20 2,18 Z M2,10 H22"));
        foot.Children.Add(Shortcut(
            "回收站", "shell:RecycleBinFolder", "91D6BD",
            "M3,6 H21 M9,6 V3 H15 V6 M5,6 L6,19 Q6,21 8,21 H16 Q18,21 18,19 L19,6 M10,10 V17 M14,10 V17"));
        count.HorizontalAlignment = HorizontalAlignment.Right;
        foot.Children.Add(count);
        nav.Margin = new Thickness(8, 0, 8, 0);
        nav.Width = 51;
        body.Children.Add(nav);
        scroll.Content = list;
        body.Children.Add(scroll);
        MouseRightButtonUp += delegate
        {
            Menu();
        };
        PreviewKeyDown += (s, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape)
            {
                if (search.Text.Length > 0)
                    search.Clear();
                else
                    Collapse();
            }
            else if (e.Key == System.Windows.Input.Key.Enter && search.Text.Trim().Length > 0)
            {
                var first = Results().FirstOrDefault();
                if (first != null)
                    Launch(first.path);
            }
        };
        tray = new F.NotifyIcon { Icon = D.Icon.ExtractAssociatedIcon(exe), Text = "左屿 · 左键展开，右键设置",
                                  Visible = true };
        tray.MouseClick += (s, e) =>
        {
            if (e.Button == F.MouseButtons.Right)
                Menu();
            else
                Expand();
        };
        Place();
        timer.Interval = TimeSpan.FromMilliseconds(65);
        timer.Tick += Tick;
        Loaded += delegate
        {
            timer.Start();
        };
        Closed += delegate
        {
            timer.Stop();
            Restore();
            tray.Dispose();
        };
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    double inset;
    bool Rail()
    {
        if (sample)
            return false;
        var rail = FindWindow("DayEdgeRail", "时隙 DayEdge");
        return rail != IntPtr.Zero && ShellView.IsWindowVisible(rail);
    }
    void Place()
    {
        var area = SystemParameters.WorkArea;
        inset = Rail() ? 14 : 0;
        Left = area.Left + inset;
        Height = Math.Min(600, area.Height - 12);
        Width = open ? W : 2;
        Top = area.Top + (area.Height - Height) / 2;
        if (!open)
            return;
        var rail = FindWindow("DayEdgeRail", "时隙 DayEdge");
        if (inset > 0 && rail != IntPtr.Zero)
            SetWindowPos(new WindowInteropHelper(this).Handle, rail, 0, 0, 0, 0, 0x13);
        LayoutNav();
    }
    double LayoutNav(int minute = -1)
    {
        // Keep the moving time label clear of category names.
        var tm = DateTime.Now;
        int m = minute >= 0 ? minute : tm.Hour * 60 + tm.Minute;
        int start = m < 690    ? 480
                    : m < 1040 ? 780
                               : 1140,
            end = start == 480   ? 690
                  : start == 780 ? 1040
                                 : 1440;
        double h = Math.Min(490, SystemParameters.WorkArea.Height * .54);
        double y = Height / 2 +
                   (h - 30) * (.5 - (m >= start && m < end ? (double)(m - start) / (end - start) : 2.0 / 3));
        double step = Math.Min(51, Math.Max(24, (Height - 196) / 7));
        double first = (Height - 7 * step) / 2;
        if (open)
        {
            var root = (Grid)Content;
            root.Clip =
                inset == 0 ? null
                           : new CombinedGeometry(GeometryCombineMode.Exclude,
                                                  new RectangleGeometry(new Rect(0, 0, W, Height)),
                                                  new RectangleGeometry(new Rect(-16, y - 16, 71, 32), 16, 16));
        }
        for (int j = 0; j < nav.Children.Count; j++)
        {
            double center = first + (j + .5) * step;
            if (inset > 0)
            {
                // Distribute the gap across the rows on each side of the clock.
                int split = Math.Max(0, Math.Min(7, (int)Math.Round((y - first) / step)));
                double middle = first + split * step;
                if (j < split)
                    center -= Math.Max(0, middle - y + 14) * (j + 1) / split;
                else
                    center += Math.Max(0, y - middle + 14) * (7 - j) / (7 - split);
            }
            var b = (Border)nav.Children[j];
            b.Height = step - 11;
            Canvas.SetTop(b, center - 65 - b.Height / 2);
        }
        return y;
    }
    IEnumerable<Entry> Results()
    {
        string q = search.Text.Trim();
        return items.Where(i => q == "" ? i.cat == current
                                        : (i.name + " " + i.group + " " + cats[i.cat])
                                                  .IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0);
    }
    void Render()
    {
        nav.Children.Clear();
        list.Children.Clear();
        scroll.ScrollToTop();
        for (int k = 0; k < cats.Length; k++)
        {
            int j = k;
            bool on = j == current && search.Text.Trim() == "";
            var label = Label(cats[j], 13, on ? "F3F6FA" : "A1A6B0");
            var b = Hit(label,
                        () =>
                        {
                            current = j;
                            search.Clear();
                            Render();
                        },
                        on ? "333944" : "00000000");
            b.Width = 51;
            b.CornerRadius = new CornerRadius(7);
            nav.Children.Add(b);
        }
        LayoutNav();
        var results = Results().ToList();
        count.Text = results.Count + " / " + items.Count + " 项";
        if (results.Count == 0)
            list.Children.Add(Label("没有匹配的项目", 14, "929AA7"));
        foreach (var group in results.GroupBy(i => i.group))
        {
            var t = Label(group.Key, 12, "A3ADBC");
            t.FontWeight = FontWeights.SemiBold;
            t.HorizontalAlignment = HorizontalAlignment.Left;
            t.Margin = new Thickness(10, 7, 0, 4);
            list.Children.Add(t);
            var grid = new UniformGrid { Columns = 3, Margin = new Thickness(1, 0, 9, 9) };
            list.Children.Add(grid);
            foreach (var i in group.OrderBy(x => x.name))
            {
                var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var icon = IconFor(i.path);
                if (icon != null)
                    stack.Children.Add(new Image { Source = icon, Width = 28, Height = 28 });
                else
                    stack.Children.Add(Label("◇", 23, "AEE9DD"));
                string caption = i.name.Replace("Visual Studio Code", "VS Code");
                var text = Label(caption, 12, "E4E7EC");
                text.MaxWidth = 94;
                text.Margin = new Thickness(0, 6, 0, 0);
                stack.Children.Add(text);
                var tile = Hit(stack, () => Launch(i.path));
                tile.Margin = new Thickness(2);
                tile.Height = 72;
                tile.ToolTip = i.name + "\n" + i.path;
                grid.Children.Add(tile);
            }
        }
    }

    void Launch(string p)
    {
        try
        {
            if (p.StartsWith("shell:"))
                Process.Start("explorer.exe", p);
            else
                Process.Start(new ProcessStartInfo(p) { UseShellExecute = true,
                                                        WorkingDirectory = Path.GetDirectoryName(p) });
            Collapse();
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "左屿");
        }
    }
    void Menu()
    {
        if (menu)
            return;
        menu = true;
        var m = new F.ContextMenuStrip();
        m.Items.Add(hide ? "显示原桌面图标" : "隐藏原桌面图标", null, delegate {
            hide = !hide;
            if (!hide)
                Restore();
        });
        m.Items.Add(File.Exists(startup) ? "关闭登录自启" : "开启登录自启", null, delegate {
            try
            {
                Auto(!File.Exists(startup));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        });
        m.Items.Add("刷新分类", null, delegate {
            icons.Clear();
            Scan();
            Render();
        });
        m.Items.Add("退出并恢复图标", null, delegate { Close(); });
        m.Closed += delegate
        {
            menu = false;
            away = DateTime.Now;
        };
        m.Show(F.Cursor.Position);
    }
    static void Auto(bool enable)
    {
        if (!enable)
        {
            File.Delete(startup);
            return;
        }
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(startup);
        link.TargetPath = exe;
        link.IconLocation = exe + ",0";
        link.WorkingDirectory = Path.GetDirectoryName(exe);
        link.Save();
    }
    void Expand()
    {
        if (open || closing)
            return;
        Scan();
        if (!items.Any(i => i.cat == current) && items.Count > 0)
            current = items[0].cat;
        search.Clear();
        Render();
        open = true;
        Place();
        panel.Visibility = Visibility.Visible;
        slide.BeginAnimation(TranslateTransform.XProperty,
                             new DoubleAnimation(-W, 0, TimeSpan.FromMilliseconds(155)) {
                                 EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                             });
        away = DateTime.Now.AddMilliseconds(400);
    }
    void Collapse()
    {
        if (!open || closing)
            return;
        closing = true;
        var a = new DoubleAnimation(0, -W, TimeSpan.FromMilliseconds(120)) {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };
        a.Completed += delegate
        {
            open = closing = false;
            edge = DateTime.Now;
            panel.Visibility = Visibility.Collapsed;
            Place();
        };
        slide.BeginAnimation(TranslateTransform.XProperty, a);
    }
    void Restore()
    {
        if (hidden != IntPtr.Zero && ShellView.List() == hidden)
            ShellView.ShowWindowAsync(hidden, 5);
        hidden = IntPtr.Zero;
    }
    int ticks;
    void Tick(object sender, EventArgs e)
    {
        if (ticks++ % 16 == 0)
        {
            var listHandle = ShellView.List();
            if (hide && listHandle != IntPtr.Zero && hidden != listHandle &&
                ShellView.IsWindowVisible(listHandle))
            {
                var watch =
                    Process.Start(exe, "/guard " + Process.GetCurrentProcess().Id + " " + listHandle.ToInt64());
                if (watch != null)
                {
                    hidden = listHandle;
                    ShellView.ShowWindowAsync(hidden, 0);
                    watch.Dispose();
                }
            }
            if (!closing)
                Place();
        }
        if (menu || closing)
            return;
        var pt = F.Cursor.Position;
        var p = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(
            new Point(pt.X, pt.Y));
        Hover(new Point(p.X - Left, p.Y - Top));
    }
    void Hover(Point p)
    {
        var now = DateTime.Now;
        double x = p.X + Left;
        double y = p.Y + Top;
        bool edgeHit = x >= 0 && x < 2 && y >= 0 && y < SystemParameters.PrimaryScreenHeight;
        if (open)
        {
            if (edgeHit || (x >= 0 && p.X < Width + 10 && p.Y >= -10 && p.Y < Height + 10))
                away = now;
            else if ((now - away).TotalMilliseconds > 370)
                Collapse();
        }
        else if (!edgeHit)
            edge = now;
        else if ((now - edge).TotalMilliseconds >= 140)
            Expand();
    }
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "/guard")
        {
            try
            {
                Process.GetProcessById(int.Parse(args[1])).WaitForExit();
            }
            catch (ArgumentException)
            {
            }
            var h = new IntPtr(long.Parse(args[2]));
            if (ShellView.List() == h && !ShellView.IsWindowVisible(h))
                ShellView.ShowWindowAsync(h, 5);
            return;
        }
        if (args.Contains("/install"))
            Auto(true);
        bool created;
        using (var mutex = new System.Threading.Mutex(true, @"Local\Walden.LeftDock.1", out created))
        {
            if (!created && !args.Contains("/test"))
                return;
            var app = new Application();
            var dock = new Dock();
            if (args.Contains("/test"))
            {
                try
                {
                    dock.sample = true;
                    dock.hide = false;
                    dock.Show();
                    dock.timer.Stop();
                    if (dock.panel.IsVisible || dock.Width > 3)
                        throw new Exception("hidden");
                    dock.edge = DateTime.MinValue;
                    dock.Hover(new Point(20 - dock.Left, 40));
                    if (dock.open)
                        throw new Exception("false trigger");
                    dock.edge = DateTime.MinValue;
                    dock.Hover(new Point(-dock.Left, 40));
                    if (!dock.open)
                        throw new Exception("edge");
                    if (dock.Left != SystemParameters.WorkArea.Left + (dock.Rail() ? 14 : 0))
                        throw new Exception("offset");
                    dock.away = DateTime.MinValue;
                    dock.Hover(new Point(5 - dock.Left, 40));
                    if (dock.closing)
                        throw new Exception("gap");
                    dock.slide.BeginAnimation(TranslateTransform.XProperty, null);
                    dock.UpdateLayout();
                    var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(
                        (int)dock.Width, (int)dock.Height, 96, 96, PixelFormats.Pbgra32);
                    bmp.Render(dock);
                    var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                    using (var f = File.Create("preview.png")) png.Save(f);
                    for (int i = 0; i < dock.cats.Length; i++)
                    {
                        dock.current = i;
                        dock.Render();
                        dock.UpdateLayout();
                    }
                    dock.search.Text = "计算器";
                    if (dock.Results().Count() != 1)
                        throw new Exception("search");
                    dock.search.Clear();
                    dock.inset = 14;
                    for (int minute = 0; minute < 1440; minute++)
                    {
                        double y = dock.LayoutNav(minute);
                        foreach (Border b in dock.nav.Children)
                        {
                            double center = Canvas.GetTop(b) + 65 + b.Height / 2;
                            if (Math.Abs(center - y) < b.Height / 2 + 15)
                                throw new Exception("clock " + minute);
                        }
                    }
                    dock.away = DateTime.Now.AddSeconds(-1);
                    dock.Hover(new Point(600, 40));
                    if (!dock.closing)
                        throw new Exception("leave");
                    dock.Close();
                    File.WriteAllText("test.log", "ok");
                    return;
                }
                catch (Exception ex)
                {
                    File.WriteAllText("test.log", ex.ToString() + " " + dock.Width + " " + dock.Left);
                    Environment.Exit(1);
                }
            }
            try
            {
                app.Run(dock);
            }
            finally
            {
                dock.Restore();
            }
        }
    }
}
