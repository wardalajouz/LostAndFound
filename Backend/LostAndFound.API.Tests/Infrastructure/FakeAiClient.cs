using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using LostAndFound.Api.Ai;
using SkiaSharp;

namespace LostAndFound.Api.Tests.Infrastructure;

/// <summary>
/// Stands in for the AI service. Vectors are deterministic: an image's depends on its average colour,
/// a text's on its words (with a few Arabic words mapped to English), so tests can predict matches.
/// Every call is recorded.
/// </summary>
public sealed class FakeAiClient : IAiClient
{
    private static readonly Dictionary<string, string> Synonyms = new()
    {
        ["محفظة"] = "wallet", ["مفاتيح"] = "keys", ["شنطة"] = "bag", ["بنية"] = "brown", ["جلد"] = "leather"
    };

    public bool IsConfigured { get; set; } = true;

    /// <summary>False makes every call throw <see cref="AiUnavailableException"/>, like a stopped Colab notebook.</summary>
    public bool Available { get; set; } = true;

    public TimeSpan Delay { get; set; } = TimeSpan.Zero;

    public bool RejectImages { get; set; }

    public AiDescription? Description { get; set; } = new("Accessories", "brown", null, "A brown leather wallet.");

    /// <summary>Scores each candidate; candidates scoring at least <see cref="MatchThreshold"/> are returned. Default: text similarity.</summary>
    public Func<AiReport, AiReport, double> Score { get; set; } =
        (query, candidate) => AiVectors.Similarity(query.TextVector, candidate.TextVector);

    public double MatchThreshold { get; set; } = 0.5;

    /// <summary>Runs inside <see cref="EmbedTextAsync"/>, for tests that change data while indexing runs.</summary>
    public Func<Task>? DuringEmbedText { get; set; }

    public ConcurrentQueue<byte[]> ImagesEmbedded { get; } = new();

    public ConcurrentQueue<string> TextsEmbedded { get; } = new();

    public ConcurrentQueue<byte[]> ImagesDescribed { get; } = new();

    public ConcurrentQueue<(AiReport Query, IReadOnlyList<AiReport> Candidates, int TopK)> MatchCalls { get; } = new();

    public async Task<float[]> EmbedImageAsync(byte[] image, CancellationToken cancellationToken)
    {
        await CallAsync(cancellationToken);
        if (RejectImages)
        {
            throw new AiRejectedException("Invalid image file");
        }

        ImagesEmbedded.Enqueue(image);
        return ImageVector(image);
    }

    public async Task<float[]> EmbedTextAsync(string text, CancellationToken cancellationToken)
    {
        await CallAsync(cancellationToken);
        TextsEmbedded.Enqueue(text);
        if (DuringEmbedText is { } action)
        {
            await action();
        }

        return TextVector(text);
    }

    public async Task<AiDescription?> DescribeAsync(byte[] image, CancellationToken cancellationToken)
    {
        await CallAsync(cancellationToken);
        if (RejectImages)
        {
            throw new AiRejectedException("Invalid image file");
        }

        ImagesDescribed.Enqueue(image);
        return Description;
    }

    public async Task<IReadOnlyList<AiMatch>> MatchAsync(
        AiReport query, IReadOnlyList<AiReport> candidates, int topK, CancellationToken cancellationToken)
    {
        await CallAsync(cancellationToken);
        MatchCalls.Enqueue((query, candidates, topK));
        return candidates
            .Select(candidate => new AiMatch(candidate.Id, Score(query, candidate)))
            .Where(match => match.Score >= MatchThreshold)
            .OrderByDescending(match => match.Score)
            .Take(topK)
            .ToList();
    }

    public static float[] TextVector(string text)
    {
        var words = new string(text.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => Synonyms.GetValueOrDefault(word, word))
            .Where(word => word.Length > 2)
            .ToList();

        var sum = new float[AiVectors.TextDimensions];
        foreach (string word in words.Count == 0 ? ["empty"] : words)
        {
            float[] unit = Unit("word-" + word, AiVectors.TextDimensions);
            for (int i = 0; i < sum.Length; i++)
            {
                sum[i] += unit[i];
            }
        }

        return Normalize(sum);
    }

    public static float[] ImageVector(byte[] image)
    {
        using SKBitmap bitmap = TestImages.Decode(image);
        SKColor centre = bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
        return Unit($"colour-{centre.Red / 64}-{centre.Green / 64}-{centre.Blue / 64}", AiVectors.ImageDimensions);
    }

    private async Task CallAsync(CancellationToken cancellationToken)
    {
        if (Delay > TimeSpan.Zero)
        {
            await Task.Delay(Delay, cancellationToken);
        }

        if (!Available)
        {
            throw new AiUnavailableException("The fake AI service is switched off.");
        }
    }

    private static float[] Unit(string seed, int dimensions)
    {
        var random = new Random(BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(seed)), 0));
        var vector = new float[dimensions];
        for (int i = 0; i < dimensions; i++)
        {
            vector[i] = (float)(random.NextDouble() * 2 - 1);
        }

        return Normalize(vector);
    }

    private static float[] Normalize(float[] vector)
    {
        double length = Math.Sqrt(vector.Sum(x => (double)x * x));
        return vector.Select(x => (float)(x / length)).ToArray();
    }
}
