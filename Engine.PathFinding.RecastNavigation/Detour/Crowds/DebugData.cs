using Engine.Mathematics;
using System;
using System.Linq;

namespace Engine.PathFinding.RecastNavigation.Detour.Crowds
{
    /// <summary>
    /// Sample data
    /// </summary>
    struct DebugData
    {
        public Vector3 Vel;
        public float Ssize;
        public float Pen;
        public float Vpen;
        public float Vcpen;
        public float Spen;
        public float Tpen;

        public static void NormalizeArray(DebugData[] arr, int n)
        {
            var aPen = arr.Select(a => a.Pen).ToArray();
            var aVpen = arr.Select(a => a.Vpen).ToArray();
            var aVcpen = arr.Select(a => a.Vcpen).ToArray();
            var aSpen = arr.Select(a => a.Spen).ToArray();
            var aTpen = arr.Select(a => a.Tpen).ToArray();

            NormalizeArray(aPen, n);
            NormalizeArray(aVpen, n);
            NormalizeArray(aVcpen, n);
            NormalizeArray(aSpen, n);
            NormalizeArray(aTpen, n);

            for (int i = 0; i < n; i++)
            {
                arr[i].Pen = aPen[i];
                arr[i].Vpen = aVpen[i];
                arr[i].Vcpen = aVcpen[i];
                arr[i].Spen = aSpen[i];
                arr[i].Tpen = aTpen[i];
            }
        }
        private static void NormalizeArray(float[] arr, int n)
        {
            // Normalize penaly range.
            float min = float.MaxValue;
            float max = float.MinValue;
            for (int i = 0; i < n; ++i)
            {
                min = MathF.Min(min, arr[i]);
                max = MathF.Max(max, arr[i]);
            }

            float range = max - min;
            float s = range > 0.001f ? (1.0f / range) : 1;
            for (int i = 0; i < n; ++i)
            {
                arr[i] = Math.Clamp((arr[i] - min) * s, 0.0f, 1.0f);
            }
        }
    }
}
