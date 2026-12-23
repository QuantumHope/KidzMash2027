using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using GorillasCave.Pixel;
using GorillasCave.Rooms.Logic;

namespace GorillasCave.Rooms;

public sealed class CityMap : Control
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private int _frame;
    private static readonly Geometry StopSign = Geometry.Parse(
        "M332,3 H352 L367,18 V38 L352,53 H332 L317,38 V18 Z");

    public CityMap()
    {
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        _timer.Tick += (_, _) =>
        {
            if (DataContext is MoralityViewModel room) room.Tick();
            _frame++;
            InvalidateVisual();
        };
        AttachedToVisualTree += (_, _) => _timer.Start();
        DetachedFromVisualTree += (_, _) => _timer.Stop();
    }

    private static readonly Dictionary<string, IBrush> Colors = [];
    private static IBrush Ink(string hex)
    {
        if (!Colors.TryGetValue(hex, out var brush)) Colors[hex] = brush = Brush.Parse(hex);
        return brush;
    }

    public override void Render(DrawingContext ctx)
    {
        if (DataContext is not MoralityViewModel room) return;
        var drive = room.Drive;
        const string dark = "#17233B", white = "#FFF4DC", road = "#38435B";
        void Box(double x, double y, double w, double h, string color) =>
            ctx.FillRectangle(Ink(color), new Rect(x, y, w, h));
        void Label(int x, int y, string text) =>
            ctx.DrawText(new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI", FontStyle.Normal, FontWeight.Bold), 16, Brushes.White), new Point(x, y));
        void Tree(int x, int y)
        {
            Box(x-4,y,8,20,"#754836");
            Box(x-14,y-8,28,14,"#17614C");
            Box(x-10,y-16,20,24,"#21845D");
            Box(x-7,y-16,12,8,"#86CF56");
        }
        void Building(int x, int y, int w, int h, string roof)
        {
            Box(x+5,y+6,w,h,"#398060");
            Box(x,y,w,h,dark);
            Box(x+3,y+3,w-6,h-6,"#F4C594");
            Box(x-3,y,w+6,14,roof);
            Box(x+2,y+2,w-4,3,"#FFFFFF66");
            for (int i = 8; i < w-12; i+=18)
            {
                Box(x+i,y+19,11,12,"#30517B");
                Box(x+i,y+19,8,7,"#88DBE7");
            }
            Box(x+w/2-6,y+h-16,12,16,dark);
        }

        Box(0,0,784,450,"#6FB66A");
        int[] streets = [170,400,630];
        int[] rows = [80,225,370];
        foreach (int width in new[] { 80, 66 })
        {
            string color = width == 80 ? "#C3C0AE" : road;
            foreach (int x in streets) Box(x-width/2,0,width,450,color);
            foreach (int y in rows) Box(0,y-width/2,784,width,color);
        }
        foreach (int x in streets)
            for (int y=0;y<450;y+=20) Box(x-2,y,4,10,"#68778C");
        foreach (int y in rows)
            for (int x=0;x<784;x+=20) Box(x,y-2,10,4,"#68778C");

        foreach (int x in new[] { 0, 230, 460, 690 })
        {
            if (x == 230) Building(x+10,126,66,49,"#C95254");
            if (x == 0) Building(x+14,274,74,46,"#4372AA");
            Tree(x+104,x == 460 ? 137 : 153);
            if (x is 460 or 690) Tree(x+54,x == 460 ? 137 : 155);
            if (x == 230)
            {
                Tree(249,282);
                Tree(304,281);
            }
            else if (x != 460) Tree(x+114,300);
            if (x != 690) Tree(x+75,20);
            Tree(x+34,430);
            Building(x+68,416,68,48,"#97598E");
        }
        Building(449,276,132,46,"#CE5043");
        Box(470,267,90,23,dark);
        Label(483,268,"SCHOOL");
        Box(506,258,18,9,white);
        foreach (int x in new[]{170,400,630}) Box(x-36,48,4,64,white);
        static (int X, int Y) Crosswalk(CityDrive.Banana b) =>
            (b.Position == CityDrive.Turn ? 630 : 400, b.Position == CityDrive.Crossing ? 370 : 80);
        foreach (var b in drive.Bananas)
        {
            var (x,y) = Crosswalk(b);
            for (int i=-30;i<=30;i+=10) Box(x-20,y+i,40,5,"#B4C1CA");
        }
        // Close both north shortcuts and the cut-through from the south.
        void Roadworks(int x, int y)
        {
            foreach (int dx in new[] { -22, 16 })
            {
                Box(x+dx,y-15,6,34,dark);
                Box(x+dx-4,y+15,14,5,dark);
                Box(x+dx-1,y-19,8,8,"#FFAF28");
            }
            Box(x-33,y-10,66,20,dark);
            Box(x-30,y-7,60,14,white);
            for (int i=-30; i<30; i+=15)
                for (int j=0; j<7; j++) Box(x+i+6-j,y-7+j*2,8,2,"#E7581B");
        }
        Roadworks(170,152);
        Roadworks(400,152);
        if (!drive.HitBarrier) Roadworks(400,297);
        else
        {
            // Leave the broken ends on the curbs.
            foreach (int x in new[] { 359, 421 })
            {
                Box(x,290,20,14,white);
                Box(x+5,290,8,14,"#E7581B");
            }
        }
        void OneWay(int x, int y, int direction)
        {
            Box(x-67,y-14,134,28,white);
            Box(x-65,y-12,130,24,dark);
            Label(x+(direction == 1 ? -58 : -24),y-11,"ONE WAY");
            int tip = x+direction*58;
            Box(x+direction*41-14,y-2,28,4,white);
            for (int j=0; j<5; j++) Box(tip-direction*j*2-2,y-2-j*2,4,4+j*4,white);
        }
        OneWay(515,172,1);
        OneWay(285,318,-1);
        for (int i=drive.Distance+15; i<=drive.Destination; i+=15)
        {
            var (x,y,_) = drive.PointAt(i);
            Box(x-3,y-3,6,6,"#FFD05A");
        }
        void Light(int x, Signal signal)
        {
            Box(x-4,30,8,18,dark);
            Box(x-42,6,84,31,dark);
            ctx.DrawEllipse(Ink(signal == Signal.Red ? "#FF4147" : "#663340"),null,new Point(x-26,21),11,11);
            ctx.DrawEllipse(Ink(signal == Signal.Yellow ? "#FFDC36" : "#685535"),null,new Point(x,21),11,11);
            ctx.DrawEllipse(Ink(signal == Signal.Green ? "#55FC81" : "#225749"),null,new Point(x+26,21),11,11);
        }
        Light(134,drive.FirstSignal);
        Light(582,drive.TurnSignal);
        Box(630,8,144,27,dark);
        Label(638,10,"Right on red OK");
        Box(339,50,6,14,dark);
        ctx.DrawGeometry(null,new Pen(Ink(dark),6),StopSign);
        ctx.DrawGeometry(Ink("#D51F33"),new Pen(Brushes.White,3),StopSign);
        Label(322,17,"STOP");

        void Banana(int x, int y, bool flat, int phase)
        {
            double hop = flat ? 0 : Math.Round(10*Math.Abs(Math.Sin((_frame+phase)*0.16)));
            ctx.DrawEllipse(Ink("#770E1728"),null,new Point(x,y+10),17,4);
            if (drive.Safe)
            {
                bool left = (_frame / 9 + phase) % 2 == 0;
                ctx.DrawImage(SpriteLibrary.Bitmap("banana_dance", flipX: left), new Rect(x - 24, y - 38 - hop, 48, 48));
                return;
            }
            ctx.DrawImage(SpriteLibrary.Bitmap("banana"),new Rect(x-(flat ? 25 : 14),y+(flat ? 4 : -9)-hop,
                flat ? 50 : 28,flat ? 6 : 18));
        }
        foreach (var b in drive.Bananas)
        {
            var (x,y) = Crosswalk(b);
            int sideways = Math.Clamp((b.Offset - 10) * 2, 0, 58);
            Banana(x + sideways, y + b.Offset, b.Flat, b.Position);
        }
        Banana(55+(int)(30*Math.Sin(_frame*.04)),164,false,5);
        Banana(730+(int)(28*Math.Cos(_frame*.05)),317,false,12);

        var car = drive.Car;
        if (room.Running && drive.MusicEnabled)
        {
            int x = car.X-13, y = car.Y-33-(_frame/4%6);
            Box(x,y,20,4,"#FFDF71");
            foreach (int dx in new[] { 0, 16 })
            {
                Box(x+dx,y,4,13,"#FFDF71");
                Box(x+dx-5,y+10,9,6,"#FFDF71");
            }
        }
        using (ctx.PushTransform(Matrix.CreateRotation((car.Angle == 180 ? 0 : car.Angle)*Math.PI/180)
                                 * Matrix.CreateTranslation(car.X,car.Y)))
            ctx.DrawImage(SpriteLibrary.Bitmap("car",flipX:car.Angle == 180),new Rect(-24,-14,48,28));
    }
}
