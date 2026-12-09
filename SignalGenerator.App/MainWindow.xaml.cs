using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ScottPlot;
using ScottPlot.Plottables;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    // Этот класс управляет главным окном приложения: генерацией, обработкой и анализом пересечений порога.
    public partial class MainWindow : Window
    {
        private readonly List<SingleChannelSignal> _signalList = new List<SingleChannelSignal>();
        private readonly List<IPlottable> _signalPlottables = new List<IPlottable>();
        private List<OutOfRangeEventArgs> _markup = new List<OutOfRangeEventArgs>();
        private readonly List<VerticalLine> _rangeMarkerList = new List<VerticalLine>();
        private float _markupFreq;

        private readonly ThresholdAnalyzer _analyzer = new ThresholdAnalyzer();
        private SignalMarkerRenderer _markerRenderer;
        private SignalAnalysisResult _analysisResult;
        private readonly CrossingCounter _crossingCounter = new CrossingCounter();
        private readonly PeriodEstimator _periodEstimator = new PeriodEstimator();

        public MainWindow()
        {
            InitializeComponent();
            _markerRenderer = new SignalMarkerRenderer(WpfPlot1.Plot);

            // Подписка на событие MarkerDetected выполняется строго один раз в конструкторе окна.
            _analyzer.MarkerDetected += ShowMarker;
            _analyzer.MarkerDetected += AppendMarkerRow;
            _analyzer.MarkerDetected += _crossingCounter.OnMarkerDetected;
            _analyzer.MarkerDetected += _periodEstimator.OnMarkerDetected;

            SignalTypeComboBox.ItemsSource = Enum.GetValues(typeof(SignalType));
            SignalTypeComboBox.SelectedIndex = 0;
        }

        // Обработчик события MarkerDetected отображает графический маркер на графике.
        private void ShowMarker(object sender, MarkerDetectedEventArgs e)
        {
            _markerRenderer.AddMarker(e.Time, e.Value, e.Marker.Direction);
        }

        // Обработчик события MarkerDetected добавляет строку с описанием пересечения в список.
        private void AppendMarkerRow(object sender, MarkerDetectedEventArgs e)
        {
            string directionText = e.Marker.Direction == CrossingDirection.Up ? "вверх" : "вниз";
            string row = $"{e.Time:F3} с; {e.Value:G}; {directionText}";
            MarkerListBox.Items.Add(row);
        }

        // Метод согласованно очищает все результаты анализа пересечений, сохраняя кривые сигналов.
        private void ClearAnalysis()
        {
            if (_markerRenderer != null)
            {
                _markerRenderer.ClearMarkers();
            }
            if (MarkerListBox != null)
            {
                MarkerListBox.Items.Clear();
            }
            if (SummaryTextBlock != null)
            {
                SummaryTextBlock.Text = string.Empty;
            }
            _analysisResult = null;
            _crossingCounter.Reset();
            _periodEstimator.Reset();
            if (CrossingStatsTextBlock != null)
                CrossingStatsTextBlock.Text = string.Empty;
            if (PeriodEstimateTextBlock != null)
                PeriodEstimateTextBlock.Text = string.Empty;
        }

        // Обработчик кнопки «Найти пересечения»: анализирует последнюю добавленную кривую.
        private void Button_Click_FindCrossings(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов для анализа пересечений.");
                return;
            }

            if (!TryParseInput(ThresholdTextBox.Text, "Порог", out float threshold))
                return;

            SingleChannelSignal signal = _signalList.Last();
            ClearAnalysis();
            try
            {
                _analysisResult = _analyzer.Analyze(signal, threshold);
                SummaryTextBlock.Text = $"Найдено пересечений: {_analysisResult.Markers.Count}";
                CrossingStatsTextBlock.Text = $"Вверх: {_crossingCounter.UpCount}, вниз: {_crossingCounter.DownCount}";
                PeriodEstimateTextBlock.Text = _periodEstimator.EstimatedPeriod.HasValue
                    ? $"Оценка периода: {_periodEstimator.EstimatedPeriod.Value:F3} с"
                    : "Оценка периода: не определена";
            }
            catch (ArgumentException ex)
            {
                ClearAnalysis();
                MessageBox.Show(ex.Message, "Ошибка анализа пересечений");
            }

            WpfPlot1.Refresh();
        }

        // Обработчик кнопки «Очистить маркеры»: сбрасывает разметку и один раз обновляет график.
        private void Button_Click_ClearMarkers(object sender, RoutedEventArgs e)
        {
            ClearAnalysis();
            WpfPlot1.Refresh();
        }

        // Метод строит ось времени (с) для отрисовки кривой сигнала.
        private static float[] BuildTimeAxis(SingleChannelSignal signal)
        {
            float[] times = new float[signal.Data.Length];
            for (int i = 0; i < times.Length; i++)
            {
                times[i] = i / signal.Frequency;
            }
            return times;
        }

        // Метод безопасно разбирает вещественное число и отсеивает NaN и бесконечность.
        private static bool TryParseInput(string text, string fieldName, out float value)
        {
            string normalized = (text ?? string.Empty).Trim().Replace(',', '.');
            if (!float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                || float.IsNaN(value)
                || float.IsInfinity(value))
            {
                MessageBox.Show($"Некорректное число в поле «{fieldName}».", "Ошибка ввода");
                return false;
            }
            return true;
        }

        private void SignalTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SinePanel == null || !(SignalTypeComboBox.SelectedItem is SignalType selectedType))
                return;

            SinePanel.Visibility = Visibility.Collapsed;
            LinePanel.Visibility = Visibility.Collapsed;
            NoisePanel.Visibility = Visibility.Collapsed;
            SquarePanel.Visibility = Visibility.Collapsed;
            SawtoothPanel.Visibility = Visibility.Collapsed;
            TrianglePanel.Visibility = Visibility.Collapsed;

            switch (selectedType)
            {
                case SignalType.Sine:
                    SinePanel.Visibility = Visibility.Visible;
                    break;
                case SignalType.Line:
                    LinePanel.Visibility = Visibility.Visible;
                    break;
                case SignalType.Noise:
                    NoisePanel.Visibility = Visibility.Visible;
                    break;
                case SignalType.Square:
                    SquarePanel.Visibility = Visibility.Visible;
                    break;
                case SignalType.Sawtooth:
                    SawtoothPanel.Visibility = Visibility.Visible;
                    break;
                case SignalType.Triangle:
                    TrianglePanel.Visibility = Visibility.Visible;
                    break;
            }
        }

        private GeneratorParameters ReadParameters(SignalType type)
        {
            switch (type)
            {
                case SignalType.Sine:
                    if (!TryParseInput(period_textBox.Text, "Период", out float period) ||
                        !TryParseInput(phase_textBox.Text, "Фаза", out float phase) ||
                        !TryParseInput(scale_textBox.Text, "Амплитуда", out float amplitude))
                        return null;
                    return new SineParameters { Period = period, Phase = phase, Amplitude = amplitude };

                case SignalType.Line:
                    if (!TryParseInput(k_textBox.Text, "k", out float k) ||
                        !TryParseInput(b_textBox.Text, "b", out float b))
                        return null;
                    return new LineParameters { K = k, B = b };

                case SignalType.Noise:
                    if (!TryParseInput(Amplitude_textBox.Text, "Размах", out float range))
                        return null;
                    return new NoiseParameters { Range = range };

                case SignalType.Square:
                    if (!TryParseInput(SquarePeriodTextBox.Text, "Период", out float sqPeriod) ||
                        !TryParseInput(SquarePhaseTextBox.Text, "Фаза", out float sqPhase) ||
                        !TryParseInput(SquareAmplitudeTextBox.Text, "Амплитуда", out float sqAmp) ||
                        !TryParseInput(SquareDutyTextBox.Text, "Скважность", out float sqDuty))
                        return null;
                    return new SquareParameters { Period = sqPeriod, Phase = sqPhase, Amplitude = sqAmp, DutyCycle = sqDuty };

                case SignalType.Sawtooth:
                    if (!TryParseInput(SawPeriodTextBox.Text, "Период", out float sawPeriod) ||
                        !TryParseInput(SawPhaseTextBox.Text, "Фаза", out float sawPhase) ||
                        !TryParseInput(SawAmplitudeTextBox.Text, "Амплитуда", out float sawAmp))
                        return null;
                    return new SawtoothParameters { Period = sawPeriod, Phase = sawPhase, Amplitude = sawAmp };

                case SignalType.Triangle:
                    if (!TryParseInput(TriPeriodTextBox.Text, "Период", out float triPeriod) ||
                        !TryParseInput(TriPhaseTextBox.Text, "Фаза", out float triPhase) ||
                        !TryParseInput(TriAmplitudeTextBox.Text, "Амплитуда", out float triAmp))
                        return null;
                    return new TriangleParameters { Period = triPeriod, Phase = triPhase, Amplitude = triAmp };

                default:
                    return null;
            }
        }

        private void Button_Click_Generate(object sender, RoutedEventArgs e)
        {
            if (!(SignalTypeComboBox.SelectedItem is SignalType selectedType))
                return;

            if (!TryParseInput(freq_textBox.Text, "Частота", out float samplingRate) ||
                !TryParseInput(len_textBox.Text, "Длина", out float duration))
                return;

            GeneratorParameters parameters = ReadParameters(selectedType);
            if (parameters == null)
                return;

            try
            {
                ISignalGenerator generator = SignalGeneratorFactory.Create(parameters);
                SingleChannelSignal signal = generator.Generate(new SamplingParameters(samplingRate, duration));
                AddSignal(signal);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка генерации");
            }
        }

        // Добавление новой кривой всегда очищает прежнюю разметку пересечений.
        private void AddSignal(SingleChannelSignal signal)
        {
            ClearAnalysis();
            _signalList.Add(signal);
            IPlottable line = WpfPlot1.Plot.Add.ScatterLine(BuildTimeAxis(signal), signal.Data);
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
            _rangeMarkerList.Add(start);
            _rangeMarkerList.Add(end);
        }

        private void ClearRangeMarkers()
        {
            foreach (VerticalLine marker in _rangeMarkerList)
            {
                WpfPlot1.Plot.Remove(marker);
            }
            _rangeMarkerList.Clear();
            WpfPlot1.Refresh();
        }

        private void Button_Clear(object sender, RoutedEventArgs e)
        {
            ClearAnalysis();
            _signalList.Clear();
            _signalPlottables.Clear();
            _markup.Clear();
            _rangeMarkerList.Clear();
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
                try
                {
                    SingleChannelSignalWriter.Write(_signalList.Last(), saveFileDialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка сохранения");
                }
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
                try
                {
                    AddSignal(SingleChannelSignalReader.Read(myDialog.FileName));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка загрузки");
                }
            }
        }

        private void Button_Click_Remove(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов для удаления.");
                return;
            }

            ClearAnalysis();
            ClearRangeMarkers();
            int lastIndex = _signalList.Count - 1;
            WpfPlot1.Plot.Remove(_signalPlottables[lastIndex]);
            _signalPlottables.RemoveAt(lastIndex);
            _signalList.RemoveAt(lastIndex);
            WpfPlot1.Refresh();
        }

        private void Button_Click_Summ(object sender, RoutedEventArgs e)
        {
            try
            {
                AddSignal(SignalOperations.Sum(_signalList));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка суммирования");
            }
        }

        private void Button_Click_Concat(object sender, RoutedEventArgs e)
        {
            try
            {
                AddSignal(SignalOperations.Concat(_signalList));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка склейки");
            }
        }

        private void Button_Click_Resample(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов для изменения частоты.");
                return;
            }
            if (!TryParseInput(newFreq_textBox.Text, "Новая частота", out float newFreq))
                return;

            try
            {
                ClearAnalysis();
                int lastIndex = _signalList.Count - 1;
                SingleChannelSignal resampled = Resampler.Resample(_signalList[lastIndex], newFreq);
                _signalList[lastIndex] = resampled;

                WpfPlot1.Plot.Remove(_signalPlottables[lastIndex]);
                _signalPlottables[lastIndex] = WpfPlot1.Plot.Add.ScatterLine(BuildTimeAxis(resampled), resampled.Data);
                WpfPlot1.Plot.Axes.AutoScale();
                WpfPlot1.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка изменения частоты");
            }
        }

        private void Button_Click_Offline(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            if (!TryParseInput(Window_textBox.Text, "Окно (с)", out float windowSizeSec))
                return;

            try
            {
                SingleChannelSignal last = _signalList.Last();
                int intWindowSize = (int)(windowSizeSec * last.Frequency + 0.5f);
                if (intWindowSize % 2 == 0)
                    intWindowSize++;

                bool useMedian = FilterTypeComboBox.SelectedIndex == 1;
                float[] result = useMedian
                    ? OfflineMedianFilter.Filter(last.Data, intWindowSize)
                    : OfflineFilter.Filter(last.Data, intWindowSize);

                AddSignal(new SingleChannelSignal(result, last.Frequency));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка фильтрации");
            }
        }

        private void Button_Click_Online(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            if (!TryParseInput(Window_textBox.Text, "Окно (с)", out float windowSizeSec))
                return;

            try
            {
                SingleChannelSignal last = _signalList.Last();
                int intWindowSize = (int)(windowSizeSec * last.Frequency + 0.5f);
                float[] data = last.Data;
                const int chunkSize = 7;

                bool useMedian = FilterTypeComboBox.SelectedIndex == 1;
                if (useMedian && intWindowSize % 2 == 0)
                    intWindowSize++;

                List<float> result = new List<float>();
                if (useMedian)
                {
                    OnlineMedianFilter medianFilter = new OnlineMedianFilter(intWindowSize);
                    for (int i = 0; i < data.Length; i += chunkSize)
                    {
                        float[] chunk = data.Skip(i).Take(chunkSize).ToArray();
                        result.AddRange(medianFilter.Filter(chunk));
                    }
                }
                else
                {
                    OnlineFilter avgFilter = new OnlineFilter(intWindowSize);
                    for (int i = 0; i < data.Length; i += chunkSize)
                    {
                        float[] chunk = data.Skip(i).Take(chunkSize).ToArray();
                        result.AddRange(avgFilter.Filter(chunk));
                    }
                }

                AddSignal(new SingleChannelSignal(result.ToArray(), last.Frequency));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка фильтрации");
            }
        }

        private void Button_Click_Analyze(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }

            if (!TryParseInput(min_textBox.Text, "Минимум", out float min) ||
                !TryParseInput(max_textBox.Text, "Максимум", out float max) ||
                !TryParseInput(duration_textBox.Text, "Длительность", out float duration))
                return;

            try
            {
                SingleChannelSignal sig = _signalList.Last();
                int minLength = (int)(duration * sig.Frequency + 0.5f);

                ClearRangeMarkers();
                _markup.Clear();
                _markupFreq = sig.Frequency;

                SingleChannelRangeAnalyzer analyzer = new SingleChannelRangeAnalyzer(min, max, minLength);
                analyzer.OutOfRange += Analyzer_OutOfRange;
                analyzer.Analyze(sig.Data);
                WpfPlot1.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка анализа");
            }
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
                try
                {
                    MarkupWriter.Write(_markupFreq, _markup, saveFileDialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка сохранения разметки");
                }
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
                try
                {
                    ClearRangeMarkers();
                    _markup = MarkupLoader.Load(myDialog.FileName, out _markupFreq);
                    foreach (OutOfRangeEventArgs element in _markup)
                    {
                        AddRangeMarkers(element, _markupFreq);
                    }
                    WpfPlot1.Refresh();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка загрузки разметки");
                }
            }
        }

        private void Button_Click_CutUp(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }
            if (!TryParseInput(upCut_textBox.Text, "Верхний порог", out float upCut))
                return;

            ApplyCut(cutter => cutter.CutUp(upCut));
        }

        private void Button_Click_CutDown(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }
            if (!TryParseInput(downCut_textBox.Text, "Нижний порог", out float downCut))
                return;

            ApplyCut(cutter => cutter.CutDown(downCut));
        }

        private void Button_Click_CutUpAndDown(object sender, RoutedEventArgs e)
        {
            if (_signalList.Count == 0)
            {
                MessageBox.Show("Нет сигналов.");
                return;
            }
            if (!TryParseInput(upCut_textBox.Text, "Верхний порог", out float upCut) ||
                !TryParseInput(downCut_textBox.Text, "Нижний порог", out float downCut))
                return;

            ApplyCut(cutter => cutter.CutUpAndDown(upCut, downCut));
        }

        private void ApplyCut(Action<ThresholdCutter> action)
        {
            try
            {
                ClearAnalysis();
                int lastIndex = _signalList.Count - 1;
                SingleChannelSignal sig = _signalList[lastIndex];
                ThresholdCutter cutter = new ThresholdCutter();
                cutter.SetSignal(sig);
                action(cutter);

                WpfPlot1.Plot.Remove(_signalPlottables[lastIndex]);
                _signalPlottables[lastIndex] = WpfPlot1.Plot.Add.ScatterLine(BuildTimeAxis(sig), sig.Data);
                WpfPlot1.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка обрезки");
            }
        }
    }
}
