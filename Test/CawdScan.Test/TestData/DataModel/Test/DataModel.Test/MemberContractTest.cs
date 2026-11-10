namespace CSharpV.Models.Test;

using System;
using System.Collections.Immutable;
using System.Text.Json;
using NUnit.Framework;

[TestFixture]
internal class MemberContractTest
{
    [Test]
    public void TestMembers()
    {
        Precondition Precondition = Sample.CreatePrecondition();
        Postcondition Postcondition = Sample.CreatePostcondition();
        FullTypeName Exception = Sample.CreateFullTypeName();
        MemberContract Instance = new([Precondition], [Postcondition], [Exception], NoThrow: false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Preconditions, Has.Length.EqualTo(1));
        Assert.That(Instance.Preconditions[0], Is.SameAs(Precondition));
        Assert.That(Instance.Postconditions, Has.Length.EqualTo(1));
        Assert.That(Instance.Postconditions[0], Is.SameAs(Postcondition));
        Assert.That(Instance.Exceptions, Has.Length.EqualTo(1));
        Assert.That(Instance.Exceptions[0], Is.SameAs(Exception));
        Assert.That(Instance.NoThrow, Is.False);
    }

    [Test]
    public void TestNoValidation()
    {
        MemberContract Instance = new([], [], [Sample.CreateFullTypeName()], NoThrow: true);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.NoThrow, Is.True);
        Assert.That(Instance.Exceptions, Has.Length.EqualTo(1));
    }

    [Test]
    public void TestDuplicates()
    {
        Precondition Precondition = Sample.CreatePrecondition();
        Postcondition Postcondition = Sample.CreatePostcondition();
        FullTypeName Exception = Sample.CreateFullTypeName();
        MemberContract Instance = new([Precondition, Precondition], [Postcondition, Postcondition], [Exception, Exception], NoThrow: false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Preconditions, Has.Length.EqualTo(2));
        Assert.That(Instance.Postconditions, Has.Length.EqualTo(2));
        Assert.That(Instance.Exceptions, Has.Length.EqualTo(2));
    }

    [Test]
    public void TestDefaultCollections()
    {
        MemberContract Instance = new(Preconditions: default, Postconditions: default, Exceptions: default, NoThrow: false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Preconditions.IsDefault, Is.False);
        Assert.That(Instance.Preconditions, Is.Empty);
        Assert.That(Instance.Postconditions.IsDefault, Is.False);
        Assert.That(Instance.Postconditions, Is.Empty);
        Assert.That(Instance.Exceptions.IsDefault, Is.False);
        Assert.That(Instance.Exceptions, Is.Empty);
    }

    [Test]
    public void TestDefaultPreconditionsInCopy()
    {
        MemberContract Copy = Sample.CreateMemberContract() with { Preconditions = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Preconditions.IsDefault, Is.False);
        Assert.That(Copy.Preconditions, Is.Empty);
    }

    [Test]
    public void TestDefaultPostconditionsInCopy()
    {
        MemberContract Copy = Sample.CreateMemberContract() with { Postconditions = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Postconditions.IsDefault, Is.False);
        Assert.That(Copy.Postconditions, Is.Empty);
    }

    [Test]
    public void TestDefaultExceptionsInCopy()
    {
        MemberContract Copy = Sample.CreateMemberContract() with { Exceptions = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Exceptions.IsDefault, Is.False);
        Assert.That(Copy.Exceptions, Is.Empty);
    }

    [Test]
    public void TestCollectionsInCopy()
    {
        Precondition Precondition = Sample.CreatePrecondition("text.Length > 0");
        Postcondition Postcondition = Sample.CreatePostcondition("result < 10");
        FullTypeName Exception = Sample.CreateFullTypeName("FormatException");
        MemberContract Copy = Sample.CreateMemberContract() with { Preconditions = [Precondition], Postconditions = [Postcondition], Exceptions = [Exception] };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Preconditions, Has.Length.EqualTo(1));
        Assert.That(Copy.Preconditions[0], Is.SameAs(Precondition));
        Assert.That(Copy.Postconditions, Has.Length.EqualTo(1));
        Assert.That(Copy.Postconditions[0], Is.SameAs(Postcondition));
        Assert.That(Copy.Exceptions, Has.Length.EqualTo(1));
        Assert.That(Copy.Exceptions[0], Is.SameAs(Exception));
    }

    [Test]
    public void TestEqual()
    {
        MemberContract First = Sample.CreateMemberContract();
        MemberContract Second = Sample.CreateMemberContract();

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestHashCode()
    {
        MemberContract First = Sample.CreateMemberContract();
        MemberContract Second = Sample.CreateMemberContract();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentPreconditions()
    {
        MemberContract Instance = Sample.CreateMemberContract() with { Preconditions = [Sample.CreatePrecondition("value is not null")] };
        MemberContract Other = Instance with { Preconditions = [Sample.CreatePrecondition("value.Length > 0")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentPostconditions()
    {
        MemberContract Instance = Sample.CreateMemberContract() with { Postconditions = [Sample.CreatePostcondition("result >= 0")] };
        MemberContract Other = Instance with { Postconditions = [Sample.CreatePostcondition("result > 0")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentExceptions()
    {
        MemberContract Instance = Sample.CreateMemberContract() with { Exceptions = [Sample.CreateFullTypeName("ArgumentException")] };
        MemberContract Other = Instance with { Exceptions = [Sample.CreateFullTypeName("FormatException")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestNotEqualNoThrow()
    {
        MemberContract Instance = Sample.CreateMemberContract();
        MemberContract OtherNoThrow = Instance with { NoThrow = true };

        Assert.That(Instance, Is.Not.EqualTo(OtherNoThrow));
    }

    [Test]
    public void TestNotEqualPreconditions()
    {
        Precondition First = Sample.CreatePrecondition("first is not null");
        Precondition Second = Sample.CreatePrecondition("second is not null");
        MemberContract Instance = CreateWithPreconditions([First, Second]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPreconditions([First, First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPreconditions([Second, First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPreconditions([First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPreconditions([])));
    }

    [Test]
    public void TestNotEqualPostconditions()
    {
        Postcondition First = Sample.CreatePostcondition("result >= 0");
        Postcondition Second = Sample.CreatePostcondition("result < 10");
        MemberContract Instance = CreateWithPostconditions([First, Second]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPostconditions([First, First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPostconditions([Second, First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPostconditions([First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithPostconditions([])));
    }

    [Test]
    public void TestNotEqualExceptions()
    {
        FullTypeName First = Sample.CreateFullTypeName("ArgumentException");
        FullTypeName Second = Sample.CreateFullTypeName("FormatException");
        MemberContract Instance = CreateWithExceptions([First, Second]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(CreateWithExceptions([First, First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithExceptions([Second, First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithExceptions([First])));
        Assert.That(Instance, Is.Not.EqualTo(CreateWithExceptions([])));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        MemberContract Instance = Sample.CreateMemberContract();
        object OtherType = Sample.CreateMethodContract();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<MemberContract>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        MemberContract Instance = Sample.CreateMemberContract();
        MemberContract Copy = Instance with { NoThrow = true };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.NoThrow, Is.True);
        Assert.That(Copy.Preconditions, Is.EqualTo(Instance.Preconditions));
        Assert.That(Copy.Postconditions, Is.EqualTo(Instance.Postconditions));
        Assert.That(Copy.Exceptions, Is.EqualTo(Instance.Exceptions));
        Assert.That(Instance.NoThrow, Is.False);
    }

    [Test]
    public void TestDeserialize()
    {
        const string EmptyObject = "{}";
        const string Json = $$"""
            {
                "Preconditions": [{{EmptyObject}}],
                "Postconditions": [{{EmptyObject}}, {{EmptyObject}}],
                "Exceptions": [{{EmptyObject}}, {{EmptyObject}}, {{EmptyObject}}],
                "NoThrow": true
            }
            """;

        MemberContract Instance = Sample.Deserialize<MemberContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Preconditions, Has.Length.EqualTo(1));
        Assert.That(Instance.Postconditions, Has.Length.EqualTo(2));
        Assert.That(Instance.Exceptions, Has.Length.EqualTo(3));
        Assert.That(Instance.NoThrow, Is.True);
    }

    [Test]
    public void TestDeserializeMissing()
    {
        MemberContract Instance = Sample.Deserialize<MemberContract>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Preconditions.IsDefault, Is.False);
        Assert.That(Instance.Preconditions, Is.Empty);
        Assert.That(Instance.Postconditions.IsDefault, Is.False);
        Assert.That(Instance.Postconditions, Is.Empty);
        Assert.That(Instance.Exceptions.IsDefault, Is.False);
        Assert.That(Instance.Exceptions, Is.Empty);
        Assert.That(Instance.NoThrow, Is.False);
    }

    [Test]
    public void TestDeserializeNullCollection()
    {
        const string Null = "null";
        const string NullPreconditions = $$"""{"Preconditions":{{Null}}}""";
        const string NullPostconditions = $$"""{"Postconditions":{{Null}}}""";
        const string NullExceptions = $$"""{"Exceptions":{{Null}}}""";

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => Sample.Deserialize<MemberContract>(NullPreconditions), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.Deserialize<MemberContract>(NullPostconditions), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.Deserialize<MemberContract>(NullExceptions), Throws.TypeOf<JsonException>());
    }

    [Test]
    public void TestEmpty()
    {
        MemberContract Instance = MemberContract.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Preconditions.IsDefault, Is.False);
        Assert.That(Instance.Preconditions, Is.Empty);
        Assert.That(Instance.Postconditions.IsDefault, Is.False);
        Assert.That(Instance.Postconditions, Is.Empty);
        Assert.That(Instance.Exceptions.IsDefault, Is.False);
        Assert.That(Instance.Exceptions, Is.Empty);
        Assert.That(Instance.NoThrow, Is.False);
        Assert.That(MemberContract.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        MemberContract Instance = Sample.Deserialize<MemberContract>("{}");

        Assert.That(MemberContract.Empty, Is.EqualTo(Instance));
    }

    private static MemberContract CreateWithPreconditions(ImmutableArray<Precondition> preconditions)
        => new(preconditions, [], [], NoThrow: false);

    private static MemberContract CreateWithPostconditions(ImmutableArray<Postcondition> postconditions)
        => new([], postconditions, [], NoThrow: false);

    private static MemberContract CreateWithExceptions(ImmutableArray<FullTypeName> exceptions)
        => new([], [], exceptions, NoThrow: false);
}
