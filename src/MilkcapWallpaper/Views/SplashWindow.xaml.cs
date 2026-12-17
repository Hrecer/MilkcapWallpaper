using System.Windows;

namespace MilkcapWallpaper.Views;

public sealed partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
    }

    public void ShowFor(Window owner)
    {
        if (owner == null)
        {
            return;
        }

        Owner = owner;
        Left = owner.Left;
        Top = owner.Top;
        Width = owner.ActualWidth > 0 ? owner.ActualWidth : owner.Width;
        Height = owner.ActualHeight > 0 ? owner.ActualHeight : owner.Height;
        Show();
    }
}
