namespace CodeToClarity.Caching;

using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Caching.Hybrid;

public sealed class CodeToClarityJsonCacheSerializer<T>(JsonTypeInfo<T> jsonTypeInfo)
    : IHybridCacheSerializer<T>
{
    public void Serialize(T value, IBufferWriter<byte> target)
    {
        using var writer = new Utf8JsonWriter(target);
        JsonSerializer.Serialize(writer, value, jsonTypeInfo);
    }

    public T Deserialize(ReadOnlySequence<byte> source)
    {
        var reader = new Utf8JsonReader(source);
        var result = JsonSerializer.Deserialize(ref reader, jsonTypeInfo);
        return result ?? throw new InvalidOperationException(
            $"Failed to deserialize cached payload for {typeof(T).Name}.");
    }
}
