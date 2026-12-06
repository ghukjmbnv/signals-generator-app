using System;
using System.Collections.Generic;
using System.Linq;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    // Этот вспомогательный класс содержит формулы генерации сигналов и операции из задачи 2.3.
    // Методы принимают параметры напрямую и не обращаются к элементам управления окна.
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

            return new SingleChannelSignal(freq, y);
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

            return new SingleChannelSignal(freq, y);
        }

        // Генерирует белый шум с равномерным распределением на отрезке [-amplitude, amplitude].
        public static SingleChannelSignal Noise(float len, float freq, float amplitude)
        {
            if (amplitude < 0f)
                throw new ArgumentOutOfRangeException(nameof(amplitude), "Амплитуда шума не может быть отрицательной.");

            Random random = new Random();
            int count = (int)(len * freq + 0.5f);
            float[] y = new float[count];

            for (int i = 0; i < count; i++)
            {
                y[i] = (float)(random.NextDouble() * 2.0 * amplitude - amplitude);
            }

            return new SingleChannelSignal(freq, y);
        }

        // Выполняет поэлементное суммирование списка сигналов с одинаковой частотой.
        public static SingleChannelSignal Summ(List<SingleChannelSignal> signalList)
        {
            if (signalList == null || signalList.Count == 0)
                return null;

            float freq = signalList[0].Freq;
            int maxLen = signalList.Select(el => el.Value.Length).Max();
            float[] sumValues = new float[maxLen];
            const double eps = 1e-5;

            for (int i = 0; i < signalList.Count; i++)
            {
                if (Math.Abs(signalList[i].Freq - freq) > eps)
                    return null;
            }

            for (int i = 0; i < signalList.Count; i++)
            {
                for (int j = 0; j < signalList[i].Value.Length; j++)
                {
                    sumValues[j] += signalList[i].Value[j];
                }
            }

            return new SingleChannelSignal(freq, sumValues);
        }

        // Выполняет последовательную склейку сигналов с одинаковой частотой.
        public static SingleChannelSignal Concat(List<SingleChannelSignal> signalList)
        {
            if (signalList == null || signalList.Count == 0)
                return null;

            float freq = signalList[0].Freq;
            const double eps = 1e-5;

            for (int i = 0; i < signalList.Count; i++)
            {
                if (Math.Abs(signalList[i].Freq - freq) > eps)
                    return null;
            }

            IEnumerable<float> concatValues = new float[0];
            for (int i = 0; i < signalList.Count; i++)
            {
                concatValues = concatValues.Concat(signalList[i].Value);
            }

            return new SingleChannelSignal(freq, concatValues.ToArray());
        }
    }
}
