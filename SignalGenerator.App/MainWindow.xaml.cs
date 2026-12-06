using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using ScottPlot;
using ScottPlot.Plottables;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    // Этот класс управляет главным окном приложения и отображением графиков сигналов.
    public partial class MainWindow : Window
    {
        private readonly List<SingleChannelSignal> _signalList = new List<SingleChannelSignal>();
        private readonly List<IPlottable> _signalPlottables = new List<IPlottable>();
        private List<OutOfRangeEventArgs> _markup = new List<OutOfRangeEventArgs>();
        private readonly List<VerticalLine> _markerList = new List<VerticalLine>();
        private float _markupFreq;

        public MainWindow()
        {
            InitializeComponent();
        }

        // Метод добавляет сигнал в коллекцию и рисует его кривую на графике.
        private void AddSignal(SingleChannelSignal signal)
        {
            _signalList.Add(signal);
            IPlottable line = WpfPlot1.Plot.Add.ScatterLine(signal.TimeTick, signal.Value);
            _signalPlottables.Add(line);
            WpfPlot1.Plot.Axes.AutoScale();
            WpfPlot1.Refresh();
        }

        private void AddRangeMarkers(OutOfRangeEventArgs range, float freq)
        {
            VerticalLine start = WpfPlot1.Plot.Add.VerticalLine(range.Start / freq);
            VerticalLine end = WpfPlot1.Plot.Add.VerticalLine(range.End / freq);
            start.Color = Colors.Red;
            end.Color = Colors.Red;
            _markerList.Add(start);
            _markerList.Add(end);
        }

        private void ClearRangeMarkers()
        {
            foreach (VerticalLine marker in _markerList)
            {
                WpfPlot1.Plot.Remove(marker);
            }
            _markerList.Clear();
            WpfPlot1.Refresh();
        }

        private void Button_Click_Sin(object sender, RoutedEventArgs e)
        {
            float len = float.Parse(len_textBox.Text, CultureInfo.InvariantCulture);
            float freq = float.Parse(freq_textBox.Text, CultureInfo.InvariantCulture);
            float period = float.Parse(period_textBox.Text, CultureInfo.InvariantCulture);
            float phase = float.Parse(phase_textBox.Text, CultureInfo.InvariantCulture);
            float scale = float.Parse(scale_textBox.Text, CultureInfo.InvariantCulture);

            AddSignal(Tools.Sin(len, freq, period, phase, scale));
        }

        private void Button_Click_Line(object sender, RoutedEventArgs e)
        {
            float k = float.Parse(k_textBox.Text, CultureInfo.InvariantCulture);
            float b = float.Parse(b_textBox.Text, CultureInfo.InvariantCulture);
            float len = float.Parse(len_textBox.Text, CultureInfo.InvariantCulture);
            float freq = float.Parse(freq_textBox.Text, CultureInfo.InvariantCulture);

            AddSignal(Tools.Line(len, freq, k, b));
        }

        private void Button_Click_Noise(object sender, RoutedEventArgs e)
        {
            float amplitude = float.Parse(Amplitude_textBox.Text, CultureInfo.InvariantCulture);
            float len = float.Parse(len_textBox.Text, CultureInfo.InvariantCulture);
            float freq = float.Parse(freq_textBox.Text, CultureInfo.InvariantCulture);

            AddSignal(Tools.Noise(len, freq, amplitude));
        }

        private void Button_Clear(object sender, RoutedEventArgs e)
        {
            _signalList.Clear();
            _signalPlottables.Clear();
            _markup.Clear();
            _markerList.Clear();
            WpfPlot1.Plot.Clear();
            WpfPlot1.Refresh();
        }

        private void Button_Write(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов для сохранения.");
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "csv-файл (*.csv)|*.csv",
                FileName = "MySignal",
                DefaultExt = "csv"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                SingleChannelSignalWriter.Write(_signalList.Last(), saveFileDialog.FileName);
            }
        }

        private void Button_Load(object sender, RoutedEventArgs e)
        {
            OpenFileDialog myDialog = new OpenFileDialog
            {
                Filter = "csv-файл (*.csv)|*.csv",
                CheckFileExists = true,
                Multiselect = false
            };

            if (myDialog.ShowDialog() == true)
            {
                AddSignal(SingleChannelSignalReader.Read(myDialog.FileName));
            }
        }

        private void Button_Click_Remove(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов для удаления.");
                return;
            }

            ClearRangeMarkers();
            int lastIndex = _signalList.Count - 1;
            WpfPlot1.Plot.Remove(_signalPlottables[lastIndex]);
            _signalPlottables.RemoveAt(lastIndex);
            _signalList.RemoveAt(lastIndex);
            WpfPlot1.Refresh();
        }

        private void Button_Click_Summ(object sender, RoutedEventArgs e)
        {
            SingleChannelSignal sigSumm = Tools.Summ(_signalList);
            if (sigSumm == null)
            {
                MessageBox.Show("Нет сигналов или частоты не совпадают.");
            }
            else
            {
                AddSignal(sigSumm);
            }
        }

        private void Button_Click_Concat(object sender, RoutedEventArgs e)
        {
            SingleChannelSignal sigCon = Tools.Concat(_signalList);
            if (sigCon == null)
            {
                MessageBox.Show("Нет сигналов или частоты не совпадают.");
            }
            else
            {
                AddSignal(sigCon);
            }
        }

        private void Button_Click_Offline(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            float windowSizeSec = float.Parse(Window_textBox.Text, CultureInfo.InvariantCulture);
            SingleChannelSignal last = _signalList.Last();
            int intWindowSize = (int)(windowSizeSec * last.Freq + 0.5f);
            if (intWindowSize % 2 == 0)
                intWindowSize++;

            float[] result = OfflineFilter.Filter(last.Value, intWindowSize);
            AddSignal(new SingleChannelSignal(last.Freq, result));
        }

        private void Button_Click_Online(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            float windowSizeSec = float.Parse(Window_textBox.Text, CultureInfo.InvariantCulture);
            SingleChannelSignal last = _signalList.Last();
            int intWindowSize = (int)(windowSizeSec * last.Freq + 0.5f);
            float[] data = last.Value;
            const int chunkSize = 7;

            OnlineFilter filter = new OnlineFilter(intWindowSize);
            List<float> result = new List<float>();

            // Подаём сигнал на онлайн-фильтр фрагментами фиксированного размера.
            for (int i = 0; i < data.Length; i += chunkSize)
            {
                float[] chunk = data.Skip(i).Take(chunkSize).ToArray();
                result.AddRange(filter.Filter(chunk));
            }

            AddSignal(new SingleChannelSignal(last.Freq, result.ToArray()));
        }

        private void Button_Click_Analyze(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            float min = float.Parse(min_textBox.Text, CultureInfo.InvariantCulture);
            float max = float.Parse(max_textBox.Text, CultureInfo.InvariantCulture);
            float duration = float.Parse(duration_textBox.Text, CultureInfo.InvariantCulture);
            SingleChannelSignal sig = _signalList.Last();
            int minLength = (int)(duration * sig.Freq + 0.5f);

            ClearRangeMarkers();
            _markup.Clear();
            _markupFreq = sig.Freq;

            SingleChannelRangeAnalyzer analyzer = new SingleChannelRangeAnalyzer(min, max, minLength);
            analyzer.OutOfRange += Analyzer_OutOfRange;
            analyzer.Analyze(sig.Value);
            WpfPlot1.Refresh();
        }

        private void Analyzer_OutOfRange(object sender, OutOfRangeEventArgs e)
        {
            _markup.Add(e);
            AddRangeMarkers(e, _markupFreq);
        }

        private void Button_Write_Markup(object sender, RoutedEventArgs e)
        {
            if (_markup.Count == 0)
            {
                MessageBox.Show("Нет разметки для сохранения.");
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "csv-файл (*.csv)|*.csv",
                FileName = "MyMarkup",
                DefaultExt = "csv"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                MarkupWriter.Write(_markupFreq, _markup, saveFileDialog.FileName);
            }
        }

        private void Button_Load_Markup(object sender, RoutedEventArgs e)
        {
            OpenFileDialog myDialog = new OpenFileDialog
            {
                Filter = "csv-файл (*.csv)|*.csv",
                CheckFileExists = true,
                Multiselect = false
            };

            if (myDialog.ShowDialog() == true)
            {
                ClearRangeMarkers();
                _markup = MarkupLoader.Load(myDialog.FileName, out _markupFreq);
                foreach (OutOfRangeEventArgs element in _markup)
                {
                    AddRangeMarkers(element, _markupFreq);
                }
                WpfPlot1.Refresh();
            }
        }

        private void Button_Click_CutUp(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            float upCut = float.Parse(upCut_textBox.Text, CultureInfo.InvariantCulture);
            ApplyCut(cutter => cutter.CutUp(upCut));
        }

        private void Button_Click_CutDown(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            float downCut = float.Parse(downCut_textBox.Text, CultureInfo.InvariantCulture);
            ApplyCut(cutter => cutter.CutDown(downCut));
        }

        private void Button_Click_CutUpAndDown(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            float upCut = float.Parse(upCut_textBox.Text, CultureInfo.InvariantCulture);
            float downCut = float.Parse(downCut_textBox.Text, CultureInfo.InvariantCulture);
            ApplyCut(cutter => cutter.CutUpAndDown(upCut, downCut));
        }

        private void ApplyCut(Action<ThresholdCutter> action)
        {
            int lastIndex = _signalList.Count - 1;
            SingleChannelSignal sig = _signalList[lastIndex];
            ThresholdCutter cutter = new ThresholdCutter();
            cutter.SetSignal(sig);
            action(cutter);

            WpfPlot1.Plot.Remove(_signalPlottables[lastIndex]);
            _signalPlottables[lastIndex] = WpfPlot1.Plot.Add.ScatterLine(sig.TimeTick, sig.Value);
            WpfPlot1.Refresh();
        }
    }
}
