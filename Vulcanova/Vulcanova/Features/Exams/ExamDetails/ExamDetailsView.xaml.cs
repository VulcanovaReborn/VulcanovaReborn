using Prism.Navigation;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Vulcanova.Features.Exams.ExamDetails;

public partial class ExamDetailsView : INavigationAware
{
    public static readonly BindableProperty ExamProperty =
        BindableProperty.Create(nameof(Exam), typeof(Exam), typeof(ExamDetailsView));

    public Exam Exam
    {
        get => (Exam) GetValue(ExamProperty);
        set => SetValue(ExamProperty, value);
    }

    public ExamDetailsView()
    {
        InitializeComponent();
    }

    public void OnNavigatedFrom(INavigationParameters parameters)
    {
    }

    public void OnNavigatedTo(INavigationParameters parameters)
    {
        Exam = (Exam) parameters["Exam"];
    }
}