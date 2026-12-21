/*
 * SonarAnalyzer for .NET
 * Copyright (C) SonarSource Sàrl
 * mailto:info AT sonarsource DOT com
 *
 * You can redistribute and/or modify this program under the terms of
 * the Sonar Source-Available License Version 1, as published by SonarSource Sàrl.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
 * See the Sonar Source-Available License for more details.
 *
 * You should have received a copy of the Sonar Source-Available License
 * along with this program; if not, see https://sonarsource.com/license/ssal/
 */

using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SonarAnalyzer.Core.Test.Semantics.Extensions;

[TestClass]
public class ITypeSymbolExtensionsTest
{
    private const string TestInput = """
        namespace NS
        {
            using System;
            using PropertyBag = System.Collections.Generic.Dictionary<string, object>;

            public abstract class Base
            {
                public class Nested
                {
                    public class NestedMore { }
                }
            }
            public class Derived1 : Base { }
            public class Derived2 : Base, IInterface { }
            public interface IInterface { }
        }
        """;

    private ClassDeclarationSyntax baseClassDeclaration;
    private ClassDeclarationSyntax derivedClassDeclaration1;
    private ClassDeclarationSyntax derivedClassDeclaration2;
    private SyntaxNode root;
    private SemanticModel model;

    public TestContext TestContext { get; set; }

    [TestInitialize]
    public void Compile()
    {
        var snippet = new SnippetCompiler(TestInput);
        root = snippet.Tree.GetRoot(TestContext.CancellationToken);
        model = snippet.Model;
        baseClassDeclaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().First(x => x.Identifier.ValueText == "Base");
        derivedClassDeclaration1 = root.DescendantNodes().OfType<ClassDeclarationSyntax>().First(x => x.Identifier.ValueText == "Derived1");
        derivedClassDeclaration2 = root.DescendantNodes().OfType<ClassDeclarationSyntax>().First(x => x.Identifier.ValueText == "Derived2");
    }

    [TestMethod]
    public void IsAny_Null() =>
        ((ITypeSymbol)null).IsAny(KnownType.System_Boolean).Should().BeFalse();

    [TestMethod]
    public void ImplementsAny_Null() =>
        ((ITypeSymbol)null).ImplementsAny(KnownType.System_Boolean).Should().BeFalse();

    [TestMethod]
    public void Type_DerivesOrImplementsAny()
    {
        var baseType = new KnownType("NS.Base");
        var interfaceType = new KnownType("NS.IInterface");

        var derived1Type = model.GetDeclaredSymbol(derivedClassDeclaration1, TestContext.CancellationToken) as INamedTypeSymbol;
        var derived2Type = model.GetDeclaredSymbol(derivedClassDeclaration2, TestContext.CancellationToken) as INamedTypeSymbol;

        derived2Type.DerivesOrImplements(interfaceType).Should().BeTrue();
        derived1Type.DerivesOrImplements(interfaceType).Should().BeFalse();

        var baseTypes = ImmutableArray.Create(interfaceType, baseType);
        derived1Type.DerivesOrImplementsAny(baseTypes).Should().BeTrue();
    }

    [TestMethod]
    public void Type_Is()
    {
        var baseKnownType = new KnownType("NS.Base");
        var baseKnownTypes = ImmutableArray.Create(baseKnownType);

        var baseType = model.GetDeclaredSymbol(baseClassDeclaration, TestContext.CancellationToken) as INamedTypeSymbol;

        baseType.Is(baseKnownType).Should().BeTrue();
        baseType.IsAny(baseKnownTypes).Should().BeTrue();
    }

    [TestMethod]
    public void Type_GetSymbolType_Alias()
    {
        var aliasUsing = root.DescendantNodesAndSelf().OfType<UsingDirectiveSyntax>().FirstOrDefault(x => x.Alias is not null);
        var symbol = model.GetDeclaredSymbol(aliasUsing, TestContext.CancellationToken);
        var type = symbol.SymbolType;
        symbol.ToString().Should().Be("PropertyBag");
        type.ToString().Should().Be("System.Collections.Generic.Dictionary<string, object>");
    }

    [TestMethod]
    [DataRow("System.Collections.Generic.IEnumerable<T>", "System.Collections.Generic.IEnumerable<T>", true)]
    [DataRow("System.Collections.Generic.IEnumerable<T>", "System.IDisposable", false)]
    [DataRow("System.Collections.Generic.IEnumerable<int>", "System.Collections.Generic.IEnumerable<T>", true)]
    [DataRow("System.Collections.Generic.IEnumerable<int>", "System.Collections.Generic.IEnumerable<string>", false)]
    [DataRow("System.Collections.Generic.IEnumerable<int>", "System.IDisposable", false)]
    [DataRow("System.Collections.Generic.List<T>", "System.Collections.Generic.IEnumerable<T>", true)]
    [DataRow("System.Collections.Generic.List<T>", "System.Collections.Generic.IEnumerable<int>", false)]
    [DataRow("System.Collections.Generic.List<T>", "System.IDisposable", false)]
    [DataRow("System.Collections.Generic.List<int>", "System.Collections.Generic.IEnumerable<T>", true)]
    [DataRow("System.Collections.Generic.List<int>", "System.Collections.Generic.IEnumerable<int>", true)]
    [DataRow("System.Collections.Generic.List<int>", "System.IDisposable", false)]
    public void Type_DerivesOrImplements_Type(string typeSymbolName, string typeName, bool expected)
    {
        var compilation = TestCompiler.CompileCS("""
            using System.Collections.Generic;
            public class IntList : List<int>, IEnumerable<string>
            {
                IEnumerator<string> IEnumerable<string>.GetEnumerator() => null;
            }
            """).Model.Compilation;
        var allTypes = compilation.GlobalNamespace.AllNamedTypes.ToList();
        var intList = allTypes.Single(x => x.Name == "IntList");
        allTypes.Add(intList.BaseType);
        allTypes.AddRange(intList.AllInterfaces);
        var typeSymbol = allTypes.Single(x => x.ToString() == typeSymbolName);
        var type = allTypes.Single(x => x.ToString() == typeName);

        typeSymbol.DerivesOrImplements(type).Should().Be(expected);
    }

    [TestMethod]
    [DataRow("Open`3", "Open`3", true)]
    [DataRow("Half2`2", "Open`3", true)]
    [DataRow("Half1`1", "Open`3", true)]
    [DataRow("Closed", "Open`3", true)]
    [DataRow("Half2`2", "Half2`2", true)]
    [DataRow("Half1`1", "Half2`2", true)]
    [DataRow("Closed", "Half2`2", true)]
    [DataRow("Half1`1", "Half1`1", true)]
    [DataRow("Closed", "Half1`1", true)]
    [DataRow("Closed", "Closed", true)]
    [DataRow("Half2`2", "Closed", false)]
    [DataRow("Half1`1", "Closed", false)]
    [DataRow("Half2`2", "Half1`1", false)]
    public void Type_DerivesOrImplements_HalfClosed(string typeName, string derivesFromName, bool expected)
    {
        var compilation = TestCompiler.CompileCS("""
            public class Open<A, B, C> { }
            public class Half2<A, B>: Open<A, B, int> { }
            public class Half1<A>: Half2<A, int> { }
            public class Closed: Half1<int> { }
            """).Model.Compilation;
        var type = compilation.GetTypeByMetadataName(typeName);
        var derivesFrom = compilation.GetTypeByMetadataName(derivesFromName);
        type.DerivesOrImplements(derivesFrom).Should().Be(expected);
    }

    [TestMethod]
    [DataRow("int")]
    [DataRow("System.Int32")]
    [DataRow("int?")]
    [DataRow("System.Nullable<int>")]
    [DataRow("CustomStruct")]
    [DataRow("CustomRefStruct")]
    [DataRow("RecordStruct")]
    public void IsStruct_Simple_True(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            struct CustomStruct { }
            record struct RecordStruct { }
            ref struct CustomRefStruct { }

            ref struct Test
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsStruct.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("object")]
    [DataRow("System.IComparable")]
    public void IsStruct_Simple_False(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            class Test
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsStruct.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("struct")]
    [DataRow("unmanaged")]
    public void IsStruct_Generic(string typeConstraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T> where T: {{typeConstraint}}
            {
                T field;
            }
            """);
        fieldSymbol.Type.IsStruct.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("T")]
    [DataRow("T?")]
    [DataRow("Nullable<T>")]
    public void IsStruct_Generic_Nullable(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T> where T: struct
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsStruct.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("where T: new()")]
    [DataRow("where T: class")]
    [DataRow("where T: class, new()")]
    [DataRow("where T: Exception")]
    [DataRow("where T: Enum")]
    [DataRow("where T: Enum, IComparable")]
    [DataRow("where T: Enum, new()")]
    [DataRow("where T: Enum, IComparable, new()")]
    [DataRow("where T: notnull")]
    public void IsStruct_False_Generic(string typeConstraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T> {{typeConstraint}}
            {
                T field;
            }
            """);
        fieldSymbol.Type.IsStruct.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("")]                      // Unbounded (can be reference type or value type)
    [DataRow("where T: new()")]        // Unbounded
    [DataRow("where T: notnull")]      // Unbounded
    [DataRow("where T: class")]
    [DataRow("where T: class?")]
    [DataRow("where T: class, new()")]
    [DataRow("where T: Exception")]
    [DataRow("where T: Exception?")]
    [DataRow("where T: IComparable")]
    [DataRow("where T: IComparable?")]
    [DataRow("where T: Delegate")]
    [DataRow("where T: Delegate?")]
    public void IsStruct_False_Generic_NullableReferenceType(string typeConstraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            #nullable enable
            using System;
            class Test<T> {{typeConstraint}}
            {
                T? field;
            }
            """);
        fieldSymbol.Type.IsStruct.Should().BeFalse();
    }

    [TestMethod]
    public void IsStruct_False_Generic_Derived()
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T, U> where U: T
            {
                U field;
            }
            """);
        fieldSymbol.Type.IsStruct.Should().BeFalse();
    }

    [TestMethod]
    public void IsStruct_SelfRefrencingStruct()
    {
        var (tree, model) = TestCompiler.CompileCS("""
            interface Interface<T> where T: struct, Interface<T> { }
            struct Impl: Interface<Impl> { } // For demonstration how an implementation can look like

            class Test
            {
                static void Method<T>(Interface<T> parameter) where T: struct, Interface<T>
                {
                }
            }
            """);
        var parameter = tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<ParameterSyntax>().First();
        var parameterSymbol = (IParameterSymbol)model.GetDeclaredSymbol(parameter, TestContext.CancellationToken);
        parameterSymbol.Type.IsStruct.Should().BeFalse(); // parameter must be a struct, but even the compiler doesn't recognizes this
    }

    [TestMethod]
    [DataRow("int")]
    [DataRow("System.Int32")]
    [DataRow("CustomStruct")]
    [DataRow("CustomRefStruct")]
    [DataRow("RecordStruct")]
    public void IsNonNullableValueType_Simple_True(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            struct CustomStruct { }
            record struct RecordStruct { }
            ref struct CustomRefStruct { }

            ref struct Test
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsNonNullableValueType.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("object")]
    [DataRow("System.IComparable")]
    [DataRow("int?")]
    [DataRow("System.Nullable<int>")]
    public void IsNonNullableValueType_Simple_False(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            class Test
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsNonNullableValueType.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("struct")]
    [DataRow("unmanaged")]
    public void IsNonNullableValueType_Generic(string typeConstraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T> where T: {{typeConstraint}}
            {
                T field;
            }
            """);
        fieldSymbol.Type.IsNonNullableValueType.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("T?")]
    [DataRow("Nullable<T>")]
    public void IsNonNullableValueType_Generic_ConstraintStruct_Nullable(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T> where T: struct
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsNonNullableValueType.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("")]                      // Unbounded (can be reference type or value type)
    [DataRow("where T: new()")]        // Unbounded
    [DataRow("where T: notnull")]      // Unbounded
    [DataRow("where T: struct")]
    [DataRow("where T: unmanaged")]
    [DataRow("where T: Enum")]
    [DataRow("where T: struct, Enum")]
    [DataRow("where T: struct, Enum, IComparable")]
    [DataRow("where T: class")]
    [DataRow("where T: class?")]
    [DataRow("where T: class, new()")]
    [DataRow("where T: Exception")]
    [DataRow("where T: Exception?")]
    [DataRow("where T: IComparable")]
    [DataRow("where T: IComparable?")]
    [DataRow("where T: Delegate")]
    [DataRow("where T: Delegate?")]
    public void IsNonNullableValueType_Generic_Constraint_Nullable(string constraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            #nullable enable
            using System;
            class Test<T> {{constraint}}
            {
                T? field;
            }
            """);
        fieldSymbol.Type.IsNonNullableValueType.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("Pet?", true)]
    [DataRow("System.Nullable<Pet>", true)]
    [DataRow("Pet", false)]
    [DataRow("int?", false)]
    [DataRow("object", false)]
    public void IsNullableOfUnion(string type, bool expected)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            public record Cat;
            public record Dog;
            public union Pet(Cat, Dog);
            class Test
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsNullableOfUnion.Should().Be(expected);
    }

    [TestMethod]
    [DataRow("int?")]
    [DataRow("System.Nullable<int>")]
    public void IsNullableValueType_Simple_True(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            class Test
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsNullableValueType.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("int")]
    [DataRow("System.Int32")]
    [DataRow("CustomStruct")]
    [DataRow("CustomRefStruct")]
    [DataRow("RecordStruct")]
    [DataRow("object")]
    [DataRow("System.IComparable")]
    public void IsNullableValueType_Simple_False(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            struct CustomStruct { }
            record struct RecordStruct { }
            ref struct CustomRefStruct { }

            ref struct Test
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsNullableValueType.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("object")]
    [DataRow("string")]
    [DataRow("Cat")]
    [DataRow("Pet")]
    public void HasNullDefaultValue_True(string type) =>
        FirstFieldSymbolFromCode(UnionTypes(type)).Type.HasNullDefaultValue.Should().BeTrue();

    [TestMethod]
    [DataRow("int")]
    [DataRow("CustomStruct")]
    [DataRow("ComputedPet")]
    [DataRow("ProviderPet")]
    public void HasNullDefaultValue_False(string type) =>
        FirstFieldSymbolFromCode(UnionTypes(type)).Type.HasNullDefaultValue.Should().BeFalse();

    [TestMethod]
    [DataRow("ProviderPet", true)]
    [DataRow("Pet", false)]
    [DataRow("ComputedPet", false)]
    [DataRow("Cat", false)]
    public void HasCustomUnionMemberProvider(string type, bool expected) =>
        FirstFieldSymbolFromCode(UnionTypes(type)).Type.HasCustomUnionMemberProvider.Should().Be(expected);

    [TestMethod]
    public void HasCustomUnionMemberProvider_InheritedProvider()
    {
        var type = FirstFieldSymbolFromCode(UnionTypes("InheritedProviderPet")).Type;
        type.HasCustomUnionMemberProvider.Should().BeTrue();   // Correct: the compiler accepts the nested provider through a base interface.
        type.HasNullDefaultValue.Should().BeFalse();           // Correct: the provider can compute Value arbitrarily.
    }

    [TestMethod]
    [DataRow("T?")]
    [DataRow("Nullable<T>")]
    [DataRow("CustomStruct?")]
    [DataRow("RecordStruct?")]
    public void IsNullableValueType_Generic_ConstraintStruct_Nullable(string type)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            struct CustomStruct { }
            record struct RecordStruct { }
            class Test<T> where T: struct
            {
                {{type}} field;
            }
            """);
        fieldSymbol.Type.IsNullableValueType.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("struct")]
    [DataRow("unmanaged")]
    [DataRow("struct, Enum")]
    [DataRow("struct, Enum, IComparable")]
    public void IsNullableValueType_Generic_Constraint_Nullable(string constraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T> where T: {{constraint}}
            {
                T? field;
            }
            """);
        fieldSymbol.Type.IsNullableValueType.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("struct")]
    [DataRow("unmanaged")]
    public void IsNullableValueType_Generic_ConstraintStruct_NonNullable(string typeConstraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T> where T: {{typeConstraint}}
            {
                T field;
            }
            """);
        fieldSymbol.Type.IsNullableValueType.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("")]                      // Unbounded (can be reference type or value type)
    [DataRow("where T: new()")]        // Unbounded
    [DataRow("where T: notnull")]      // Unbounded
    [DataRow("where T: class")]
    [DataRow("where T: class?")]
    [DataRow("where T: class, new()")]
    [DataRow("where T: Enum")]
    [DataRow("where T: Exception")]
    [DataRow("where T: Exception?")]
    [DataRow("where T: IComparable")]
    [DataRow("where T: IComparable?")]
    [DataRow("where T: Delegate")]
    [DataRow("where T: Delegate?")]
    public void IsNullableValueType_False_Generic_NullableReferenceType(string typeConstraint)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            #nullable enable
            using System;
            class Test<T> {{typeConstraint}}
            {
                T? field;
            }
            """);
        fieldSymbol.Type.IsNullableValueType.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("", "AttributeTargets")]
    [DataRow("where T: Enum", "T")]
    [DataRow("where T: struct, Enum", "T")]
    [DataRow("where T: Enum", "T?")] // With "#nullable enable" "?" means either nullable value type or nullable reference type (unbound generic) and T? is an Enum
    public void IsEnum_True(string typeConstraint, string fieldType)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            #nullable enable
            using System;
            class Test<T> {{typeConstraint}}
            {
                {{fieldType}} field;
            }
            """);
        fieldSymbol.Type.IsEnum.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("where T: U where U: Enum")]
    [DataRow("where T: U where U: V where V: Enum")]
    public void IsEnum_True_TransitiveConstraint(string constraints)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T, U, V> {{constraints}}
            {
                T field;
            }
            """);
        fieldSymbol.Type.IsEnum.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("where T: U where U: class, Enum")]
    [DataRow("where T: U where U: V where V: class, Enum")]
    [DataRow("where T: class, U where U: Enum")]
    public void IsEnum_False_TransitiveConstraint(string constraints)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            using System;
            class Test<T, U, V> {{constraints}}
            {
                T field;
            }
            """);
        fieldSymbol.Type.IsEnum.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("", "int")]
    [DataRow("", "object")]
    [DataRow("", "IComparable")]
    [DataRow("where T: struct, Enum", "T?")] // Here ? means nullable value type because of the additional struct constraint and T? is an Nullable<Enum>
    [DataRow("where T: struct, Enum", "Nullable<T>")]
    public void IsEnum_False(string typeConstraint, string fieldType)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            #nullable enable
            using System;
            class Test<T> {{typeConstraint}}
            {
                {{fieldType}} field;
            }
            """);
        fieldSymbol.Type.IsEnum.Should().BeFalse();
    }

    [TestMethod]
    public void GetSelfAndBaseTypes_WhenSymbolIsNull_ReturnsEmpty() =>
        ((ITypeSymbol)null).SelfAndBaseTypes.Should().BeEmpty();

    [TestMethod]
    [DataRow("BaseClass<int>         ", "InheritedAttribute", "DerivedInheritedAttribute", "DerivedNotInheritedAttribute", "UnannotatedAttribute", "NotInheritedAttribute")]
    [DataRow("DerivedOpenGeneric<int>", "InheritedAttribute", "DerivedInheritedAttribute", "DerivedNotInheritedAttribute", "UnannotatedAttribute")]
    [DataRow("DerivedClosedGeneric   ", "InheritedAttribute", "DerivedInheritedAttribute", "DerivedNotInheritedAttribute", "UnannotatedAttribute")]
    [DataRow("Implement              ")]
    public void GetAttributesWithInherited_TypeSymbol(string className, params string[] expectedAttributes)
    {
        className = className.TrimEnd();
        var code = $$"""
            using System;

            [AttributeUsage(AttributeTargets.All, Inherited = true)]
            public class InheritedAttribute : Attribute { }

            [AttributeUsage(AttributeTargets.All, Inherited = false)]
            public class NotInheritedAttribute : Attribute { }

            public class DerivedInheritedAttribute: InheritedAttribute { }

            public class DerivedNotInheritedAttribute: NotInheritedAttribute { }

            public class UnannotatedAttribute : Attribute { }

            [Inherited]
            [DerivedInherited]
            [NotInherited]
            [DerivedNotInherited]
            [Unannotated]
            public class BaseClass<T1> { }

            [Inherited]
            [DerivedInherited]
            [NotInherited]
            [DerivedNotInherited]
            [Unannotated]
            public interface IInterface { }

            public class DerivedOpenGeneric<T1>: BaseClass<T1> { }

            public class DerivedClosedGeneric: BaseClass<int> { }

            public class Implement: IInterface { }

            public class Program
            {
                public static void Main()
                {
                    new {{className}}();
                }
            }
            """;
        var compiler = new SnippetCompiler(code);
        var objectCreation = compiler.Nodes<ObjectCreationExpressionSyntax>().Should().ContainSingle().Subject;
        if (compiler.Symbol<IMethodSymbol>(objectCreation) is { MethodKind: MethodKind.Constructor, ReceiverType: { } receiver })
        {
            var actual = receiver.AttributesWithInherited.Select(x => x.AttributeClass.Name).ToList();
            actual.Should().BeEquivalentTo(expectedAttributes);
        }
        else
        {
            Assert.Fail("Constructor could not be found.");
        }
        // GetAttributesWithInherited should behave like MemberInfo.GetCustomAttributes from runtime reflection:
        var type = compiler.EmitAssembly().GetType(className.Replace("<int>", "`1"), throwOnError: true);
        type.GetCustomAttributes(inherit: true).Select(x => x.GetType().Name).Should().BeEquivalentTo(expectedAttributes);
    }

    [TestMethod]
    [DataRow("int?", "int")]
    [DataRow("System.Nullable<int>", "int")]
    public void NullableUnderlyingType_Nullable_ReturnsInnerType(string fieldType, string expectedType)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            class Test { {{fieldType}} field; }
            """);
        fieldSymbol.Type.NullableUnderlyingType().ToDisplayString().Should().Be(expectedType);
    }

    [TestMethod]
    [DataRow("int")]
    [DataRow("object")]
    [DataRow("string")]
    [DataRow("object?")]  // NRT annotation is NOT Nullable<T>
    [DataRow("string?")]
    public void NullableUnderlyingType_NonNullable_ReturnsNull(string fieldType)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            #nullable enable
            class Test { {{fieldType}} field; }
            """);
        fieldSymbol.Type.NullableUnderlyingType().Should().BeNull();
    }

    [TestMethod]
    public void NullableUnderlyingType_Null_ReturnsNull() =>
        ((ITypeSymbol)null).NullableUnderlyingType().Should().BeNull();

    [TestMethod]
    [DataRow("int?", "int")]
    [DataRow("System.Nullable<int>", "int")]
    public void NullableUnderlyingTypeOrSelf_Nullable_ReturnsInnerType(string fieldType, string expectedType)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            class Test { {{fieldType}} field; }
            """);
        fieldSymbol.Type.NullableUnderlyingTypeOrSelf().ToDisplayString().Should().Be(expectedType);
    }

    [TestMethod]
    [DataRow("int")]
    [DataRow("object")]
    [DataRow("string")]
    [DataRow("object?")]  // NRT annotation is NOT Nullable<T>
    [DataRow("string?")]
    public void NullableUnderlyingTypeOrSelf_NonNullable_ReturnsSelf(string fieldType)
    {
        var fieldSymbol = FirstFieldSymbolFromCode($$"""
            #nullable enable
            class Test { {{fieldType}} field; }
            """);
        var type = fieldSymbol.Type;
        type.NullableUnderlyingTypeOrSelf().Should().BeSameAs(type);
    }

    [TestMethod]
    public void NullableUnderlyingTypeOrSelf_Null_ReturnsNull() =>
        ((ITypeSymbol)null).NullableUnderlyingTypeOrSelf().Should().BeNull();

    [TestMethod]
    [DataRow("DirectAwaiter", true)]
    [DataRow("InheritedAwaiter", true)]
    [DataRow("ExplicitAwaiter", true)]
    [DataRow("CriticalAwaiter", true)]
    [DataRow("NotAnAwaiter", false)]
    [DataRow("LookalikeAwaiter", false)]
    public void CanBeAwaiter(string typeName, bool expected) =>
        new SnippetCompiler("""
            using System;
            using System.Runtime.CompilerServices;

            public class DirectAwaiter : INotifyCompletion
            {
                public void OnCompleted(Action continuation) { }
            }

            public class InheritedAwaiter : DirectAwaiter { }

            public class ExplicitAwaiter : INotifyCompletion
            {
                void INotifyCompletion.OnCompleted(Action continuation) { }
            }

            public class CriticalAwaiter : ICriticalNotifyCompletion
            {
                public void OnCompleted(Action continuation) { }
                public void UnsafeOnCompleted(Action continuation) { }
            }

            public class NotAnAwaiter { }

            namespace Lookalike
            {
                public interface INotifyCompletion { }

                public class LookalikeAwaiter : INotifyCompletion { }
            }
            """).DeclaredSymbol<INamedTypeSymbol>(typeName).CanBeAwaiter.Should().Be(expected);

    [TestMethod]
    public void CanBeAwaiter_Null_ReturnsFalse() =>
        ((ITypeSymbol)null).CanBeAwaiter.Should().BeFalse();

    // Shape: the first parameter of C<T>.M<U>(...) is the type under test. T is a type parameter of the enclosing type, U of the method.
    [TestMethod]
    [DataRow("T x", "T", true)]
    [DataRow("T[] x", "T", true)]
    [DataRow("T[][] x", "T", true)]
    [DataRow("T[,] x", "T", true)]
    [DataRow("T[][,] x", "T", true)]
    [DataRow("List<T> x", "T", true)]
    [DataRow("List<T[]> x", "T", true)]
    [DataRow("List<List<T>> x", "T", true)]
    [DataRow("Dictionary<int, T> x", "T", true)]
    [DataRow("Dictionary<T, int> x", "T", true)]
    [DataRow("(int, T) x", "T", true)]
    [DataRow("(int a, (T b, string c) d) x", "T", true)]
    [DataRow("Outer<T>.Inner x", "T", true)]                // only the containing type mentions T
    [DataRow("Outer<List<T>>.Inner x", "T", true)]
    [DataRow("T? x", "T", true)]                            // Nullable<T>
    [DataRow("T* x", "T", true)]
    [DataRow("T** x", "T", true)]
    [DataRow("delegate*<T, int> x", "T", true)]
    [DataRow("delegate*<int, T> x", "T", true)]             // Return type
    [DataRow("delegate*<List<T>, int> x", "T", true)]
    [DataRow("delegate*<delegate*<T, int>, int> x", "T", true)]
    [DataRow("delegate*<U, int> x", "U", true)]
    [DataRow("U x", "U", true)]
    [DataRow("U[] x", "U", true)]
    [DataRow("Outer<U>.Inner x", "U", true)]
    [DataRow("T x", "U", false)]
    [DataRow("U x", "T", false)]
    [DataRow("int x", "T", false)]
    [DataRow("string x", "T", false)]
    [DataRow("int[] x", "T", false)]
    [DataRow("int[][] x", "T", false)]
    [DataRow("List<int> x", "T", false)]
    [DataRow("List<U> x", "T", false)]
    [DataRow("(int, string) x", "T", false)]
    [DataRow("Outer<int>.Inner x", "T", false)]            // Outer<T>.T is another symbol than C<T>.T
    [DataRow("int* x", "T", false)]
    [DataRow("delegate*<int, int> x", "T", false)]
    [DataRow("delegate*<U, int> x", "T", false)]
    public void ContainsTypeParameter(string parameter, string typeParameterName, bool expected)
    {
        var (type, typeParameters) = StructureUnderTest(parameter);
        type.ContainsTypeParameter(typeParameters[typeParameterName]).Should().Be(expected);
    }

    [TestMethod]
    public void ContainsTypeParameter_Null()
    {
        var (_, typeParameters) = StructureUnderTest("int x");
        ((ITypeSymbol)null).ContainsTypeParameter(typeParameters["T"]).Should().BeFalse();
    }

    [TestMethod]
    public void ContainsTypeParameter_TypeParameterOfConstructedMember_IsNotTheOriginalDefinition()
    {
        var snippet = new SnippetCompiler("""
            public class Base<K>
            {
                public void M<U>(U[] x) { }
            }
            public class Derived : Base<int> { }
            """);
        var original = snippet.MethodSymbol("Base.M");
        var constructed = snippet.DeclaredSymbol<INamedTypeSymbol>("Derived").BaseType.GetMembers("M").OfType<IMethodSymbol>().Single();
        constructed.Parameters[0].Type.ContainsTypeParameter(constructed.TypeParameters[0]).Should().BeTrue();
        constructed.Parameters[0].Type.ContainsTypeParameter(original.TypeParameters[0]).Should().BeFalse();    // Substituted copy, compared with Equals
        original.Parameters[0].Type.ContainsTypeParameter(original.TypeParameters[0]).Should().BeTrue();
    }

    // The structure is visited depth-first: the type, then its type arguments in order, then its containing type.
    [TestMethod]
    [DataRow("int x", "int")]
    [DataRow("T x", "T")]
    [DataRow("T[] x", "T[],T")]
    [DataRow("T[][] x", "T[][],T[],T")]
    [DataRow("List<T> x", "List<T>,T")]
    [DataRow("List<T[]> x", "List<T[]>,T[],T")]
    [DataRow("Dictionary<int, T> x", "Dictionary<int, T>,int,T")]
    [DataRow("Dictionary<List<T>, U[]> x", "Dictionary<List<T>, U[]>,List<T>,T,U[],U")]
    [DataRow("(int, T) x", "(int, T),int,T")]
    [DataRow("(int a, T b) x", "(int a, T b),int,T")]
    [DataRow("Outer<T>.Inner x", "Inner,Outer<T>,T")]
    [DataRow("Outer<List<T>>.Inner x", "Inner,Outer<List<T>>,List<T>,T")]
    [DataRow("T* x", "T*,T")]
    [DataRow("T? x", "T?,T")]
    [DataRow("delegate*<T, int> x", "delegate*<T, int>,T,int")]                                     // Parameters in order, then the return type
    [DataRow("delegate*<T, U, void> x", "delegate*<T, U, void>,T,U,void")]
    [DataRow("delegate*<int, T[]> x", "delegate*<int, T[]>,int,T[],T")]
    [DataRow("delegate*<delegate*<T, int>, int> x", "delegate*<delegate*<T, int>, int>,delegate*<T, int>,T,int,int")]
    public void AnyStructuralType_VisitsTheWholeStructure(string parameter, string expectedVisited)
    {
        var visited = new List<string>();
        StructureUnderTest(parameter).Type.AnyStructuralType(Visit).Should().BeFalse();
        string.Join(",", visited).Should().Be(expectedVisited);

        bool Visit(ITypeSymbol x)
        {
            visited.Add(x.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            return false;
        }
    }

    [TestMethod]
    public void AnyStructuralType_StopsAtTheFirstMatch()
    {
        var visited = new List<string>();
        StructureUnderTest("Dictionary<List<T>, U[]> x").Type.AnyStructuralType(Visit).Should().BeTrue();
        string.Join(",", visited).Should().Be("Dictionary<List<T>, U[]>,List<T>,T");

        bool Visit(ITypeSymbol x)
        {
            visited.Add(x.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            return x is ITypeParameterSymbol;
        }
    }

    [TestMethod]
    public void AnyStructuralType_DoesNotDescendIntoConstraintsBaseTypesOrInterfaces()
    {
        var snippet = new SnippetCompiler("""
            using System;
            using System.Collections.Generic;
            public class Base<B> { }
            public interface IMarker<I> { }
            public class Derived<T> : Base<string>, IMarker<int> where T : IDisposable
            {
                public void M(Derived<T> x, T y) { }
            }
            """);
        var visited = new List<string>();
        foreach (var parameter in snippet.MethodSymbol("Derived.M").Parameters)
        {
            parameter.Type.AnyStructuralType(Visit);
        }
        string.Join(",", visited).Should().Be("Derived<T>,T,T");

        bool Visit(ITypeSymbol x)
        {
            visited.Add(x.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            return false;
        }
    }

    [TestMethod]
    public void AnyStructuralType_Null() =>
        ((ITypeSymbol)null).AnyStructuralType(_ => true).Should().BeFalse();

    // Shape: class C<T, U, V> with the constraint clauses under test. The type under test is T.
    [TestMethod]
    [DataRow("", "T")]
    [DataRow("where T : struct", "T")]
    [DataRow("where T : class", "T")]
    [DataRow("where T : new()", "T")]
    [DataRow("where T : System.IDisposable", "T,IDisposable")]
    [DataRow("where T : System.IDisposable, System.IComparable", "T,IDisposable,IComparable")]
    [DataRow("where T : System.Enum", "T,Enum")]
    [DataRow("where T : System.Collections.Generic.IList<int>", "T,IList<int>")]
    [DataRow("where T : U where U : System.IDisposable", "T,U,IDisposable")]
    [DataRow("where T : U where U : class, System.IDisposable", "T,U,IDisposable")]
    [DataRow("where T : U where U : V where V : System.IDisposable", "T,U,V,IDisposable")]
    [DataRow("where T : U, System.IComparable where U : System.IDisposable", "T,U,IDisposable,IComparable")]    // Depth-first in declaration order
    [DataRow("where T : U, V where U : System.IDisposable where V : System.IDisposable", "T,U,IDisposable,V")]    // No duplicates
    [DataRow("where T : U, V where U : V where V : System.IDisposable", "T,U,V,IDisposable")]
    public void SelfAndTransitiveConstraintTypes(string clauses, string expected)
    {
        var typeParameter = new SnippetCompiler($$"""public class C<T, U, V> {{clauses}} { }""").DeclaredSymbol<INamedTypeSymbol>("C").TypeParameters[0];
        string.Join(",", typeParameter.SelfAndTransitiveConstraintTypes.Select(x => x.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat))).Should().Be(expected);
    }

    [TestMethod]
    public void SelfAndTransitiveConstraintTypes_CircularConstraintsInSource_AreDroppedByTheCompiler()
    {
        // The compiler reports CS0454 and drops the circular constraint, so the symbol graph has no cycle. Shared constraints are covered by the diamond rows above.
        var snippet = new SnippetCompiler("public class C<T, U> where T : U where U : T { }", true, AnalyzerLanguage.CSharp);
        var typeParameters = snippet.DeclaredSymbol<INamedTypeSymbol>("C").TypeParameters;
        typeParameters[0].SelfAndTransitiveConstraintTypes.Select(x => x.Name).Should().Equal("T", "U");
        typeParameters[1].SelfAndTransitiveConstraintTypes.Select(x => x.Name).Should().Equal("U");
    }

    [TestMethod]
    public void SelfAndTransitiveConstraintTypes_NotATypeParameter_IsTheTypeItself()
    {
        var type = StructureUnderTest("List<T> x").Type;
        type.SelfAndTransitiveConstraintTypes.Should().ContainSingle().Which.Should().BeSameAs(type);
    }

    [TestMethod]
    public void SelfAndTransitiveConstraintTypes_Null() =>
        ((ITypeSymbol)null).SelfAndTransitiveConstraintTypes.Should().BeEmpty();

    // Shape: C<K> with First<T, U>(first p) and Second<secondTypeParameters>(second p). K is a type parameter of the enclosing type.
    [TestMethod]
    // ByMethodOrdinal
    [DataRow("T", "T", "T, U", "ordinal", true)]
    [DataRow("T", "U", "T, U", "ordinal", false)]
    [DataRow("T", "T", "U, T", "ordinal", false)]               // T is the second type parameter of Second
    [DataRow("T", "U", "U, T", "ordinal", true)]                // U is the first type parameter of Second
    [DataRow("U", "T", "U, T", "ordinal", true)]
    [DataRow("K", "K", "T, U", "ordinal", true)]                // The type parameter of the enclosing type is the same symbol
    [DataRow("K", "T", "T, U", "ordinal", false)]
    [DataRow("T[]", "T[]", "T, U", "ordinal", true)]
    [DataRow("T[]", "U[]", "T, U", "ordinal", false)]
    [DataRow("T[]", "U[]", "U, T", "ordinal", true)]
    [DataRow("T[,]", "T[]", "T, U", "ordinal", false)]          // Different rank
    [DataRow("T[][]", "T[][]", "T, U", "ordinal", true)]
    [DataRow("T[][]", "T[]", "T, U", "ordinal", false)]
    [DataRow("T*", "T*", "T, U", "ordinal", true)]
    [DataRow("T*", "U*", "T, U", "ordinal", false)]
    [DataRow("List<T>", "List<T>", "T, U", "ordinal", true)]
    [DataRow("List<T>", "List<U>", "T, U", "ordinal", false)]
    [DataRow("List<int>", "List<int>", "T, U", "ordinal", true)]
    [DataRow("List<int>", "List<string>", "T, U", "ordinal", false)]
    [DataRow("List<int>", "IList<int>", "T, U", "ordinal", false)]
    [DataRow("List<string?>", "List<string>", "T, U", "ordinal", true)]    // Nullable annotations are ignored
    [DataRow("Dictionary<T, U>", "Dictionary<T, U>", "T, U", "ordinal", true)]
    [DataRow("Dictionary<T, U>", "Dictionary<U, T>", "T, U", "ordinal", false)]
    [DataRow("Dictionary<T, U>", "Dictionary<U, T>", "U, T", "ordinal", true)]
    [DataRow("Outer<int>.Inner", "Outer<int>.Inner", "T, U", "ordinal", true)]
    [DataRow("Outer<int>.Inner", "Outer<string>.Inner", "T, U", "ordinal", false)]    // Only the containing type differs
    [DataRow("Outer<T>.Inner", "Outer<T>.Inner", "T, U", "ordinal", true)]
    [DataRow("Outer<T>.Inner", "Outer<U>.Inner", "T, U", "ordinal", false)]
    [DataRow("(T, int)", "(T, int)", "T, U", "ordinal", true)]
    [DataRow("(T a, int b)", "(T, int)", "T, U", "ordinal", true)]    // Tuple element names are ignored
    [DataRow("(T, int)", "(int, T)", "T, U", "ordinal", false)]
    [DataRow("(T, int)", "(T, int, int)", "T, U", "ordinal", false)]    // Different arity
    [DataRow("(T, int)", "ValueTuple<T, int>", "T, U", "ordinal", true)]   // ValueTuple<,> is a tuple
    [DataRow("(T, int)", "List<T>", "T, U", "ordinal", false)]            // Tuple vs non-tuple of the same arity
    [DataRow("(int, int)", "KeyValuePair<int, int>", "T, U", "ordinal", false)]
    [DataRow("(int, int, int, int, int, int, int, T)", "(int, int, int, int, int, int, int, T)", "T, U", "ordinal", true)]     // Eight elements, nested in Rest
    [DataRow("(int, int, int, int, int, int, int, T)", "(int, int, int, int, int, int, int, U)", "T, U", "ordinal", false)]
    [DataRow("(int, int, int, int, int, int, int, T)", "(int, int, int, int, int, int, int, U)", "U, T", "ordinal", true)]
    [DataRow("(int, int, int, int, int, int, int, T)", "(int, int, int, int, int, int, int)", "T, U", "ordinal", false)]
    [DataRow("int", "int", "T, U", "ordinal", true)]
    [DataRow("int", "long", "T, U", "ordinal", false)]
    [DataRow("string", "string?", "T, U", "ordinal", true)]
    [DataRow("int", "T", "T, U", "ordinal", false)]
    [DataRow("T", "int", "T, U", "ordinal", false)]
    [DataRow("T[]", "T", "T, U", "ordinal", false)]
    [DataRow("T*", "T[]", "T, U", "ordinal", false)]
    [DataRow("delegate*<T, int>", "delegate*<T, int>", "T, U", "ordinal", true)]
    [DataRow("delegate*<T, int>", "delegate*<U, int>", "T, U", "ordinal", false)]
    [DataRow("delegate*<T, int>", "delegate*<U, int>", "U, T", "ordinal", true)]
    [DataRow("delegate*<int, T>", "delegate*<int, U>", "U, T", "ordinal", true)]           // Return type
    [DataRow("delegate*<T, int>", "delegate*<T, long>", "T, U", "ordinal", false)]
    [DataRow("delegate*<T, int>", "delegate*<T, T, int>", "T, U", "ordinal", false)]       // Different number of parameters
    [DataRow("delegate*<ref T, int>", "delegate*<T, int>", "T, U", "ordinal", false)]      // Different ref kind
    [DataRow("delegate*<T, ref int>", "delegate*<T, int>", "T, U", "ordinal", false)]      // Different ref kind of the return value
    [DataRow("delegate*<T, ref readonly int>", "delegate*<T, int>", "T, U", "ordinal", false)]
    [DataRow("delegate*<T, ref readonly int>", "delegate*<T, ref int>", "T, U", "ordinal", false)]
    [DataRow("delegate*<T, ref readonly int>", "delegate*<U, ref readonly int>", "U, T", "ordinal", true)]
    [DataRow("delegate*<T, int>", "T", "T, U", "ordinal", false)]
    [DataRow("delegate*<T, int>", "T*", "T, U", "ordinal", false)]
    // ByName
    [DataRow("T", "T", "T, U", "name", true)]
    [DataRow("T", "T", "U, T", "name", true)]                   // Ordinals differ, names do not
    [DataRow("T", "U", "T, U", "name", false)]
    [DataRow("K", "K", "T, U", "name", true)]
    [DataRow("T[]", "T[]", "U, T", "name", true)]
    [DataRow("T[]", "U[]", "U, T", "name", false)]
    [DataRow("List<T>", "List<T>", "U, T", "name", true)]
    [DataRow("Dictionary<T, U>", "Dictionary<T, U>", "U, T", "name", true)]
    [DataRow("Dictionary<T, U>", "Dictionary<U, T>", "T, U", "name", false)]
    [DataRow("Outer<T>.Inner", "Outer<T>.Inner", "U, T", "name", true)]
    [DataRow("Outer<int>.Inner", "Outer<string>.Inner", "T, U", "name", false)]
    [DataRow("List<int>", "List<string>", "T, U", "name", false)]
    [DataRow("delegate*<T, int>", "delegate*<T, int>", "U, T", "name", true)]
    [DataRow("delegate*<T, int>", "delegate*<U, int>", "T, U", "name", false)]
    public void IsStructurallyEquivalentTo(string first, string second, string secondTypeParameters, string policy, bool expected)
    {
        var snippet = new SnippetCompiler($$"""
            #nullable enable
            using System;
            using System.Collections.Generic;

            public class Outer<T> { public class Inner { } }

            public unsafe class C<K>
            {
                public void First<T, U>({{first}} p) where T : unmanaged where U : unmanaged { }
                public void Second<{{secondTypeParameters}}>({{second}} p) where T : unmanaged where U : unmanaged { }
            }
            """);
        var firstType = snippet.MethodSymbol("C.First").Parameters[0].Type;
        var secondType = snippet.MethodSymbol("C.Second").Parameters[0].Type;
        var typeParametersMatch = policy == "ordinal" ? TypeParameterEquivalence.ByMethodOrdinal : TypeParameterEquivalence.ByName;
        firstType.IsStructurallyEquivalentTo(secondType, typeParametersMatch).Should().Be(expected);
        secondType.IsStructurallyEquivalentTo(firstType, typeParametersMatch).Should().Be(expected, "equivalence is symmetric");
    }

    [TestMethod]
    public void IsStructurallyEquivalentTo_Null()
    {
        var type = StructureUnderTest("int x").Type;
        ((ITypeSymbol)null).IsStructurallyEquivalentTo(null, TypeParameterEquivalence.ByName).Should().BeTrue();
        ((ITypeSymbol)null).IsStructurallyEquivalentTo(type, TypeParameterEquivalence.ByName).Should().BeFalse();
        type.IsStructurallyEquivalentTo(null, TypeParameterEquivalence.ByName).Should().BeFalse();
    }

    [TestMethod]
    public void IsStructurallyEquivalentTo_ErrorTypes_AreOnlyEquivalentToThemselves()
    {
        const string code = """
            public class C
            {
                public void First(Missing<int> p) { }
                public void Second(Missing<string> p) { }
            }
            """;
        var snippet = new SnippetCompiler(code, true, AnalyzerLanguage.CSharp);
        var first = snippet.MethodSymbol("C.First").Parameters[0].Type;
        var second = snippet.MethodSymbol("C.Second").Parameters[0].Type;
        first.IsStructurallyEquivalentTo(first, TypeParameterEquivalence.ByName).Should().BeTrue();
        first.IsStructurallyEquivalentTo(second, TypeParameterEquivalence.ByName).Should().BeFalse();
    }

    [TestMethod]
    public void TypeParameterEquivalence_ByMethodOrdinal_TypeParametersOfTypesMustBeTheSameSymbol()
    {
        var snippet = new SnippetCompiler("""
            public class A<T> { public void M<U>() { } }
            public class B<T> { public void M<U>() { } }
            """);
        var a = snippet.DeclaredSymbol<INamedTypeSymbol>("A");
        var b = snippet.DeclaredSymbol<INamedTypeSymbol>("B");
        TypeParameterEquivalence.ByMethodOrdinal(a.TypeParameters[0], a.TypeParameters[0]).Should().BeTrue();
        TypeParameterEquivalence.ByMethodOrdinal(a.TypeParameters[0], b.TypeParameters[0]).Should().BeFalse();
        TypeParameterEquivalence.ByMethodOrdinal(snippet.MethodSymbol("A.M").TypeParameters[0], snippet.MethodSymbol("B.M").TypeParameters[0]).Should().BeTrue();
        TypeParameterEquivalence.ByName(a.TypeParameters[0], b.TypeParameters[0]).Should().BeTrue();
    }

    // VB: a smaller set, because the S4144 base class is shared with VB. Shape: C(Of T).M(Of U)(parameter).
    [TestMethod]
    [DataRow("p As T", "T", true)]
    [DataRow("p As T()", "T", true)]
    [DataRow("p As T()()", "T", true)]
    [DataRow("p As List(Of T)", "T", true)]
    [DataRow("p As List(Of T())", "T", true)]
    [DataRow("p As Dictionary(Of Integer, T)", "T", true)]
    [DataRow("p As ValueTuple(Of Integer, T)", "T", true)]
    [DataRow("p As Outer(Of T).Inner", "T", true)]
    [DataRow("p As U()", "U", true)]
    [DataRow("p As Integer", "T", false)]
    [DataRow("p As Integer()", "T", false)]
    [DataRow("p As List(Of Integer)", "T", false)]
    [DataRow("p As U", "T", false)]
    [DataRow("p As Outer(Of Integer).Inner", "T", false)]
    public void ContainsTypeParameter_VB(string parameter, string typeParameterName, bool expected)
    {
        var code = $"""
            Imports System
            Imports System.Collections.Generic

            Public Class Outer(Of T)
                Public Class Inner
                End Class
            End Class

            Public Class C(Of T)
                Public Sub M(Of U)({parameter})
                End Sub
            End Class
            """;
        var snippet = new SnippetCompiler(code, false, AnalyzerLanguage.VisualBasic);
        var method = snippet.MethodSymbol("C.M");
        var typeParameter = typeParameterName == "T" ? method.ContainingType.TypeParameters[0] : method.TypeParameters[0];
        method.Parameters[0].Type.ContainsTypeParameter(typeParameter).Should().Be(expected);
    }

    // VB: Shape: C(Of K) with First(Of T, U)(p As first) and Second(Of secondTypeParameters)(p As second).
    [TestMethod]
    [DataRow("T", "T", "T, U", "ordinal", true)]
    [DataRow("T", "U", "T, U", "ordinal", false)]
    [DataRow("T", "U", "U, T", "ordinal", true)]
    [DataRow("T()", "T()", "T, U", "ordinal", true)]
    [DataRow("T()", "U()", "T, U", "ordinal", false)]
    [DataRow("T()()", "T()", "T, U", "ordinal", false)]
    [DataRow("List(Of T)", "List(Of T)", "T, U", "ordinal", true)]
    [DataRow("List(Of Integer)", "List(Of String)", "T, U", "ordinal", false)]
    [DataRow("Dictionary(Of T, U)", "Dictionary(Of U, T)", "T, U", "ordinal", false)]
    [DataRow("Outer(Of Integer).Inner", "Outer(Of Integer).Inner", "T, U", "ordinal", true)]
    [DataRow("Outer(Of Integer).Inner", "Outer(Of String).Inner", "T, U", "ordinal", false)]
    [DataRow("ValueTuple(Of T, Integer)", "ValueTuple(Of T, Integer)", "T, U", "ordinal", true)]
    [DataRow("ValueTuple(Of T, Integer)", "ValueTuple(Of Integer, T)", "T, U", "ordinal", false)]
    [DataRow("T", "T", "U, T", "name", true)]
    [DataRow("T", "U", "T, U", "name", false)]
    [DataRow("List(Of T)", "List(Of T)", "U, T", "name", true)]
    [DataRow("Dictionary(Of T, U)", "Dictionary(Of U, T)", "T, U", "name", false)]
    [DataRow("Outer(Of Integer).Inner", "Outer(Of String).Inner", "T, U", "name", false)]
    public void IsStructurallyEquivalentTo_VB(string first, string second, string secondTypeParameters, string policy, bool expected)
    {
        var code = $"""
            Imports System
            Imports System.Collections.Generic

            Public Class Outer(Of T)
                Public Class Inner
                End Class
            End Class

            Public Class C(Of K)
                Public Sub First(Of T, U)(p As {first})
                End Sub
                Public Sub Second(Of {secondTypeParameters})(p As {second})
                End Sub
            End Class
            """;
        var snippet = new SnippetCompiler(code, false, AnalyzerLanguage.VisualBasic);
        var firstType = snippet.MethodSymbol("C.First").Parameters[0].Type;
        var secondType = snippet.MethodSymbol("C.Second").Parameters[0].Type;
        var typeParametersMatch = policy == "ordinal" ? TypeParameterEquivalence.ByMethodOrdinal : TypeParameterEquivalence.ByName;
        firstType.IsStructurallyEquivalentTo(secondType, typeParametersMatch).Should().Be(expected);
        secondType.IsStructurallyEquivalentTo(firstType, typeParametersMatch).Should().Be(expected, "equivalence is symmetric");
    }

    private static (ITypeSymbol Type, Dictionary<string, ITypeParameterSymbol> TypeParameters) StructureUnderTest(string parameter)
    {
        var snippet = new SnippetCompiler($$"""
            using System;
            using System.Collections.Generic;

            public class Outer<T> { public class Inner { } }

            public unsafe class C<T> where T : unmanaged
            {
                public void M<U>({{parameter}}) where U : unmanaged { }
            }
            """);
        var method = snippet.MethodSymbol("C.M");
        return (method.Parameters[0].Type, new() { ["T"] = method.ContainingType.TypeParameters[0], ["U"] = method.TypeParameters[0] });
    }

    private static string UnionTypes(string fieldType) =>
        $$"""
        using System.Runtime.CompilerServices;

        public class Test
        {
            {{fieldType}} field;
        }

        public record Cat;
        public record Dog;
        public struct CustomStruct { }
        public union Pet(Cat, Dog);

        [Union]
        public struct ComputedPet : IUnion
        {
            public ComputedPet(Cat value) { }
            public object Value => "computed";
        }

        // Explicit implementations leave no member named Value, so only the custom member provider rules out a null default payload.
        [Union]
        public struct ProviderPet : IUnion, ProviderPet.IUnionMembers
        {
            public interface IUnionMembers
            {
                static abstract ProviderPet Create(Cat value);
                object Value { get; }
            }
            public static ProviderPet Create(Cat value) => default;
            object IUnionMembers.Value => "provided";
            object IUnion.Value => "provided";
        }

        public interface IInheritedPetMembers : InheritedProviderPet.IUnionMembers { }

        [Union]
        public struct InheritedProviderPet : IUnion, IInheritedPetMembers
        {
            public interface IUnionMembers
            {
                static abstract InheritedProviderPet Create(Cat value);
                object Value { get; }
            }
            public static InheritedProviderPet Create(Cat value) => default;
            object IUnionMembers.Value => "provided";
            object IUnion.Value => "provided";
        }
        """;

    private static IFieldSymbol FirstFieldSymbolFromCode(string code)
    {
        var (tree, model) = TestCompiler.CompileCS(code);
        var field = tree.GetRoot().DescendantNodes().OfType<FieldDeclarationSyntax>().First();
        var fieldSymbol = (IFieldSymbol)model.GetDeclaredSymbol(field.Declaration.Variables[0]);
        return fieldSymbol;
    }
}
