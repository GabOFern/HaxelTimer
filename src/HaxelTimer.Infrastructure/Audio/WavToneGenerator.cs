namespace HaxelTimer.Infrastructure.Audio;

/// <summary>
/// Builds a short 16-bit mono PCM WAV (44.1 kHz) sine tone with amplitude 0.0–1.0.
/// </summary>
public static class WavToneGenerator
{
    public const int SampleRate = 44_100;
    private const short Channels = 1;
    private const short BitsPerSample = 16;

    public static byte[] CreateSineWav(int frequencyHz, int durationMs, double amplitude01)
    {
        if (frequencyHz < 1)
            throw new ArgumentOutOfRangeException(nameof(frequencyHz), frequencyHz, "Frequency must be >= 1 Hz.");
        if (durationMs < 1)
            throw new ArgumentOutOfRangeException(nameof(durationMs), durationMs, "Duration must be >= 1 ms.");

        var amplitude = Math.Clamp(amplitude01, 0.0, 1.0);
        var sampleCount = Math.Max(1, (int)((long)SampleRate * durationMs / 1000));
        var dataBytes = sampleCount * (BitsPerSample / 8) * Channels;
        var peak = (short)Math.Round(short.MaxValue * 0.9 * amplitude, MidpointRounding.AwayFromZero);

        var wav = new byte[44 + dataBytes];
        WriteHeader(wav, dataBytes);

        var angularStep = 2.0 * Math.PI * frequencyHz / SampleRate;
        for (var i = 0; i < sampleCount; i++)
        {
            var sample = (short)Math.Round(peak * Math.Sin(angularStep * i), MidpointRounding.AwayFromZero);
            var offset = 44 + (i * 2);
            wav[offset] = (byte)(sample & 0xFF);
            wav[offset + 1] = (byte)((sample >> 8) & 0xFF);
        }

        return wav;
    }

    /// <summary>
    /// Returns the maximum absolute PCM sample in the data chunk (for amplitude assertions).
    /// </summary>
    public static int MaxAbsoluteSample(ReadOnlySpan<byte> wav)
    {
        if (wav.Length < 46)
            return 0;

        var max = 0;
        for (var i = 44; i + 1 < wav.Length; i += 2)
        {
            var sample = (short)(wav[i] | (wav[i + 1] << 8));
            var abs = Math.Abs(sample);
            if (abs > max)
                max = abs;
        }

        return max;
    }

    private static void WriteHeader(byte[] wav, int dataBytes)
    {
        // RIFF chunk
        wav[0] = (byte)'R';
        wav[1] = (byte)'I';
        wav[2] = (byte)'F';
        wav[3] = (byte)'F';
        WriteInt32(wav, 4, 36 + dataBytes);
        wav[8] = (byte)'W';
        wav[9] = (byte)'A';
        wav[10] = (byte)'V';
        wav[11] = (byte)'E';

        // fmt chunk
        wav[12] = (byte)'f';
        wav[13] = (byte)'m';
        wav[14] = (byte)'t';
        wav[15] = (byte)' ';
        WriteInt32(wav, 16, 16); // PCM fmt size
        WriteInt16(wav, 20, 1); // PCM format
        WriteInt16(wav, 22, Channels);
        WriteInt32(wav, 24, SampleRate);
        var byteRate = SampleRate * Channels * (BitsPerSample / 8);
        WriteInt32(wav, 28, byteRate);
        WriteInt16(wav, 32, (short)(Channels * (BitsPerSample / 8)));
        WriteInt16(wav, 34, BitsPerSample);

        // data chunk
        wav[36] = (byte)'d';
        wav[37] = (byte)'a';
        wav[38] = (byte)'t';
        wav[39] = (byte)'a';
        WriteInt32(wav, 40, dataBytes);
    }

    private static void WriteInt16(byte[] buffer, int offset, short value)
    {
        buffer[offset] = (byte)(value & 0xFF);
        buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
    }

    private static void WriteInt32(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value & 0xFF);
        buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
        buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
        buffer[offset + 3] = (byte)((value >> 24) & 0xFF);
    }
}
