// Windows desktop overlay. The bin, paper and confetti are only drawings.
using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed class KimiPet : Window
{
    readonly BitmapFrame fur;
    readonly Stopwatch clock = new Stopwatch();
    readonly Pen outline = new Pen(Brushes.SteelBlue, 2);
    readonly Pen ink = new Pen(Brushes.LightSlateGray, 2);
    readonly Geometry leftHalf = Geometry.Parse("M-21,-25 L1,-25 -4,-15 3,-7 -2,4 4,12 -3,25 -21,25 Z");
    readonly Geometry rightHalf = Geometry.Parse("M1,-25 L21,-25 21,25 -3,25 4,12 -2,4 3,-7 -4,-15 Z");
    Point down;
    bool pressed, dragged;
    double home, floor, direction, distance;
    const double PlaySeconds = 4.2;

    [STAThread]
    public static void Main() { new Application().Run(new KimiPet()); }

    KimiPet()
    {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Kimi.png"))
            fur = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        Title = "Kimi";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        var area = SystemParameters.WorkArea;
        Width = Math.Min(460, area.Width);
        Height = Math.Min(284, area.Height);
        Place(area.Right - 115, area.Bottom - 26);
        Closed += delegate { CompositionTarget.Rendering -= Frame; };
    }

    // Keep the entire animation in the primary work area, even after dragging.
    void Place(double x, double y)
    {
        var a = SystemParameters.WorkArea;
        x = Math.Max(a.Left + 62, Math.Min(a.Right - 62, x));
        y = Math.Max(a.Top + 195, Math.Min(a.Bottom - 10, y));
        direction = x < a.Left + a.Width / 2 ? 1 : -1;
        Left = Math.Max(a.Left, Math.Min(a.Right - Width, x - (direction > 0 ? 65 : Width - 65)));
        Top = Math.Max(a.Top, Math.Min(a.Bottom - Height, y - Height + 12));
        home = x - Left;
        floor = y - Top;
        distance = Math.Min(262, (direction > 0 ? Width - home : home) - 126);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Right) { Close(); return; }
        if (clock.IsRunning || e.ChangedButton != MouseButton.Left) return;
        down = e.GetPosition(this) - new Vector(home, floor);
        dragged = false;
        pressed = CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!pressed || e.LeftButton != MouseButtonState.Pressed) return;
        var delta = e.GetPosition(this) - down - new Vector(home, floor);
        if (!dragged && delta.Length < 5) return;
        dragged = true;
        Place(Left + home + delta.X, Top + floor + delta.Y);
        InvalidateVisual();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e) { pressed = false; }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        if (!pressed || e.ChangedButton != MouseButton.Left) return;
        ReleaseMouseCapture();
        if (dragged) return;
        clock.Restart();
        CompositionTarget.Rendering += Frame;
    }

    void Frame(object sender, EventArgs args)
    {
        if (clock.Elapsed.TotalSeconds >= PlaySeconds)
        {
            clock.Reset();
            CompositionTarget.Rendering -= Frame;
        }
        InvalidateVisual();
    }

    static double Unit(double v) { return Math.Min(1, Math.Max(0, v)); }
    static double Ease(double v) { v = Unit(v); return v*v*(3-2*v); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double t = clock.Elapsed.TotalSeconds;
        bool returning = t >= 3;
        double run = returning ? Unit((t-3)/1.2) : Unit(t/1.35);
        double phase = (run * 3) % 1;
        double arc = 4 * phase * (1 - phase);
        double jump = arc * Math.Min(92, floor - 106);
        double travel = returning ? 1-run : run;
        double x = home + direction * distance * travel;
        double bin = home + direction * (distance + 81);
        double shake = t > 1.65 && t < 2.45 ? Math.Sin(t*70)*3 : 0;
        double squash = run > 0 && run < 1 ? 0.16 * Math.Pow(1-arc, 4) : 0;
        double w = 115 * (1+squash), h = 102 * (1-squash);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(72,10,26,65)), null,
                       new Point(x,floor), 43-arc*18, 6-arc*3);
        dc.DrawImage(fur, new Rect(x-w/2+shake,floor-h-jump,w,h));
        if (!clock.IsRunning) return;

        dc.PushOpacity(Ease(t/.3) * (1-Ease((t-3)/.45)));
        dc.PushTransform(new TranslateTransform(bin,floor));
        dc.DrawGeometry(Brushes.AliceBlue,outline,Geometry.Parse("M-31,-65 L31,-65 25,-3 -25,-3 Z"));
        dc.DrawEllipse(Brushes.SteelBlue,null,new Point(0,-65),31,5);
        for (int i = 0; i < 3; i++)
        {
            dc.PushTransform(new RotateTransform(i*120,0,-34));
            dc.DrawGeometry(Brushes.SeaGreen,null,Geometry.Parse("M-15,-40 L-6,-54 2,-54 -7,-40 -3,-40 -12,-34 -19,-40 Z"));
            dc.Pop();
        }
        double lift = Ease((t-1.23)/.65);
        double rip = Ease((t-1.94)/.29);
        double sheetY = -73 - lift * Math.Min(79, floor-70);
        dc.PushOpacity(1-Ease((t-2.22)/.17));
        for (int side=-1; side<=1; side+=2)
        {
            dc.PushTransform(new TranslateTransform(-direction*46*lift+side*rip*33, sheetY+9*rip));
            dc.PushTransform(new RotateTransform(side*rip*24));
            dc.DrawGeometry(Brushes.White,outline,side<0 ? leftHalf : rightHalf);
            for (int j=-12; j<=12; j+=8)
                dc.DrawLine(ink,new Point(side*6,j),new Point(side*16,j));
            dc.Pop(); dc.Pop();
        }
        dc.Pop();
        if (t>2.21 && t<3.12)
        {
            double u = (t-2.21)/.91;
            dc.PushOpacity(1-Ease((u-.6)/.4));
            for (int i=0; i<24; i++)
            {
                double dx = (i%2==0?1:-1)*(24+(i*19%58)*u);
                double dy = sheetY-(20+i*31%125)*u+(18-sheetY)*u*u;
                dc.PushTransform(new TranslateTransform(-direction*46+dx,Math.Min(-5,dy)));
                dc.PushTransform(new RotateTransform(i*43+u*530));
                dc.DrawRectangle(i%3==0?Brushes.LightSkyBlue:Brushes.White,null,new Rect(-5,-3,10,6));
                dc.Pop(); dc.Pop();
            }
            dc.Pop();
        }
        dc.Pop(); dc.Pop();
    }
}
