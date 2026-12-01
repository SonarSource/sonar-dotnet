using System;
using System.Runtime.Serialization;

namespace Tests.Diagnostics
{
    [Serializable]
    public class ClassWithoutConstructorIsSafe
    {
        public string Name { get; set; }
    }

    [Serializable]
    public class ClassWithDefaultConstructorIsSafe
    {
        public string Name { get; set; }

        public ClassWithDefaultConstructorIsSafe()
        {
            Name = string.Empty;
        }
    }

    [Serializable]
    public class CtorParameterIsNotInConditional
    {
        public string Name { get; set; }

        public CtorParameterIsNotInConditional(string name)
        {
            Name = name;
        }
    }

    [Serializable]
    public class CtorParameterInIfStatement
    {
        public string Name { get; set; }

        public CtorParameterInIfStatement(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
//             ^^^^^^^^^^^^^^^^^^^^^^^^^^
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    public class CtorParameterInTernaryOperator
    {
        public string Name { get; set; }

        public CtorParameterInTernaryOperator(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            Name = string.IsNullOrEmpty(name) ? "default" : name;
        }
    }

    [Serializable]
    public class CtorParameterInCoalesceExpression
    {
        public string Name { get; set; }

        public CtorParameterInCoalesceExpression(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            Name = name ?? string.Empty;
        }
    }

    [Serializable]
    public class CtorParameterInSwitchStatement
    {
        public string Name { get; private set; }

        public CtorParameterInSwitchStatement(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            switch (name)
            {
                case "1":
                case "2":
                case "3":
                    throw new NotSupportedException();
            }
        }

        public CtorParameterInSwitchStatement(int tmp) // Compliant - no checks done on the parameter
        {
            switch (DateTime.Now.Kind)
            {
                case DateTimeKind.Unspecified:
                case DateTimeKind.Utc:
                case DateTimeKind.Local:
                    Name = tmp.ToString();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }

    [Serializable]
    public class MultipleConstructorsOneUnsafe
    {
        public string Name { get; set; }

        public MultipleConstructorsOneUnsafe()
        {
        }

        public MultipleConstructorsOneUnsafe(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            Name = name ?? string.Empty;
        }

        public MultipleConstructorsOneUnsafe(string firstName, string lastName)
        {
            Name = $"{firstName} {lastName}";
        }
    }

    [Serializable]
    public class MultipleConstructorsMoreUnsafe
    {
        public string Name { get; set; }

        public MultipleConstructorsMoreUnsafe()
        {
        }

        public MultipleConstructorsMoreUnsafe(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            Name = name ?? string.Empty;
        }

        public MultipleConstructorsMoreUnsafe(string firstName, string lastName) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            Name = firstName ?? lastName;
        }
    }

    [Serializable]
    public class ParameterPartOfNestedConditional
    {
        public string Name { get; set; }

        public ParameterPartOfNestedConditional(string name) // Noncompliant {{Validate data in this deserialization constructor.}}
        {
            if (true)
            {
                Name = string.IsNullOrEmpty(name) ? "default" : name;
            }
        }
    }

    [Serializable]
    public class NoConditionals : ISerializable
    {
        protected NoConditionals(SerializationInfo info, StreamingContext context)
        {
        }

        void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class MissingDeserializationCtor : ISerializable
    {
        void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class CtorWithConditionsAndMissingDeserializationCtor : ISerializable
    {
        private string name;

        public CtorWithConditionsAndMissingDeserializationCtor(string name) // Noncompliant
        {
            this.name = name ?? string.Empty;
        }

        void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class MultipleConstructorsNoConditionals : ISerializable
    {
        public MultipleConstructorsNoConditionals()
        {
        }

        public MultipleConstructorsNoConditionals(bool condition, string name)
        {
        }

        protected MultipleConstructorsNoConditionals(SerializationInfo info, StreamingContext context)
        {
        }

        void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class WithConditionsISerializable : ISerializable
    {
        public string Url { get; }

        public WithConditionsISerializable(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                Url = url;
            }
        }

        protected WithConditionsISerializable(SerializationInfo info, StreamingContext context)
        {
            foreach (var item in info)
            {
                if (item.Name == "Url")
                {
                    Url = (string) item.Value;
                }
            }
        }

        void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class WithDifferentConditionsISerializable : ISerializable
    {
        public string FirstName { get; }

        public string LastName { get; }

        public WithDifferentConditionsISerializable(string firstName, string lastName) // Compliant - FN: ctor has conditions on different args/fields/properties than deserialization constructor
        {
            FirstName = firstName ?? "";
            LastName = lastName;
        }

        protected WithDifferentConditionsISerializable(SerializationInfo info, StreamingContext context)
        {
            FirstName = info.GetString("FirstName");
            LastName = info.GetString("LastName") ?? string.Empty;
        }

        void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class WithoutConditionsInDeserializationCtor : ISerializable
    {
        public string Url { get; }

        public WithoutConditionsInDeserializationCtor(string url) // Noncompliant
        {
            if (string.IsNullOrEmpty(url))
            {
                Url = url;
            }
        }

        protected WithoutConditionsInDeserializationCtor(SerializationInfo info, StreamingContext context)
        {
            Url = info.GetString("Url");
        }

        void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class NoConstructor : IDeserializationCallback
    {
        public void OnDeserialization(object sender)
        {
        }
    }

    [Serializable]
    public class WithoutConditionsInCtor : IDeserializationCallback
    {
        private string Name { get; }

        public WithoutConditionsInCtor(string name)
        {
            Name = name;
        }

        public void OnDeserialization(object sender)
        {
        }
    }

    [Serializable]
    public class WithConditionsInBothCtorAndOnDeserialization : IDeserializationCallback
    {
        public string Name { get; private set; }

        public WithConditionsInBothCtorAndOnDeserialization(string name)
        {
            Name = name ?? string.Empty;
        }

        public void OnDeserialization(object sender)
        {
            if (sender != null)
            {
                Name = sender.ToString();
            }
        }
    }

    [Serializable]
    public class WithDifferentConditionsInBothCtorAndOnDeserialization : IDeserializationCallback
    {
        public string FirstName { get; private set; }

        public string LastName { get; private set; }

        public WithDifferentConditionsInBothCtorAndOnDeserialization(string firstName, string lastName) // Compliant - FN: ctor has conditional on different argument/property/field than OnDeserialization.
        {
            FirstName = firstName ?? string.Empty;
            lastName = lastName;
        }

        public void OnDeserialization(object sender)
        {
            FirstName = (string)sender;
            LastName = true ? "a" : "b";
        }
    }

    [Serializable]
    public abstract class AbstractSerializable : ISerializable
    {
        public string Name { get; private set; }

        public AbstractSerializable(string name) // Noncompliant
        {
            Name = name ?? string.Empty;
        }

        public abstract void GetObjectData(SerializationInfo info, StreamingContext context);
    }

    [Serializable]
    public abstract class AbstractDeserializationCallback : IDeserializationCallback
    {
        public string Name { get; private set; }

        public AbstractDeserializationCallback(string name) // Noncompliant
        {
            Name = name ?? string.Empty;
        }

        public abstract void OnDeserialization(object sender);
    }

    public class ClassWithoutSerializableAttributeIsSafe
    {
        public string Name { get; set; }

        public ClassWithoutSerializableAttributeIsSafe(string name)
        {
            Name = name ?? string.Empty;
        }
    }

    public class DeserializationCallback : IDeserializationCallback
    {
        public void OnDeserialization(object sender)
        {
        }
    }

    [Serializable]
    public class IndirectImplementationIDeserializationCallback : DeserializationCallback
    {
        public string Name { get; private set; }

        public IndirectImplementationIDeserializationCallback(string name) // Noncompliant
        {
            Name = name ?? string.Empty;
        }
    }

    [Serializable]
    public struct StructNonCompliant
    {
        public string Name { get; private set; }

        public StructNonCompliant(string name) // Noncompliant
        {
            Name = name ?? string.Empty;
        }
    }

    partial class Partial
    {
        public Partial(string name) // Noncompliant
        {
            if (string.IsNullOrEmpty(name))
                Name = name;
        }
    }

    [Serializable]
    partial class Partial
    {
        public string Name
        {
            get => "Name";
            set => Name = value;
        }
    }

    // https://sonarsource.atlassian.net/browse/NET-5267
    [Serializable]
    public class TwoDeserializationCtors : ISerializable
    {
        public TwoDeserializationCtors(string name) { }

        protected TwoDeserializationCtors(SerializationInfo info, StreamingContext context) { }

        protected TwoDeserializationCtors(SerializationInfo info, ref StreamingContext context) { }

        public void GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class ByRefCtorValidatesButDeserializationCtorDoesNot : ISerializable
    {
        public string Name { get; }

        public ByRefCtorValidatesButDeserializationCtorDoesNot(string name) // Noncompliant
        {
            Name = name ?? string.Empty;
        }

        protected ByRefCtorValidatesButDeserializationCtorDoesNot(SerializationInfo info, StreamingContext context)
        {
            Name = info.GetString("Name");
        }

        protected ByRefCtorValidatesButDeserializationCtorDoesNot(SerializationInfo info, ref StreamingContext context) // Noncompliant
        {
            Name = info.GetString("Name") ?? string.Empty;
        }

        public void GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class DeserializationCtorValidatesNextToByRefCtor : ISerializable
    {
        public string Name { get; }

        public DeserializationCtorValidatesNextToByRefCtor(string name)
        {
            Name = name ?? string.Empty;
        }

        protected DeserializationCtorValidatesNextToByRefCtor(SerializationInfo info, StreamingContext context)
        {
            Name = info.GetString("Name") ?? string.Empty;
        }

        protected DeserializationCtorValidatesNextToByRefCtor(SerializationInfo info, ref StreamingContext context)
        {
            Name = info.GetString("Name") ?? string.Empty;
        }

        public void GetObjectData(SerializationInfo info, StreamingContext context) { }
    }

    [Serializable]
    public class OuterClassWithNestedStruct : ISerializable
    {
        public string Name { get; }

        public OuterClassWithNestedStruct(string name) // Noncompliant
        {
            Name = name ?? string.Empty;
        }

        protected OuterClassWithNestedStruct(SerializationInfo info, StreamingContext context)
        {
            Name = info.GetString("Name");
        }

        public void GetObjectData(SerializationInfo info, StreamingContext context) { }

        [Serializable]
        public struct NestedStruct : ISerializable
        {
            public string Name { get; }

            public NestedStruct(string name)
            {
                Name = name ?? string.Empty;
            }

            private NestedStruct(SerializationInfo info, StreamingContext context)
            {
                Name = info.GetString("Name") ?? string.Empty;
            }

            public void GetObjectData(SerializationInfo info, StreamingContext context) { }
        }
    }

    [Serializable]
    public struct OuterStructWithNestedClass : ISerializable
    {
        public string Name { get; }

        public OuterStructWithNestedClass(string name)
        {
            Name = name ?? string.Empty;
        }

        private OuterStructWithNestedClass(SerializationInfo info, StreamingContext context)
        {
            Name = info.GetString("Name") ?? string.Empty;
        }

        public void GetObjectData(SerializationInfo info, StreamingContext context) { }

        [Serializable]
        public class NestedClass : ISerializable
        {
            public string Name { get; }

            public NestedClass(string name) // Noncompliant
            {
                Name = name ?? string.Empty;
            }

            protected NestedClass(SerializationInfo info, StreamingContext context)
            {
                Name = info.GetString("Name");
            }

            public void GetObjectData(SerializationInfo info, StreamingContext context) { }
        }
    }
}
