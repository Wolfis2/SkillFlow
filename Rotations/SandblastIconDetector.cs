using System.Drawing;

namespace SkillFlow;

internal sealed class SandblastIconDetector {
    internal readonly record struct Measurements(double Top, double Bottom, double Left, double Dark, double Glow) {
        public bool IsFull => Top >= 0.25 && Bottom >= 0.15 && Left >= 0.10 && Dark >= 0.15 && Glow >= 0.30;
    }

    private long _nextSample;
    private int _fullSamples;
    private int _notFullSamples;
    private bool _waitingForConsumption;
    private long _lastCastAt;

    public bool Confirmed => _fullSamples >= 2 && !_waitingForConsumption;
    public bool WaitingForConsumption => _waitingForConsumption;

    public void ResetSamples() {
        _nextSample = 0;
        _fullSamples = 0;
        _notFullSamples = 0;
    }

    public void MarkCast(long now) {
        _waitingForConsumption = true;
        _lastCastAt = now;
        ResetSamples();
    }

    public bool Poll(long now, Func<bool?> sample) {
        if (now < _nextSample) return false;
        _nextSample = now + 100;
        bool? full = sample();
        if (!full.HasValue) {
            _fullSamples = 0;
            _notFullSamples = 0;
        } else if (full.Value) {
            _notFullSamples = 0;
            _fullSamples = Math.Min(_fullSamples + 1, 2);
            if (_waitingForConsumption && _fullSamples >= 2 && now - _lastCastAt >= 3000)
                _waitingForConsumption = false;
        } else {
            _fullSamples = 0;
            _notFullSamples = Math.Min(_notFullSamples + 1, 2);
            if (_notFullSamples >= 2) _waitingForConsumption = false;
        }
        return true;
    }

    public static bool IsFull(int width, int height, Func<int, int, Color> pixel) =>
        Measure(width, height, pixel).IsFull;

    public static Measurements Measure(int width, int height, Func<int, int, Color> pixel) {
        if (width < 24 || height < 24) return default;
        return new Measurements(
            Math.Max(Fraction(width, height, pixel, 0.30, 0.035, 0.49, 0.065, IsGold),
                BestTopRow(width, height, pixel)),
            Fraction(width, height, pixel, 0.12, 0.89, 0.45, 0.99, IsGold),
            Math.Max(Fraction(width, height, pixel, 0.03, 0.18, 0.12, 0.70, IsGold),
                BestLeftColumn(width, height, pixel)),
            Fraction(width, height, pixel, 0.18, 0.30, 0.42, 0.70, IsDark),
            Fraction(width, height, pixel, 0.56, 0.32, 0.77, 0.59, IsGlow));
    }

    private static bool IsGold(Color c) =>
        c.R >= 155 && c.G >= 135 && c.R >= c.B + 40 && c.G >= c.B + 30;

    private static bool IsRingColor(Color c) => IsGold(c) ||
        (c.G >= 155 && c.B >= 155 && c.G >= c.R + 30 && c.B >= c.R + 30);

    private static double BestTopRow(int width, int height, Func<int, int, Color> pixel) {
        int left = (int)(width * 0.30), right = (int)(width * 0.49);
        double best = 0;
        for (int y = 0; y < Math.Max(1, (int)(height * 0.18)); y++) {
            int count = 0;
            for (int x = left; x < right; x++) if (IsRingColor(pixel(x, y))) count++;
            best = Math.Max(best, (double)count / (right - left));
        }
        return best;
    }

    private static double BestLeftColumn(int width, int height, Func<int, int, Color> pixel) {
        int top = (int)(height * 0.18), bottom = (int)(height * 0.70);
        double best = 0;
        for (int x = 0; x < Math.Max(1, (int)(width * 0.15)); x++) {
            int count = 0;
            for (int y = top; y < bottom; y++) if (IsRingColor(pixel(x, y))) count++;
            best = Math.Max(best, (double)count / (bottom - top));
        }
        return best;
    }

    private static bool IsDark(Color c) => Math.Max(c.R, Math.Max(c.G, c.B)) < 110;

    private static bool IsGlow(Color c) => c.R >= 235 && c.G >= 220 && c.B >= 160;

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
