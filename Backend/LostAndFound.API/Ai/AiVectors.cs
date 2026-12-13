using System.Runtime.InteropServices;

namespace LostAndFound.Api.Ai;

/// <summary>Vectors are stored as raw 32-bit floats: 3 KB per image, 4 KB per text.</summary>
public static class AiVectors
{
    public const int ImageDimensions = 768;
    public const int TextDimensions = 1024;

    public static byte[] ToBytes(float[] vector) => MemoryMarshal.AsBytes(vector.AsSpan()).ToArray();

    public static float[] FromBytes(byte[] bytes) => MemoryMarshal.Cast<byte, float>(bytes).ToArray();

    /// <summary>Cosine similarity of two normalized vectors.</summary>
    public static double Similarity(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            sum += a[i] * b[i];
        }

        return sum;
    }

    /// <summary>True when the vector has the expected length and only finite numbers.</summary>
    public static bool IsValid(float[]? vector, int dimensions) =>
        vector is not null && vector.Length == dimensions && Array.TrueForAll(vector, float.IsFinite);
}
