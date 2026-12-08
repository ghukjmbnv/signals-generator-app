using System;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    // Этот вспомогательный класс временно хранит формулы генерации сигналов до этапа 3.3.
    // Операции суммирования и склеивания перенесены в SignalProcessing.Core.SignalOperations.
    internal static class Tools
    {
        // Генерирует линейный сигнал y(t) = k * t + b.
        public static SingleChannelSignal Line(float len, float freq, float k, float b)
        {
            int count = (int)(len * freq + 0.5f);
            float[] y = new float[count];
            float diff = 1f / freq;

            for (int i = 0; i < count; i++)
            {
                float t = i * diff;
                y[i] = k * t + b;
            }

            return new SingleChannelSignal(y, freq);
        }

        // Генерирует синусоидальный сигнал y(t) = scale * sin(2 * pi * (t - phase) / period).
        public static SingleChannelSignal Sin(float len, float freq, float period, float phase, float scale)
        {
            if (period <= 0f)
                throw new ArgumentOutOfRangeException(nameof(period), "Период синусоиды должен быть положительным.");

            int count = (int)(len * freq + 0.5f);
            float[] y = new float[count];
            float diff = 1f / freq;

            for (int i = 0; i < count; i++)
            {
                float t = i * diff;
                y[i] = scale * (float)Math.Sin((t - phase) * 2.0 * Math.PI / period);
            }

            return new SingleChannelSignal(y, freq);
        }

        // Генерирует белый шум с равномерным распределением на отрезке [-amplitude, amplitude].
        public static SingleChannelSignal Noise(float len, float freq, float amplitude)
        {
            if (amplitude < 0f)
                throw new ArgumentOutOfRangeException(nameof(amplitude), "Размах шума не может быть отрицательным.");

            Random random = new Random();
            int count = (int)(len * freq + 0.5f);
            float[] y = new float[count];

            for (int i = 0; i < count; i++)
            {
                y[i] = (float)(random.NextDouble() * 2.0 * amplitude - amplitude);
            }

            return new SingleChannelSignal(y, freq);
        }
    }
}
