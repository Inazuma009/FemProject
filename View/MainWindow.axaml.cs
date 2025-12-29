using App.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Layout;

namespace App
{
    public partial class MainWindow : Window
    {

        private ScaleTransform? _canvasScale;
        private TranslateTransform? _canvasTranslate;
        private TextBlock? _zoomLevelText;
        private Canvas? _graphCanvas;
        private Border? _noDataMessage;
        private bool _isDragging;
        private Point _lastMousePosition;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel();

            // Инициализация после загрузки XAML
            this.Initialized += (s, e) =>
            {
                _graphCanvas = this.FindControl<Canvas>("GraphCanvas");
                _zoomLevelText = this.FindControl<TextBlock>("ZoomLevelText");
                _noDataMessage = this.FindControl<Border>("NoDataMessage");

                // Получаем трансформации из Canvas
                if (_graphCanvas != null)
                {
                    var transformGroup = _graphCanvas.RenderTransform as TransformGroup;
                    if (transformGroup != null && transformGroup.Children.Count >= 2)
                    {
                        _canvasScale = transformGroup.Children[0] as ScaleTransform;
                        _canvasTranslate = transformGroup.Children[1] as TranslateTransform;
                    }

                    // Подписка на события
                    _graphCanvas.PointerWheelChanged += OnGraphPointerWheelChanged;
                    _graphCanvas.PointerPressed += OnGraphPointerPressed;
                    _graphCanvas.PointerReleased += OnGraphPointerReleased;
                    _graphCanvas.PointerMoved += OnGraphPointerMoved;
                }

                // Изначально скрываем сообщение "нет данных"
                if (_noDataMessage != null)
                {
                    _noDataMessage.IsVisible = false;
                }
            };
        }

        // Обработчики событий:
        private void OnGraphPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            if (_graphCanvas != null && _canvasScale != null)
            {
                // Масштабирование
                if (e.KeyModifiers == KeyModifiers.Control)
                {
                    double zoomFactor = e.Delta.Y > 0 ? 1.1 : 0.9;
                    double newZoom = _canvasScale.ScaleX * zoomFactor;

                    // Ограничения масштаба
                    if (newZoom < 0.1) newZoom = 0.1;
                    if (newZoom > 5) newZoom = 5;

                    // Применяем масштаб
                    _canvasScale.ScaleX = newZoom;
                    _canvasScale.ScaleY = newZoom;

                    // Обновляем текст
                    if (_zoomLevelText != null)
                    {
                        _zoomLevelText.Text = $"{(int)(newZoom * 100)}%";
                    }

                    e.Handled = true;
                }
            }
        }

        private void OnGraphPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_graphCanvas != null)
            {
                var point = e.GetCurrentPoint(_graphCanvas);

                if (point.Properties.IsLeftButtonPressed)
                {
                    _isDragging = true;
                    _lastMousePosition = point.Position;
                    _graphCanvas.Cursor = new Cursor(StandardCursorType.SizeAll);
                    e.Handled = true;
                }
            }
        }

        private void OnGraphPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_graphCanvas != null)
            {
                _isDragging = false;
                _graphCanvas.Cursor = new Cursor(StandardCursorType.Arrow);
                e.Handled = true;
            }
        }

        private void OnGraphPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_isDragging && _graphCanvas != null && _canvasTranslate != null)
            {
                var currentPosition = e.GetPosition(_graphCanvas);
                double deltaX = currentPosition.X - _lastMousePosition.X;
                double deltaY = currentPosition.Y - _lastMousePosition.Y;

                _canvasTranslate.X += deltaX;
                _canvasTranslate.Y += deltaY;

                _lastMousePosition = currentPosition;
                e.Handled = true;
            }
        }

        // Обработчики кнопок:
        private void ZoomIn(object sender, RoutedEventArgs e)
        {
            if (_canvasScale != null)
            {
                double newZoom = _canvasScale.ScaleX * 1.2;
                if (newZoom > 5) newZoom = 5;

                _canvasScale.ScaleX = newZoom;
                _canvasScale.ScaleY = newZoom;

                if (_zoomLevelText != null)
                {
                    _zoomLevelText.Text = $"{(int)(newZoom * 100)}%";
                }
            }
        }

        private void ZoomOut(object sender, RoutedEventArgs e)
        {
            if (_canvasScale != null)
            {
                double newZoom = _canvasScale.ScaleX * 0.8;
                if (newZoom < 0.1) newZoom = 0.1;

                _canvasScale.ScaleX = newZoom;
                _canvasScale.ScaleY = newZoom;

                if (_zoomLevelText != null)
                {
                    _zoomLevelText.Text = $"{(int)(newZoom * 100)}%";
                }
            }
        }

        private void ResetView(object sender, RoutedEventArgs e)
        {
            if (_canvasScale != null && _canvasTranslate != null)
            {
                _canvasScale.ScaleX = 1.0;
                _canvasScale.ScaleY = 1.0;
                _canvasTranslate.X = 0;
                _canvasTranslate.Y = 0;

                if (_zoomLevelText != null)
                {
                    _zoomLevelText.Text = "100%";
                }
            }
        }

    }
}
