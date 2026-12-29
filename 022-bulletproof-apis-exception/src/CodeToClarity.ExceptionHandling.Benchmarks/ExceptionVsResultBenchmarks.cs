using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using CodeToClarity.ExceptionHandling.Api.Common;
using CodeToClarity.ExceptionHandling.Api.Exceptions;
using CodeToClarity.ExceptionHandling.Api.Models;

namespace CodeToClarity.ExceptionHandling.Benchmarks;

[MemoryDiagnoser]
public class ExceptionVsResultBenchmarks
{
    private Dictionary<int, ProductDto> _products = null!;
    private int _existingId;
    private int _missingId;

    [GlobalSetup]
    public void Setup()
    {
        _products = new Dictionary<int, ProductDto>
        {
            [1] = new ProductDto(1, "CodeToClarity Mechanical Keyboard", 149.00m),
            [2] = new ProductDto(2, ".NET 10 Architecture Handbook", 49.00m)
        };
        _existingId = 1;
        _missingId = 999;
    }

    [Benchmark(Baseline = true)]
    public int ResultPattern_Found()
    {
        var result = FindProductWithResult(_existingId);
        return result.IsSuccess ? 200 : 404;
    }

    [Benchmark]
    public int ResultPattern_ExpectedMiss()
    {
        var result = FindProductWithResult(_missingId);
        return result.IsSuccess ? 200 : 404;
    }

    [Benchmark]
    public int ThrowException_ExpectedMiss()
    {
        try
        {
            _ = FindProductOrThrow(_missingId);
            return 200;
        }
        catch (ResourceNotFoundException)
        {
            return 404;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private Result<ProductDto> FindProductWithResult(int id) =>
        _products.TryGetValue(id, out var product)
            ? Result<ProductDto>.Success(product)
            : Result<ProductDto>.Failure("Product 999 was not found.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ProductDto FindProductOrThrow(int id) =>
        _products.TryGetValue(id, out var product)
            ? product
            : throw new ResourceNotFoundException("Product", id);
}
