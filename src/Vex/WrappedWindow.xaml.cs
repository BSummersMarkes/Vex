using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Vex.Services;

namespace Vex;

/// <summary>
/// Vex Wrapped, read as a scroll of cards: his intro, then one card per stat (big number, the facts, his remark), then
/// the closing line. Opened from the Wrapped bubble, Setup's preview button or the chat. One at a time; Esc or ✕
/// closes it; hidden from screen capture like the chat. What's in it comes from <see cref="Wrapped"/>.
/// </summary>
public partial class WrappedWindow : Window
{
    /// <summary>The open one, reused rather than stacking a second.</summary>
    static WrappedWindow? open;

    /// <summary>What's showing, so a theme change can redraw it; null while it's still being counted.</summary>
    WrappedReport? report;
    bool closed;

    /// <summary>Shows a finished Wrapped.</summary>
    public static void ShowReport(WrappedReport r) => Open().Fill(r);

    /// <summary>Opens the window with a "counting" line while a preview is made; <see cref="Fill"/> follows.</summary>
    public static WrappedWindow ShowCounting(int year)
    {
        var w = Open();
        w.report = null;
        w.TitleText.Text = $"Vex Wrapped {year}";
        w.Coverage.Text = "";
        w.Cards.Children.Clear();
        w.Cards.Children.Add(w.Text("Counting things. Give me a minute; some of them were coffees.", w.P.SubText, 13, italic: true));
        w.Footer.Text = "Preview: this year so far. Doesn't count as the real one and isn't saved.";
        return w;
    }

    static WrappedWindow Open()
    {
        open ??= new WrappedWindow();
        open.Show();
        open.Activate();
        return open;
    }

    WrappedWindow()
    {
        InitializeComponent();
        Header.MouseLeftButtonDown += (_, _) => DragMove();
        CloseBtn.Click += (_, _) => Close();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Theme.Changed += Restyle;
        Closed += (_, _) => { closed = true; Theme.Changed -= Restyle; if (open == this) open = null; };
        SourceInitialized += (_, _) =>
        {
            if (Store.Config.HideFromScreenCapture)
                Native.SetWindowDisplayAffinity(new WindowInteropHelper(this).Handle, Native.WDA_EXCLUDEFROMCAPTURE);
        };
        Restyle();
    }

    Palette P => Theme.Current;

    void Restyle()
    {
        Frame.Background = Theme.Brush(P.Panel);
        Frame.BorderBrush = Theme.Brush(P.PanelBorder);
        TitleText.Foreground = Theme.Brush(P.Text);
        CloseBtn.Foreground = Theme.Brush(P.SubText);
        Coverage.Foreground = Footer.Foreground = Theme.Brush(P.SubText);
        if (report != null) Fill(report);
    }

    /// <summary>Lays out the cards. Ignored if the window was closed while a preview was still being made.</summary>
    public void Fill(WrappedReport r)
    {
        if (closed) return;
        report = r;
        TitleText.Text = Wrapped.PageTitle(r.Year);
        Coverage.Text = r.Coverage;
        Cards.Children.Clear();
        Cards.Children.Add(Text(r.Intro, P.Text, 14, margin: new Thickness(2, 0, 2, 12)));
        foreach (var c in r.Cards) Cards.Children.Add(Card(c));
        Cards.Children.Add(Text(r.Closing, P.Text, 14, italic: true, margin: new Thickness(2, 6, 2, 4)));
        Footer.Text = r.Preview
            ? "Preview: this year so far. Doesn't count as the real one and isn't saved."
            : $"Kept on your pages as \"{Wrapped.PageTitle(r.Year)}\" (in {Memory.Folder}).";
        Scroll.ScrollToTop();
    }

    /// <summary>The preview couldn't be made (the details are in vex.log).</summary>
    public void Failed()
    {
        if (closed) return;
        Cards.Children.Clear();
        Cards.Children.Add(Text("Couldn't put it together. It's in vex.log, if you want the gory details.", P.SubText, 13, italic: true));
    }

    /// <summary>
    /// One card: a strip of his hoodie colour along the top, the heading small, the big number large, the facts, then
    /// his remark in italics.
    /// </summary>
    Border Card(WrappedCard c)
    {
        var body = new StackPanel { Margin = new Thickness(14, 10, 14, 12) };
        body.Children.Add(Text(c.Title.ToUpperInvariant(), P.SubText, 11, weight: FontWeights.SemiBold));
        body.Children.Add(Text(c.Big, P.Text, 24, weight: FontWeights.SemiBold, margin: new Thickness(0, 2, 0, 6)));
        foreach (var l in c.Lines) body.Children.Add(Text(l, P.Text, 13, margin: new Thickness(0, 1, 0, 1)));
        if (c.Remark.Length > 0) body.Children.Add(Text(c.Remark, P.SubText, 13, italic: true, margin: new Thickness(0, 8, 0, 0)));

        var strip = new Border { Height = 4, CornerRadius = new CornerRadius(10, 10, 0, 0), Background = Theme.Brush(Theme.Hoodie) };
        var stack = new StackPanel();
        stack.Children.Add(strip);
        stack.Children.Add(body);
        return new Border
        {
            Child = stack, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 0, 10),
            Background = Theme.Brush(P.VexBubble), BorderBrush = Theme.Brush(P.InputBorder), BorderThickness = new Thickness(1),
        };
    }

    TextBlock Text(string s, Color colour, double size, bool italic = false, FontWeight? weight = null, Thickness? margin = null) => new()
    {
        Text = s, Foreground = Theme.Brush(colour), FontSize = size, TextWrapping = TextWrapping.Wrap,
        FontStyle = italic ? FontStyles.Italic : FontStyles.Normal, FontWeight = weight ?? FontWeights.Normal,
        Margin = margin ?? new Thickness(0),
    };
}
