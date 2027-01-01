using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PopQuiz.Models;
using PopQuiz.Services;
using WpfTextBox = System.Windows.Controls.TextBox;

namespace PopQuiz.Views;

public partial class QuizOverlay : Window
{
    private const int GwlExStyle = -20;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;
    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;

    private readonly PresentedQuestion _presented;
    private readonly QuizSessionService _session;
    private readonly bool _popupAtTop;
    private readonly DispatcherTimer _closeTimer = new() { Interval = TimeSpan.FromMilliseconds(1500) };
    private bool _answered;

    public event EventHandler? SnoozeRequested;

    public QuizOverlay(PresentedQuestion presented, QuizSessionService session, bool popupAtTop)
    {
        InitializeComponent();
        _presented = presented;
        _session = session;
        _popupAtTop = popupAtTop;
        CategoryText.Text = presented.Question.Category;
        QuestionText.Text = presented.DisplayQuestion;
        _closeTimer.Tick += (_, _) =>
        {
            _closeTimer.Stop();
            Close();
        };

        if (_session.IsWritingMode())
        {
            var input = new WpfTextBox
            {
                MinHeight = 42,
                Margin = new Thickness(0, 0, 0, 7),
                Padding = new Thickness(8),
                FontSize = 15
            };
            var validate = new System.Windows.Controls.Button
            {
                Content = "Valider",
                Style = (Style)FindResource("AnswerButtonStyle"),
                MinHeight = 42
            };
            validate.Click += (_, _) => WritingAnswer_Click(input);
            input.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) WritingAnswer_Click(input); };
            AnswersPanel.Children.Add(input);
            AnswersPanel.Children.Add(validate);
            return;
        }

        for (var index = 0; index < presented.Choices.Count; index++)
        {
            var answerButton = new System.Windows.Controls.Button
            {
                Content = presented.Choices[index],
                Tag = index,
                Style = (Style)FindResource("AnswerButtonStyle"),
                Margin = new Thickness(0, 0, 0, 7),
                MinHeight = 42
            };
            answerButton.Click += Answer_Click;
            AnswersPanel.Children.Add(answerButton);
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(style | WsExNoActivate | WsExToolWindow));
        HwndSource.FromHwnd(handle)?.AddHook(WindowMessageHook);
        SetWindowPos(handle, IntPtr.Zero, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate | SwpShowWindow);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth - 20;
        Top = _popupAtTop ? workArea.Top + 20 : workArea.Bottom - ActualHeight - 20;
    }

    private void Answer_Click(object sender, RoutedEventArgs e)
    {
        if (_answered || sender is not System.Windows.Controls.Button selectedButton)
        {
            return;
        }

        _answered = true;
        var selectedIndex = (int)selectedButton.Tag;
        var correctButton = (System.Windows.Controls.Button)AnswersPanel.Children[_presented.CorrectIndex];
        correctButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(37, 91, 72));
        correctButton.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(95, 205, 157));

        var correct = selectedIndex == _presented.CorrectIndex;
        _session.RecordMcqAnswer(correct);
        if (correct)
        {
            FeedbackText.Text = "Bonne réponse";
            FeedbackText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(128, 224, 179));
        }
        else
        {
            selectedButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 48, 52));
            selectedButton.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(221, 110, 116));
            FeedbackText.Text = "Pas tout à fait : la bonne réponse est en vert.";
            FeedbackText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(238, 151, 153));
        }

        foreach (System.Windows.Controls.Button answerButton in AnswersPanel.Children)
        {
            answerButton.IsEnabled = false;
        }

        _closeTimer.Start();
    }

    private void WritingAnswer_Click(WpfTextBox input)
    {
        if (_answered) return;
        _answered = true;
        var result = _session.CheckWrittenAnswer(_presented, input.Text);
        foreach (var child in AnswersPanel.Children)
        {
            if (child is UIElement element) element.IsEnabled = false;
        }
        if (result.Correct)
        {
            FeedbackText.Text = result.WasTypo && _session.Profile.TypoTolerance.ShowCorrectionOnTypo
                ? $"Bonne réponse — orthographe exacte : {result.Correction}"
                : "Bonne réponse";
            FeedbackText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(128, 224, 179));
        }
        else
        {
            FeedbackText.Text = $"Pas tout à fait — correction : {result.Correction}";
            FeedbackText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(238, 151, 153));
        }
        _closeTimer.Start();
    }

    private void Snooze_Click(object sender, RoutedEventArgs e)
    {
        SnoozeRequested?.Invoke(this, EventArgs.Empty);
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private static IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmMouseActivate)
        {
            handled = true;
            return new IntPtr(MaNoActivate);
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr handle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr handle, int index, IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
}