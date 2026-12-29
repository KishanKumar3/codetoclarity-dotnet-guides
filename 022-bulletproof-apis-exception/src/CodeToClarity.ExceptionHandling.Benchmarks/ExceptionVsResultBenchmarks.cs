using BenchmarkDotNet.Attributes;
using CodeToClarity.ExceptionHandling.Api.Common;
using CodeToClarity.ExceptionHandling.Api.Exceptions;
using CodeToClarity.ExceptionHandling.Api.Models;

namespace CodeToClarity.ExceptionHandling.Benchmarks;

[MemoryDiagnoser]
public class ExceptionVsResultBenchmarks
{
    private static readonly ProductDto SampleProduct = new(1, "CodeToClarity Mechanical Keyboard", 149.00m);

    [Benchmark(Baseline = true)]
    public int ResultPattern_Found()
    {
        var result = FindProductWithResult(found: true);
        return result.IsSuccess ? 200 : 404;
    }

    [Benchmark]
    public int ResultPattern_ExpectedMiss()
    {
        var result = FindProductWithResult(found: false);
        return result.IsSuccess ? 200 : 404;
    }

    [Benchmark]
    public int ThrowException_ExpectedMiss()
    {
        try
        {
            _ = FindProductOrThrow(found: false);
            return 200;
        }
        catch (ResourceNotFoundException)
        {
            return 404;
        }
    }

    private static Result<ProductDto> FindProductWithResult(bool found) =>
        found
            ? Result<ProductDto>.Success(SampleProduct)
            : Result<ProductDto>.Failure("Product 999 was not found.");

    private static ProductDto FindProductOrThrow(bool found) =>
        found
            ? SampleProduct
            : throw new ResourceNotFoundException("Product", 999);
}
