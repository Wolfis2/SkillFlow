using System.Drawing;

namespace SkillFlow;

internal sealed class SandblastIconDetector {
    private long _nextSample;
    private int _fullSamples;

    public bool Pending => _fullSamples == 1;
    public bool Confirmed => _fullSamples >= 2;

    public void Reset() {
        _nextSample = 0;
        _fullSamples = 0;
    }

    public void Poll(long now, Func<bool> sample) {
        if (now < _nextSample) return;
        _nextSample = now + 100;
        _fullSamples = sample() ? Math.Min(_fullSamples + 1, 2) : 0;
    }

    public static bool IsFull(int width, int height, Func<int, int, Color> pixel) {
        if (width < 24 || height < 24) return false;
        return Fraction(width, height, pixel, 0.30, 0.035, 0.49, 0.065, IsGold) >= 0.90 &&
            Fraction(width, height, pixel, 0.12, 0.89, 0.45, 0.99, IsGold) >= 0.20 &&
            Fraction(width, height, pixel, 0.03, 0.18, 0.12, 0.70, IsGold) >= 0.20 &&
            Fraction(width, height, pixel, 0.18, 0.30, 0.42, 0.70, IsDark) >= 0.15;
    }

    private static bool IsGold(Color c) =>
        c.R >= 155 && c.G >= 135 && c.R >= c.B + 40 && c.G >= c.B + 30;

    private static bool IsDark(Color c) => Math.Max(c.R, Math.Max(c.G, c.B)) < 110;

    private static double Fraction(int width, int height, Func<int, int, Color> pixel,
        double x1, double y1, double x2, double y2, Func<Color, bool> matches) {
        int left = (int)(width * x1), right = Math.Max(left + 1, (int)(width * x2));
        int top = (int)(height * y1), bottom = Math.Max(top + 1, (int)(height * y2));
        int count = 0;
        for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
                if (matches(pixel(x, y))) count++;
        return (double)count / ((right - left) * (bottom - top));
    }
}
