using ATRIA.Application.Features.Ai.Helpers;

namespace ATRIA.Application.Features.MeetingNotes.Helpers;

// Düzeyler 0 ile 1 arası. ClippedRatio: patlayan (tavana vuran) örneklerin oranı.
public record SoundQuality(double VoiceLevel, double NoiseLevel, double ClippedRatio, bool IsPoor);

// Sesin kendisine bakarak "yazıya güvenilir mi?" sorusunu cevaplar: kısık, gürültülü ya da patlayan ses.
// Sınırlar ilk tahmindir, gerçek toplantılarda ölçülüp ayarlanacak.
public static class SoundQualityMeter
{
    private const int FrameSamples = 480;          // 30 ms
    private const int ClippedSample = 32_700;      // 16 bitte tavan 32.767

    private const double MinVoiceLevel = 0.015;    // Bundan kısık konuşma
    private const double MinVoiceToNoise = 2.5;    // Konuşma, ortamın gürültüsünden en az bu kadar yüksek olmalı
    private const double MaxClippedRatio = 0.01;

    public static SoundQuality Measure(byte[] wav)
    {
        ReadOnlySpan<short> samples = WavAudio.ReadSamples(wav);
        var levels = new List<double>(samples.Length / FrameSamples + 1);
        int clipped = 0;

        for (int start = 0; start < samples.Length; start += FrameSamples)
        {
            ReadOnlySpan<short> frame = samples.Slice(start, Math.Min(FrameSamples, samples.Length - start));
            double energy = 0;

            foreach (short sample in frame)
            {
                double value = sample / 32_768d;
                energy += value * value;
                clipped += Math.Abs((int)sample) >= ClippedSample ? 1 : 0;
            }

            levels.Add(Math.Sqrt(energy / frame.Length));
        }

        // Hecelerin arası sessizdir: en sessiz anlar gürültüyü, en yüksek anlar konuşmayı gösterir
        levels.Sort();
        double noise = At(levels, 0.1);
        double voice = At(levels, 0.9);
        double clippedRatio = samples.IsEmpty ? 0 : clipped / (double)samples.Length;

        bool isPoor = voice < MinVoiceLevel || voice < noise * MinVoiceToNoise || clippedRatio > MaxClippedRatio;
        return new SoundQuality(Math.Round(voice, 4), Math.Round(noise, 4), Math.Round(clippedRatio, 4), isPoor);
    }

    private static double At(List<double> sortedLevels, double position)
    {
        return sortedLevels.Count == 0 ? 0 : sortedLevels[(int)((sortedLevels.Count - 1) * position)];
    }
}