
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LocalAIHub.Windows;

public partial class ImageViewerWindow : Window
{
    private double _zoom = 1.0;

    private bool _isDragging;
    private Point _lastMousePosition;

    public ImageViewerWindow(string imagePath)
    {
        InitializeComponent();

        var bitmap = new BitmapImage();

        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(imagePath);
        bitmap.EndInit();
        bitmap.Freeze();

        PreviewImage.Source = bitmap;
    }

    private void ImageScrollViewer_PreviewMouseWheel(
        object sender,
        MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
            return;

        e.Handled = true;

        _zoom += e.Delta > 0 ? 0.1 : -0.1;
        _zoom = Math.Clamp(_zoom, 0.2, 5.0);

        ImageScale.ScaleX = _zoom;
        ImageScale.ScaleY = _zoom;
    }

    private void CloseButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        Close();
    }

    private void TitleBar_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }
    private void ResetZoomButton_Click(
    object sender,
    RoutedEventArgs e)
{
    _zoom = 1.0;

    ImageScale.ScaleX = 1.0;
    ImageScale.ScaleY = 1.0;

    ImageScrollViewer.ScrollToHorizontalOffset(0);
    ImageScrollViewer.ScrollToVerticalOffset(0);
}

private void ImageScrollViewer_PreviewMouseLeftButtonDown(
    object sender,
    MouseButtonEventArgs e)
{
    if (_zoom <= 1.0)
        return;

    _isDragging = true;
    _lastMousePosition = e.GetPosition(ImageScrollViewer);

    ImageScrollViewer.Cursor = Cursors.Hand;
    ImageScrollViewer.CaptureMouse();

    e.Handled = true;
}

private void ImageScrollViewer_PreviewMouseLeftButtonUp(
    object sender,
    MouseButtonEventArgs e)
{
    _isDragging = false;

    ImageScrollViewer.ReleaseMouseCapture();
    ImageScrollViewer.Cursor = Cursors.Arrow;
}
private void ImageScrollViewer_PreviewMouseMove(
    object sender,
    MouseEventArgs e)
{
    if (!_isDragging)
        return;

    Point currentPosition = e.GetPosition(ImageScrollViewer);

    double deltaX = currentPosition.X - _lastMousePosition.X;
    double deltaY = currentPosition.Y - _lastMousePosition.Y;

    ImageScrollViewer.ScrollToHorizontalOffset(
        ImageScrollViewer.HorizontalOffset - deltaX
    );

    ImageScrollViewer.ScrollToVerticalOffset(
        ImageScrollViewer.VerticalOffset - deltaY
    );

    _lastMousePosition = currentPosition;
}
}
