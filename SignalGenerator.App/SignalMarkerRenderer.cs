using System;
using System.Collections.Generic;
using ScottPlot;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    // Этот класс отвечает только за добавление и удаление графических меток пересечений на графике ScottPlot.
    public sealed class SignalMarkerRenderer
    {
        private readonly Plot _plot;
        private readonly List<IPlottable> _markers = new List<IPlottable>();

        public SignalMarkerRenderer(Plot plot)
        {
            if (plot == null)
                throw new ArgumentNullException(nameof(plot), "Объект графика не может быть null.");

            _plot = plot;
        }

        // Метод добавляет на график точку-маркер (зелёную для Up, красную для Down) и сохраняет ссылку на неё.
        public void AddMarker(float time, float value, CrossingDirection direction)
        {
            ScottPlot.Plottables.Marker marker = _plot.Add.Marker(time, value);
            marker.MarkerStyle.Shape = MarkerShape.FilledCircle;
            marker.MarkerStyle.Size = 9;

            Color color = direction == CrossingDirection.Up ? Colors.Green : Colors.Red;
            marker.MarkerStyle.FillColor = color;
            marker.MarkerStyle.OutlineColor = color;

            _markers.Add(marker);
        }

        // Метод удаляет с графика только добавленные этим классом метки, не затрагивая кривые сигналов.
        public void ClearMarkers()
        {
            foreach (IPlottable marker in _markers)
            {
                _plot.Remove(marker);
            }
            _markers.Clear();
        }
    }
}
