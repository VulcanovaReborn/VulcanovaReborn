#if IOS
using UIKit;
#endif

namespace Vulcanova.Features.Grades.Simulation;

public partial class GradeSimulationView
{
    public GradeSimulationView()
    {
        InitializeComponent();

#if IOS
        SimulatedContent.HandlerChanged += (_, _) =>
        {
            if (SimulatedContent.Handler?.PlatformView is UITextField textField)
            {
                textField.KeyboardType = UIKeyboardType.NumbersAndPunctuation;
            }
        };
#endif
    }
}
