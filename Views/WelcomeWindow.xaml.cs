using System.Windows;

namespace PopQuiz.Views;

public partial class WelcomeWindow : Window
{
    public WelcomeWindow()
    {
        InitializeComponent();
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(390, workArea.Width * 0.90);
        Height = Math.Min(250, workArea.Height * 0.85);
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + (workArea.Height - Height) / 2;
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}