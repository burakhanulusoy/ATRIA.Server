using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace ATRIA.Application.Features.Ai.Helpers;

// Yapay zekâya giden ses: 16 kHz, tek kanal, 16 bit WAV. Süre dosyadan hesaplanır, gönderenin söylediğine güvenilmez.
public static class WavAudio
{
    private const int HeaderBytes = 44;
    private const int SampleRate = 16000;
    private const int BytesPerSecond = SampleRate * 2;


    // Bu kadar saniyelik sesin dosya boyutu
    public static int ByteCount(int seconds)
    {
        return HeaderBytes + seconds * BytesPerSecond;
    }

    // Ses örnekleri. Biçimi önce ReadSeconds ile kontrol edilmiş olmalı.
    public static ReadOnlySpan<short> ReadSamples(byte[] wav)
    {
        return MemoryMarshal.Cast<byte, short>(wav.AsSpan(HeaderBytes));
    }

    // Beklediğimiz biçimde değilse null
    public static decimal? ReadSeconds(byte[] wav)
    {
        if (wav.Length <= HeaderBytes)
        {
            return null;
        }

        ReadOnlySpan<byte> header = wav.AsSpan(0, HeaderBytes);
        bool isExpectedFormat = header[..4].SequenceEqual("RIFF"u8)
            && header.Slice(8, 4).SequenceEqual("WAVE"u8)
            && BinaryPrimitives.ReadInt16LittleEndian(header.Slice(22, 2)) == 1
            && BinaryPrimitives.ReadInt32LittleEndian(header.Slice(24, 4)) == SampleRate
            && BinaryPrimitives.ReadInt16LittleEndian(header.Slice(34, 2)) == 16;

        return isExpectedFormat ? (wav.Length - HeaderBytes) / (decimal)BytesPerSecond : null;
    }

    // Bir saniyelik sessizlik: anahtarı ve ses modelini denemek için
    public static byte[] CreateSilence()
    {
        byte[] wav = new byte[HeaderBytes + BytesPerSecond];
        Span<byte> header = wav.AsSpan(0, HeaderBytes);

        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(4, 4), wav.Length - 8);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(16, 4), 16);
        BinaryPrimitives.WriteInt16LittleEndian(header.Slice(20, 2), 1);               // PCM
        BinaryPrimitives.WriteInt16LittleEndian(header.Slice(22, 2), 1);               // Tek kanal
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(24, 4), SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(28, 4), BytesPerSecond);
        BinaryPrimitives.WriteInt16LittleEndian(header.Slice(32, 2), 2);
        BinaryPrimitives.WriteInt16LittleEndian(header.Slice(34, 2), 16);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(40, 4), BytesPerSecond);

        return wav;
    }
}