using System;
using System.Runtime.Serialization;

namespace CSharp7_2
{
    [Serializable]
    public class InCtorValidatesButDeserializationCtorDoesNot : ISerializable
    {
        public string Name { get; }

        public InCtorValidatesButDeserializationCtorDoesNot(string name) // Noncompliant
        {
            Name = name ?? string.Empty;
        }

        protected InCtorValidatesButDeserializationCtorDoesNot(SerializationInfo info, StreamingContext context)
        {
            Name = info.GetString("Name");
        }

        protected InCtorValidatesButDeserializationCtorDoesNot(SerializationInfo info, in StreamingContext context) // Noncompliant
        {
            Name = info.GetString("Name") ?? string.Empty;
        }

        public void GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class DeserializationCtorValidatesNextToInCtor : ISerializable
    {
        public string Name { get; }

        public DeserializationCtorValidatesNextToInCtor(string name)
        {
            Name = name ?? string.Empty;
        }

        protected DeserializationCtorValidatesNextToInCtor(SerializationInfo info, StreamingContext context)
        {
            Name = info.GetString("Name") ?? string.Empty;
        }

        protected DeserializationCtorValidatesNextToInCtor(SerializationInfo info, in StreamingContext context)
        {
            Name = info.GetString("Name") ?? string.Empty;
        }

        public void GetObjectData(SerializationInfo info, StreamingContext context) { }
    }
}

namespace CSharp9
{
    [Serializable]
    public record ClassWithoutConstructorIsSafe
    {
        public string Name { get; set; }
    }

    [Serializable]
    public record CtorParameterInIfStatement
    {
        public string Name { get; set; }

        public CtorParameterInIfStatement(string name) // Noncompliant
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    public record WithParameters(int X)
    {
        public string Name { get; set; }

        public WithParameters(string name) : this(name.Length) // Noncompliant
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    public record CtorParameterInCoalesceAssignmentExpression
    {
        public CtorParameterInCoalesceAssignmentExpression(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            name ??= string.Empty;
        }

        [Serializable]
        public record Nested
        {
            public Nested(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
            {
                name ??= string.Empty;
            }
        }
    }
}

namespace CSharp10
{
    [Serializable]
    public record struct RecordStructWithoutConstructorIsSafe
    {
        public RecordStructWithoutConstructorIsSafe() { }

        public string Name { get; set; } = "";
    }

    [Serializable]
    public record struct CtorParameterInIfStatement
    {
        public string Name { get; set; } = "";

        public CtorParameterInIfStatement(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        //     ^^^^^^^^^^^^^^^^^^^^^^^^^^
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    public record struct CtorParameterInIfStatementPositionalRecordStruct(string Property)
    {
        public string Name { get; set; } = "";

        public CtorParameterInIfStatementPositionalRecordStruct(string name, string property) : this(property) // Noncompliant
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    public record struct WithParameters(int X)
    {
        public string Name { get; set; } = "";

        public WithParameters(string name) : this(name.Length) // Noncompliant
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    public record struct CtorParameterInCoalesceAssignmentExpression
    {
        public CtorParameterInCoalesceAssignmentExpression(string name) // Noncompliant
        {
            name ??= string.Empty;
        }

        [Serializable]
        public record struct Nested
        {
            public Nested(string name) // Noncompliant
            {
                name ??= string.Empty;
            }
        }
    }

    [Serializable]
    public struct SomeStruct
    {
        public string Name { get; set; } = "";

        public SomeStruct(string name) // Noncompliant
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    public struct StructWithNestedClass
    {
        public StructWithNestedClass(string name) // Noncompliant
        {
            name ??= string.Empty;
        }

        [Serializable]
        public class Nested
        {
            public Nested(string name) // Noncompliant
            {
                name ??= string.Empty;
            }
        }

        public class NotSerializableNested
        {
            public NotSerializableNested(string name) // Compliant
            {
                name ??= string.Empty;
            }
        }
    }

    [Serializable]
    public class ClassWithNestedStruct
    {
        public ClassWithNestedStruct(string name) // Noncompliant
        {
            name ??= string.Empty;
        }

        public struct NotSerializableNested
        {
            public NotSerializableNested(string name) // Compliant
            {
                name ??= string.Empty;
            }
        }
    }
}

namespace CSharp13
{
    [Serializable]
    partial class Partial
    {
        partial string Name { get; set; }

        public Partial(string name) // Noncompliant
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    partial class Partial
    {
        partial string Name
        {
            get => "Name";
            set => Name = value;
        }
    }
}

[Serializable]
public class ClassWithDefaultConstructorWithConditionalsIsSafe
{
    public string Name { get; set; }

    public ClassWithDefaultConstructorWithConditionalsIsSafe()
    {
        Name ??= string.Empty;
    }
}

[Serializable]
public class CtorParameterInCoalesceAssignmentExpression
{
    public CtorParameterInCoalesceAssignmentExpression(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
    {
        name ??= string.Empty;
    }

    [Serializable]
    public class InNestedClass
    {
        public InNestedClass(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            name ??= string.Empty;
        }
    }
}

[Serializable]
public class CtorParameterInSwitchExpression
{
    public string Name { get; set; }

    public CtorParameterInSwitchExpression(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
    {
        Name = name switch
        {
            "1" => "one",
            _ => "else"
        };
    }

    public CtorParameterInSwitchExpression(int tmp)  // Compliant - no checks done on the parameter
    {
        Name = DateTime.Now.Kind switch
        {
            DateTimeKind.Unspecified => tmp.ToString(),
            _ => "else"
        };
    }
}

[Serializable]
public class CtorParameterInSwitchExpressionArm
{
    public string Name { get; set; }

    public CtorParameterInSwitchExpressionArm(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
    {
        Name = "" switch
        {
            { } s when s == name => "one",
            _ => "else"
        };
    }
}


[Serializable]
public class DifferentConditionsInCtor : IDeserializationCallback
{
    internal string Name { get; private set; }

    public DifferentConditionsInCtor(string name) // Noncompliant
    {
        Name = name ?? string.Empty;
    }

    public void UnrelatedMethod(object sender) { Name ??= string.Empty; } // Name != OnDeserialization

    public void OnDeserialization() => Name ??= string.Empty; // Wrong number of parameters

    public void OnDeserialization(string a, string b) => Name ??= string.Empty; // wrong number of parameters

    public void OnDeserialization(object sender) { }
}

[Serializable]
public partial class PartialConstructor
{
    internal string Name { get; private set; }
    public partial PartialConstructor(string name);
}

[Serializable]
public partial class PartialDeserializationCtor : ISerializable
{
    protected partial PartialDeserializationCtor(SerializationInfo info, StreamingContext context);
    protected partial PartialDeserializationCtor(SerializationInfo info, StreamingContext context) { }
    public void GetObjectData(SerializationInfo info, StreamingContext context) { }
}

[Serializable]
public partial class PartialDeserializationCtorValidates : ISerializable
{
    internal string Name { get; private set; }

    public PartialDeserializationCtorValidates(string name)
    {
        Name = name ?? string.Empty;
    }

    protected partial PartialDeserializationCtorValidates(SerializationInfo info, StreamingContext context);

    protected partial PartialDeserializationCtorValidates(SerializationInfo info, StreamingContext context)
    {
        Name = info.GetString("Name") ?? string.Empty;
    }

    public void GetObjectData(SerializationInfo info, StreamingContext context) { }
}

[Serializable]
public partial class PartialDeserializationCtorDoesNotValidate : ISerializable
{
    internal string Name { get; private set; }

    public PartialDeserializationCtorDoesNotValidate(string name) // Noncompliant
    {
        Name = name ?? string.Empty;
    }

    protected partial PartialDeserializationCtorDoesNotValidate(SerializationInfo info, StreamingContext context);

    protected partial PartialDeserializationCtorDoesNotValidate(SerializationInfo info, StreamingContext context)
    {
        Name = info.GetString("Name");
    }

    public void GetObjectData(SerializationInfo info, StreamingContext context) { }
}

namespace CSharp15
{
    [Serializable]
    public union SerializableUnion(int, string)
    {
        public SerializableUnion(bool flag, int other) : this(other)     // Noncompliant NET-4930
        {
            if (flag)
            {
                Value = 1;
            }
        }
    }

    [Serializable]
    public union CompliantUnion(int, string)       // Compliant
    {
        public CompliantUnion(bool flag, int other) : this(other)
        {
            _ = flag;
        }
    }

    [Serializable]
    public union UnionWithNestedClass(int, string)
    {
        public UnionWithNestedClass(bool flag, int other) : this(other)     // Noncompliant
        {
            if (flag)
            {
                Value = 1;
            }
        }

        [Serializable]
        public class Nested
        {
            public Nested(string name) // Noncompliant
            {
                name ??= string.Empty;
            }
        }

        public class NotSerializableNested
        {
            public NotSerializableNested(string name) // Compliant
            {
                name ??= string.Empty;
            }
        }
    }

    [Serializable]
    public class ClassWithNestedUnion
    {
        public ClassWithNestedUnion(string name) // Noncompliant
        {
            name ??= string.Empty;
        }

        public union NotSerializableNested(int, string)
        {
            public NotSerializableNested(bool flag, int other) : this(other) // Compliant
            {
                if (flag)
                {
                    Value = 1;
                }
            }
        }
    }
}
