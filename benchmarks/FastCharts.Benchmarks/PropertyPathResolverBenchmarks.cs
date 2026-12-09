using BenchmarkDotNet.Attributes;

using FastCharts.Core.DataBinding;

namespace FastCharts.Benchmarks
{
    /// <summary>
    /// Data-binding hot path: resolving X/Y property paths per item per refresh.
    /// Compares the compiled-delegate cache (v1.1 default) against raw reflection.
    /// </summary>
    [MemoryDiagnoser]
    public class PropertyPathResolverBenchmarks
    {

        private readonly ResolverSample _item = new ResolverSample { Value = 42, Nested = new ResolverSample { Value = 7 } };

        [Benchmark(Baseline = true, Description = "Reflection resolver, simple path x1000")]
        public object? ReflectionSimple()
        {
            object? last = null;
            for (var i = 0; i < 1000; i++)
            {
                last = ReflectionPropertyPathResolver.Instance.GetValue(_item, "Value");
            }

            return last;
        }

        [Benchmark(Description = "Cached resolver, simple path x1000")]
        public object? CachedSimple()
        {
            object? last = null;
            for (var i = 0; i < 1000; i++)
            {
                last = CachedPropertyPathResolver.Instance.GetValue(_item, "Value");
            }

            return last;
        }

        [Benchmark(Description = "Reflection resolver, nested path x1000")]
        public object? ReflectionNested()
        {
            object? last = null;
            for (var i = 0; i < 1000; i++)
            {
                last = ReflectionPropertyPathResolver.Instance.GetValue(_item, "Nested.Value");
            }

            return last;
        }

        [Benchmark(Description = "Cached resolver, nested path x1000")]
        public object? CachedNested()
        {
            object? last = null;
            for (var i = 0; i < 1000; i++)
            {
                last = CachedPropertyPathResolver.Instance.GetValue(_item, "Nested.Value");
            }

            return last;
        }
    }
}
