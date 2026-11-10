namespace CSharpV.Models.Test;

using System;
using System.Collections.Immutable;
using NUnit.Framework;

[TestFixture]
internal class SequenceHashTest
{
    [Test]
    public void TestCombineDefault()
    {
        ImmutableArray<int> DefaultArray = default;

        Assert.That(() => SequenceHash.Combine(DefaultArray),
                    Throws.ArgumentException.With.Message.StartsWith("The collection is the default value.")
                                            .And.Property(nameof(ArgumentException.ParamName)).EqualTo("items"));
    }

    [Test]
    public void TestCombineEmpty()
        => Assert.That(SequenceHash.Combine(ImmutableArray<int>.Empty), Is.Zero);

    [Test]
    public void TestCombineSameItems()
    {
        ImmutableArray<int> First = [1, 2, 3];
        ImmutableArray<int> Second = [1, 2, 3];

        Assert.That(SequenceHash.Combine(First), Is.EqualTo(SequenceHash.Combine(Second)));
    }

    [Test]
    public void TestCombineOrder()
        => Assert.That(SequenceHash.Combine<int>([1, 2, 3]), Is.Not.EqualTo(SequenceHash.Combine<int>([3, 2, 1])));
}
