using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NetAnalyzer.Data;
using NetAnalyzer.Services;
using NetAnalyzer.Models;

namespace NetAnalyzer
{
    public partial class MainWindow : Window
    {
        private readonly CaptureService _capture;
        private readonly LabelRepository _labels;
        public ObservableCollection<PacketRecord> Packets { get; } = new();

        public MainWindow()
        {
            InitializeComponent();

            // Initialize storage & capture service
            _labels = new LabelRepository("labels.db");
            _capture = new CaptureService(_labels, geoDbPath: "GeoLite2-City.mmdb"); // put path or null

            Grid.ItemsSource = Packets;

            _capture.PacketCaptured += Capture_PacketCaptured;
            BtnStart.Click += BtnStart_Click;
            BtnStop.Click += BtnStop_Click;
            TxtFilter.TextChanged += TxtFilter_TextChanged;
        }

        private void TxtFilter_TextChanged(object sender, TextChangedEventArgs e)
        {
            var f = TxtFilter.Text?.Trim();
            if (string.IsNullOrEmpty(f))
            {
                Grid.ItemsSource = Packets;
                return;
            }

            var filtered = Packets.Where(p =>
                (p.DisplayIpWithFlag?.IndexOf(f, StringComparison.OrdinalIgnoreCase) ?? -1) >=0 ||
                (p.Hostname?.IndexOf(f, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0 ||
                (p.Label?.IndexOf(f, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0).ToList();

            Grid.ItemsSource = filtered;
        }

        private async void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            BtnStart.IsEnabled = false;
            BtnStop.IsEnabled = true;
            try
            {
                await _capture.StartCaptureAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to start capture: {ex.Message}");
                BtnStart.IsEnabled = true;
                BtnStop.IsEnabled = false;
            }
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            _capture.StopCapture();
            BtnStart.IsEnabled = true;
            BtnStop.IsEnabled = false;
        }

        private void Capture_PacketCaptured(object? sender, PacketRecord e)
        {
            Dispatcher.Invoke(() =>
            {
                Packets.Insert(0, e);
                // keep collection reasonable size
                if (Packets.Count > 5000) Packets.RemoveAt(Packets.Count - 1);
            });
        }

        // Right-click helpers
        private void Grid_Row_RightClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGridRow row)
            {
                Grid.SelectedItem = row.Item;
            }
        }

        private void Menu_Search_Click(object sender, RoutedEventArgs e)
        {
            var sel = Grid.SelectedItem as PacketRecord;
            if (sel != null)
            {
                TxtFilter.Text = sel.DisplayIpWithFlag;
            }
        }

        private void Menu_ShowTimestamp_Click(object sender, RoutedEventArgs e)
        {
            var sel = Grid.SelectedItem as PacketRecord;
            if (sel != null)
            {
                MessageBox.Show($"Packet timestamp: {sel.Timestamp:O}", "Timestamp");
            }
        }

        private async void Menu_AssignLabel_Click(object sender, RoutedEventArgs e)
        {
            var sel = Grid.SelectedItem as PacketRecord;
            if (sel == null) return;

            var dlg = new LabelDialog(sel.Label);
            if (dlg.ShowDialog() == true)
            {
                var newLabel = dlg.LabelText;
                await _labels.SetLabelForIpAsync(sel.DestinationIp, newLabel);
                sel.Label = newLabel;
                // update observable binding
                Grid.Items.Refresh();
            }
        }
    }

    // Simple label input dialog
    public class LabelDialog : Window
    {
        public string LabelText { get; private set; }
        private TextBox _tb;
        public LabelDialog(string current)
        {
            Title = "Assign Label";
            Width = 400; Height = 140;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            Owner = Application.Current.MainWindow;
            var panel = new StackPanel { Margin = new Thickness(12) };
            panel.Children.Add(new TextBlock { Text = "Label:", Margin = new Thickness(0,0,0,4) });
            _tb = new TextBox { Text = current ?? string.Empty };
            panel.Children.Add(_tb);
            var btn = new Button { Content = "OK", Width = 80, Margin = new Thickness(0,12,0,0), HorizontalAlignment = HorizontalAlignment.Right };
            btn.Click += (s, e) => { LabelText = _tb.Text; DialogResult = true; Close(); };
            panel.Children.Add(btn);
            Content = panel;
        }
    }
}