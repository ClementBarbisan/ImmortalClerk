using System;
using UnityEngine;

/// <summary>
/// The colours of a set of pictures: their average, and how they vary around it. Recolour gives them to another
/// picture, which keeps its drawing: this is how a new technology's or word's picture takes after the pictures of
/// the sentence that led to it, without showing what is in them.
/// </summary>
public class PicturePalette
{
    // Keeps flat pictures from being stretched into noise.
    private const double Floor = 1e-4;

    private readonly double[] _mean = new double[3];
    private readonly double[,] _spread = new double[3, 3];
    private int _count;

    public void Add(Color c)
    {
        double[] v = { c.r, c.g, c.b };
        for (int i = 0; i < 3; i++)
        {
            _mean[i] += v[i];
            for (int j = 0; j < 3; j++)
                _spread[i, j] += v[i] * v[j];
        }
        _count++;
    }

    /// <summary>Moves the picture's colours towards this palette: 0 leaves them alone, 1 takes it fully. Then makes them
    /// less vivid: 1 leaves them, 0 is grey.</summary>
    public void Recolour(Texture2D picture, float amount, float vividness = 1f)
    {
        if (_count == 0 || (amount <= 0f && vividness >= 1f))
            return;
        Color[] pixels = picture.GetPixels();
        PicturePalette own = new PicturePalette();
        // One pixel in seven is plenty to measure a picture.
        for (int i = 0; i < pixels.Length; i += 7)
            own.Add(pixels[i]);

        // The smallest change of colours that turns one palette into the other.
        double[,] from = own.Covariance(), to = Covariance();
        double[,] root = Power(from, 0.5), inverse = Power(from, -0.5);
        double[,] map = Multiply(Multiply(inverse, Power(Multiply(Multiply(root, to), root), 0.5)), inverse);
        double[] v = new double[3], w = new double[3];
        for (int p = 0; p < pixels.Length; p++)
        {
            Color c = pixels[p];
            v[0] = c.r - own._mean[0] / own._count;
            v[1] = c.g - own._mean[1] / own._count;
            v[2] = c.b - own._mean[2] / own._count;
            for (int i = 0; i < 3; i++)
                w[i] = map[i, 0] * v[0] + map[i, 1] * v[1] + map[i, 2] * v[2] + _mean[i] / _count;
            pixels[p] = new Color(Mathf.Lerp(c.r, Mathf.Clamp01((float)w[0]), amount),
                Mathf.Lerp(c.g, Mathf.Clamp01((float)w[1]), amount),
                Mathf.Lerp(c.b, Mathf.Clamp01((float)w[2]), amount), c.a);
            if (vividness < 1f)
            {
                float grey = pixels[p].grayscale;
                pixels[p] = Color.Lerp(new Color(grey, grey, grey, c.a), pixels[p], vividness);
            }
        }
        picture.SetPixels(pixels);
        picture.Apply();
    }

    private double[,] Covariance()
    {
        double[,] c = new double[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                c[i, j] = _spread[i, j] / _count - _mean[i] / _count * (_mean[j] / _count) + (i == j ? Floor : 0.0);
        return c;
    }

    private static double[,] Multiply(double[,] a, double[,] b)
    {
        double[,] c = new double[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                for (int k = 0; k < 3; k++)
                    c[i, j] += a[i, k] * b[k, j];
        return c;
    }

    /// <summary>A symmetric matrix to a power, from its eigenvectors (Jacobi's rotations).</summary>
    private static double[,] Power(double[,] matrix, double power)
    {
        double[,] a = (double[,])matrix.Clone();
        double[,] v = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
        for (int turn = 0; turn < 12; turn++)
        {
            for (int p = 0; p < 2; p++)
            {
                for (int q = p + 1; q < 3; q++)
                {
                    if (Math.Abs(a[p, q]) < 1e-14)
                        continue;
                    double angle = 0.5 * Math.Atan2(2.0 * a[p, q], a[q, q] - a[p, p]);
                    double c = Math.Cos(angle), s = Math.Sin(angle);
                    for (int k = 0; k < 3; k++)
                    {
                        double x = a[k, p], y = a[k, q];
                        a[k, p] = c * x - s * y;
                        a[k, q] = s * x + c * y;
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        double x = a[p, k], y = a[q, k];
                        a[p, k] = c * x - s * y;
                        a[q, k] = s * x + c * y;
                        x = v[k, p];
                        y = v[k, q];
                        v[k, p] = c * x - s * y;
                        v[k, q] = s * x + c * y;
                    }
                }
            }
        }
        double[,] result = new double[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                for (int k = 0; k < 3; k++)
                    result[i, j] += v[i, k] * Math.Pow(Math.Max(a[k, k], 1e-9), power) * v[j, k];
        return result;
    }
}
