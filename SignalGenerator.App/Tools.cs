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


        // Временный метод суммирования до переноса в SignalOperations.
        public static SingleChannelSignal Summ(System.Collections.Generic.List<SingleChannelSignal> signalList)
        {
            if (signalList == null || signalList.Count == 0)
                return null;

            float freq = signalList[0].Frequency;
            int maxLen = 0;
            for (int i = 0; i < signalList.Count; i++)
            {
                if (Math.Abs(signalList[i].Frequency - freq) > 1e-5f)
                    return null;
                if (signalList[i].Data.Length > maxLen)
                    maxLen = signalList[i].Data.Length;
            }

            float[] sumValues = new float[maxLen];
            for (int i = 0; i < signalList.Count; i++)
            {
                for (int j = 0; j < signalList[i].Data.Length; j++)
                    sumValues[j] += signalList[i].Data[j];
            }

            return new SingleChannelSignal(sumValues, freq);
        }

        // Временный метод склейки до переноса в SignalOperations.
        public static SingleChannelSignal Concat(System.Collections.Generic.List<SingleChannelSignal> signalList)
        {
            if (signalList == null || signalList.Count == 0)
                return null;

            float freq = signalList[0].Frequency;
            int total = 0;
            for (int i = 0; i < signalList.Count; i++)
            {
                if (Math.Abs(signalList[i].Frequency - freq) > 1e-5f)
                    return null;
                total += signalList[i].Data.Length;
            }

            float[] result = new float[total];
            int offset = 0;
            for (int i = 0; i < signalList.Count; i++)
            {
                Array.Copy(signalList[i].Data, 0, result, offset, signalList[i].Data.Length);
                offset += signalList[i].Data.Length;
            }

            return new SingleChannelSignal(result, freq);
        }
    }
}
