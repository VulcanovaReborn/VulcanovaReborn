using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using ReactiveUI;
using ZXing.Net.Maui;

namespace Vulcanova.Features.Auth.ScanningQrCode;

public partial class QrScannerView
{
    private readonly Subject<string> _detectedCodes = new();

    public QrScannerView()
    {
        InitializeComponent();

        CameraView.Options = new BarcodeReaderOptions
        {
            Formats = BarcodeFormat.QrCode,
            AutoRotate = true,
            Multiple = false
        };

        this.WhenActivated(disposable =>
        {
            _detectedCodes
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .InvokeCommand(ViewModel, vm => vm.ProcessQrCodeCommand)
                .DisposeWith(disposable);
        });
    }

    private void CameraView_OnBarcodesDetected(object sender, BarcodeDetectionEventArgs e)
    {
        var value = e.Results?.FirstOrDefault()?.Value;
        if (!string.IsNullOrEmpty(value))
        {
            _detectedCodes.OnNext(value);
        }
    }
}
