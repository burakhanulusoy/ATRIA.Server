using System.Buffers.Binary;

namespace ATRIA.Application.Features.MeetingMemories.Helpers;

// Yapay zekânın verdiği anlam sayılarını küçültüp saklar ve soruyla karşılaştırır.
// Her sayı tek bayta iner (4 kat küçülür), sıralamayı etkilemez. Biçim: [bir vektördeki sayı adedi][vektörler], Base64.
public static class MeetingVectors
{
    private const int HeaderSize = sizeof(int);
    private const float Scale = 127;

    public static string Pack(IReadOnlyList<float[]> vectors)
    {
        int size = vectors[0].Length;
        byte[] data = new byte[HeaderSize + vectors.Count * size];
        BinaryPrimitives.WriteInt32LittleEndian(data, size);

        int position = HeaderSize;
        foreach (float value in vectors.SelectMany(Normalize))
        {
            data[position++] = unchecked((byte)(sbyte)MathF.Round(value * Scale));
        }

        return Convert.ToBase64String(data);
    }

    // Toplantının soruya EN yakın maddesinin benzerliği (en fazla 1). Tek bir madde bile soruyla ilgiliyse toplantı öne çıkar.
    public static double FindBestMatch(string packed, float[] question)
    {
        byte[] data = Convert.FromBase64String(packed);
        int size = BinaryPrimitives.ReadInt32LittleEndian(data);
        if (size != question.Length)
        {
            return -1;   // Başka bir modelin sayıları: karşılaştırılamaz
        }

        float[] normalized = Normalize(question);
        double best = -1;

        for (int start = HeaderSize; start + size <= data.Length; start += size)
        {
            double sum = 0;
            for (int i = 0; i < size; i++)
            {
                sum += unchecked((sbyte)data[start + i]) * normalized[i];
            }

            best = Math.Max(best, sum / Scale);
        }

        return best;
    }

    // Boyu 1'e getirilir: benzerlik, iki vektörün çarpımından ibaret olur
    private static float[] Normalize(float[] vector)
    {
        float length = MathF.Sqrt(vector.Sum(v => v * v));
        return length == 0 ? vector : vector.Select(v => v / length).ToArray();
    }
}