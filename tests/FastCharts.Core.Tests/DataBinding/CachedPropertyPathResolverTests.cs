using FastCharts.Core.DataBinding;
using Xunit;

namespace FastCharts.Core.Tests.DataBinding
{
    /// <summary>
    /// Tests for the compiled-delegate property path resolver
    /// </summary>
    public class CachedPropertyPathResolverTests
    {
        [Fact]
        public void GetValueSimplePathReturnsValue()
        {
            var resolver = CachedPropertyPathResolver.Instance;
            var node = new ResolverNode { Name = "abc" };

            Assert.Equal("abc", resolver.GetValue(node, "Name"));
        }

        [Fact]
        public void GetValueNestedPathReturnsValue()
        {
            var resolver = CachedPropertyPathResolver.Instance;
            var node = new ResolverNode { Child = new ResolverLeaf { Value = 3.5 } };

            Assert.Equal(3.5, resolver.GetValue(node, "Child.Value"));
        }

        [Fact]
        public void GetValueNullIntermediateReturnsNull()
        {
            var resolver = CachedPropertyPathResolver.Instance;
            var node = new ResolverNode { Child = null };

            Assert.Null(resolver.GetValue(node, "Child.Value"));
        }

        [Fact]
        public void GetValueUnknownPathReturnsNull()
        {
            var resolver = CachedPropertyPathResolver.Instance;

            Assert.Null(resolver.GetValue(new ResolverNode(), "DoesNotExist"));
            Assert.Null(resolver.GetValue(new ResolverNode(), "Name.Missing.Deep"));
        }

        [Fact]
        public void GetValueNullSourceOrPathReturnsNull()
        {
            var resolver = CachedPropertyPathResolver.Instance;

            Assert.Null(resolver.GetValue(null, "Name"));
            Assert.Null(resolver.GetValue(new ResolverNode(), null));
            Assert.Null(resolver.GetValue(new ResolverNode(), string.Empty));
        }

        [Fact]
        public void GetValueRepeatedCallsUseCachedDelegate()
        {
            var resolver = CachedPropertyPathResolver.Instance;
            var node = new ResolverNode { Child = new ResolverLeaf { Value = 1 } };

            for (var i = 0; i < 1000; i++)
            {
                Assert.Equal(1.0, resolver.GetValue(node, "Child.Value"));
            }
        }

        [Fact]
        public void GetValueDerivedInstancesResolveBaseProperties()
        {
            var resolver = CachedPropertyPathResolver.Instance;
            var derived = new ResolverDerivedNode { Name = "derived", Child = new ResolverLeaf { Value = 7 } };

            Assert.Equal("derived", resolver.GetValue(derived, "Name"));
            Assert.Equal(7.0, resolver.GetValue(derived, "Child.Value"));
            Assert.Equal(0, resolver.GetValue(derived, "Extra"));
        }

        [Fact]
        public void IsValidPathAndPropertyTypeDelegateToReflection()
        {
            var resolver = CachedPropertyPathResolver.Instance;

            Assert.True(resolver.IsValidPath(typeof(ResolverNode), "Child.Value"));
            Assert.False(resolver.IsValidPath(typeof(ResolverNode), "Nope"));
            Assert.Equal(typeof(double), resolver.GetPropertyType(typeof(ResolverNode), "Child.Value"));
        }

        [Fact]
        public void SetValueWritesProperty()
        {
            var resolver = CachedPropertyPathResolver.Instance;
            var node = new ResolverNode { Child = new ResolverLeaf() };

            resolver.SetValue(node, "Child.Value", 12.0);

            Assert.Equal(12.0, node.Child!.Value);
        }
    }
}
