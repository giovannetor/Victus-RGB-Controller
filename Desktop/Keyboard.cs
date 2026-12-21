using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using RGB = System.Drawing.Color;

namespace Victus
{
    public partial class MainWindow
    {
        readonly SolidColorBrush ink = new SolidColorBrush();
        readonly SolidColorBrush rim = new SolidColorBrush();
        readonly DispatcherTimer frames = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        readonly Stopwatch elapsed = new Stopwatch();
        Preview preview;
        Effect effect;

        static Brush Paint(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }
        static string Code(RGB c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
        RGB Selected { get { return RGB.FromArgb((int)Red.Value, (int)Green.Value, (int)Blue.Value); } }

        void DrawRow(int row, double x, string keys, double unit)
        {
            foreach (var token in keys.Split(' '))
            {
                string[] parts = token.Split(':');
                double width = unit * (parts.Length == 1 ? 1 : double.Parse(parts[1],
                    System.Globalization.CultureInfo.InvariantCulture));
                if (parts[0] != "_")
                {
                    var key = new Border {
                        Width = width - 5, Height = row == 0 ? 26 : 34, CornerRadius = new CornerRadius(5),
                        Background = Paint("#0A101A"), BorderBrush = rim, BorderThickness = new Thickness(1.2),
                        Child = new TextBlock { Text = parts[0], FontSize = 11, Foreground = ink,
                            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    };
                    Canvas.SetLeft(key, x);
                    Canvas.SetTop(key, row == 0 ? 11 : 4 + row * 39);
                    Keyboard.Children.Add(key);
                }
                x += width;
            }
        }

        void InitPreview()
        {
            Keyboard.Background = Paint("#101622");
            DrawRow(0, 10, "ESC F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 DEL PWR", 41);
            DrawRow(1, 10, "~ 1 2 3 4 5 6 7 8 9 0 - + BACK:2", 41);
            DrawRow(2, 10, "TAB:1.5 Q W E R T Y U I O P [ ] |:1.5", 41);
            DrawRow(3, 10, "CAPS:1.75 A S D F G H J K L ; ' ENTER:2.25", 41);
            DrawRow(4, 10, "SHIFT:2.25 Z X C V B N M , . / SHIFT:1.75 ↑", 41);
            DrawRow(5, 10, "CTRL:1.5 FN WIN ALT SPACE:5.5 ALT CTRL ← ↓ →", 41);
            string[] pad = { "INS HOME END PG", "NUM / × −", "7 8 9 +", "4 5 6 =", "1 2 3 ↵", "0:2 . ↵" };
            for (int i = 0; i < pad.Length; i++) DrawRow(i, 632, pad[i], 43);

            foreach (var hex in new[] { "#FF424F", "#FF913D", "#FFDC55", "#51E09D", "#00CAFF", "#3978FF", "#B286FF", "#FF69BB", "#FFFFFF" })
            {
                var b = new Button { Background = Paint(hex), Margin = new Thickness(3), Height = 31, ToolTip = hex };
                System.Windows.Automation.AutomationProperties.SetName(b, hex);
                b.Click += (s, e) => {
                    var c = ((SolidColorBrush)b.Background).Color;
                    Red.Value = c.R; Green.Value = c.G; Blue.Value = c.B;
                };
                Swatches.Children.Add(b);
            }
            foreach (Slider slider in new[] { Red, Green, Blue })
                slider.ValueChanged += (s, e) => StopPreview();

            foreach (Effect mode in Enum.GetValues(typeof(Effect)))
            {
                var b = new Button { Content = mode.ToString(), Tag = mode, Margin = new Thickness(0,0,5,0),
                    Padding = new Thickness(4,8,4,8) };
                b.Click += (s, e) => SelectEffect(mode);
                Modes.Children.Add(b);
            }
            Play.Click += (s, e) => {
                elapsed.Restart();
                preview = new Preview(new Animation(effect, Selected, RGB.FromArgb(179, 84, 255), 6),
                    new MockLighting(), () => elapsed.ElapsedMilliseconds);
                frames.Start();
                Stop.IsEnabled = true;
                RefreshControls();
            };
            Stop.Click += (s, e) => StopPreview();
            frames.Tick += (s, e) => {
                var next = preview.Tick();
                if (next.HasValue) Display(next.Value);
                if (preview.Finished) StopPreview();
            };
            SelectEffect(Victus.Effect.Rainbow);
        }

        void SelectEffect(Effect mode)
        {
            effect = mode;
            foreach (Button b in Modes.Children)
                b.Background = Paint((Effect)b.Tag == mode ? "#365A70" : "#202A3A");
            Description.Text = new[] {
                "Rainbow cycles through the spectrum in six seconds. The selected static color stays unchanged.",
                "Breathing brightens and dims your selected color over six seconds.",
                "Pulse flashes your selected color once, then rests at black for three seconds.",
                "Fade transitions from your selected color to violet over six seconds."
            }[(int)mode];
            StopPreview();
        }

        void Display(RGB c)
        {
            ink.Color = Color.FromRgb(c.R, c.G, c.B);
            rim.Color = Color.FromArgb(172, c.R, c.G, c.B);
            FrameHex.Foreground = ink;
            FrameHex.Text = Code(c);
        }

        void StopPreview()
        {
            frames.Stop();
            if (preview != null) preview.Stop();
            Stop.IsEnabled = false;
            Hex.Text = Code(Selected);
            Display(Selected);
            RefreshControls();
        }
    }
}
