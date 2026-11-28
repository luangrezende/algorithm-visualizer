using System.Windows;
using AlgorithmVisualizer.UI.Controllers;
using AlgorithmVisualizer.Utils;

namespace AlgorithmVisualizer.UI
{
    public partial class MainWindow : Window
    {
        private bool _isRunning = false;
        private CancellationTokenSource? _cancellationTokenSource;
        private SortingController _sortingController;

        public MainWindow()
        {
            InitializeComponent();

            _sortingController = new SortingController(VisualizerCanvas, AlgorithmSelector);

            InitializeEvents();
            UpdateButtonStates();
        }

        private void InitializeEvents()
        {
            StartButton.Click += StartButton_Click;
            StopButton.Click += StopButton_Click;
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isRunning)
            {
                StopExecution();
                await Task.Delay(100);
            }

            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = new CancellationTokenSource();

            _isRunning = true;
            UpdateButtonStates();

            int[] data = ArrayGenerator.GenerateShuffledArray(100);

            var algorithm = _sortingController.GetSelectedAlgorithm();
            if (algorithm == null)
            {
                ShowMessage("Please select an algorithm.", "Warning", MessageBoxImage.Warning);
                ResetExecutionState();
                return;
            }

            try
            {
                await _sortingController.RunSort(algorithm, data, _cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                ShowMessage($"Error: {ex.Message}", "Error", MessageBoxImage.Error);
            }
            finally
            {
                ResetExecutionState();
            }
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StopExecution();
                ShowMessage("Algorithm execution stopped.", "Info", MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowMessage($"Error stopping execution: {ex.Message}", "Error", MessageBoxImage.Error);
            }
        }

        private void StopExecution()
        {
            try
            {
                if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
                {
                    _cancellationTokenSource.Cancel();
                }
                ResetExecutionState();
            }
            catch (ObjectDisposedException)
            {
                ResetExecutionState();
            }
        }

        private void ResetExecutionState()
        {
            _isRunning = false;
            UpdateButtonStates();

            try
            {
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
            catch (ObjectDisposedException)
            {
                _cancellationTokenSource = null;
            }
        }

        private void UpdateButtonStates()
        {
            StartButton.IsEnabled = !_isRunning;
            StopButton.IsEnabled = _isRunning;
        }

        private void ShowMessage(string message, string title, MessageBoxImage icon)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, icon);
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
            }
            catch (ObjectDisposedException)
            {
            }

            base.OnClosed(e);
        }
    }
}
