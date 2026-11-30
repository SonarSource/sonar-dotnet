using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;

record R
{
    private static string[] staticStrings = new string[] { "a", "b", "c" };
    private string[] stringArray = new string[10];
    public string[] Property1
    {
        get { return (string[])stringArray.Clone(); } // Noncompliant {{Refactor 'Property1' into a method, properties should not copy collections.}}

        init { stringArray = (string[])staticStrings.Clone(); }
    }

    private List<string> foo = new();
    public IEnumerable<string> Property2
    {
        get => foo.ToArray();
    }

    public string[] Property3
    {
        init => stringArray = value.ToArray();
    }
}

class TestCase
{
    private string[] stringArray = new string[10];
    private List<string> stringList = new();
    private HashSet<int> intSet = new();

    public string[] Property1
    {
        get { return [..stringArray]; } // Noncompliant NET-1677
    }

    public string[][] Property2
    {
        get { return [stringArray]; } // Compliant, the array is referenced, not copied
    }

    public List<string> Property3 => new(stringArray);
//                                   ^^^^^^^^^^^^^^^^ Noncompliant {{Refactor 'Property3' into a method, properties should not copy collections.}}

    public HashSet<int> Property4
    {
        get { return new(intSet); } // Noncompliant
    }

    public List<string> Property5 => new List<string>(stringList);
//                                   ^^^^^^^^^^^^^^^^^^^^^^^^^^^^ Noncompliant {{Refactor 'Property5' into a method, properties should not copy collections.}}

    public LinkedList<string> Property6 => new(stringArray);
//                                         ^^^^^^^^^^^^^^^^ Noncompliant {{Refactor 'Property6' into a method, properties should not copy collections.}}

    public List<string> CompliantNewWithCapacity => new(10);
}


class CSharp13Enumerables
{
    private ReadOnlySet<int> _setWrapper;

    public int[] SetWrapper
    {
        get { return _setWrapper.ToArray(); } // Noncompliant
    }

    public List<int> SetWrapperTwo
    {
        get { return _setWrapper.ToList(); } // Noncompliant
    }

    private OrderedDictionary<int, string> _orderedDict;

    public List<KeyValuePair<int, string>> OrderedDict
    {
        get { return _orderedDict.ToList(); } // Noncompliant
    }

    public KeyValuePair<int, string>[] OrderedDictDict
    {
        get { return _orderedDict.ToArray<KeyValuePair<int, string>>(); } // Noncompliant
    }
}

public partial class PartialProperty
{
    private string[] stringArray = new string[10];
    public partial string[] Property1 { get; }
    public partial IEnumerable<string> Property2 { get; }
    public partial IEnumerable<string> Property3 { get; }
    public partial IEnumerable<string> Property4 { get; }
    public partial IEnumerable<string> Property5 { get; }
    public partial string[] Property6 { get; }
    public partial string[] Property7 { get; }
    public partial string[] CompliantLazyInitialization1 { get; }
    public partial string[] CompliantLazyInitialization2 { get; }
    public partial string[] CompliantCloneInSetter { get; set; }
}

public partial class PartialProperty
{
    public partial string[] Property1
    {
        get { return (string[])stringArray.Clone(); } // Noncompliant
    }

    public partial IEnumerable<string> Property2
    {
        get { return stringArray.ToArray(); } // Noncompliant
    }

    public partial IEnumerable<string> Property3
    {
        get { return stringArray.ToList(); } // Noncompliant
    }

    public partial IEnumerable<string> Property4 => stringArray.ToList(); // Noncompliant

    public partial IEnumerable<string> Property5 => stringArray.Where(s => s != null).ToList(); // Noncompliant

    public partial string[] Property6 => (string[])stringArray.Clone(); // Noncompliant

    public partial string[] Property7
    {
        get => stringArray.ToArray(); // Noncompliant
    }

    public partial string[] CompliantLazyInitialization1
    {
        get { return stringArray ?? (stringArray = (string[])stringArray.Clone()); }
    }

    public partial string[] CompliantLazyInitialization2
    {
        get
        {
            var value = stringArray.ToArray();
            return value;
        }
    }

    public partial string[] CompliantCloneInSetter
    {
        get { return null; }
        set { stringArray = (string[])stringArray.Clone(); }
    }

    public string[] CloneInMethod()
    {
        return (string[])stringArray.Clone();
    }

}

static class Extensions
{
    extension(Extensions)
    {
        static List<int> Property => new int[1].ToList();   // Noncompliant
    }
}

class FieldKeyword
{
    List<int> Property
    {
        get => field.ToList();          // Noncompliant
        set => field = value.ToList();  // Compliant
    }
}

class NullCoalesceAssignment
{
    private string[] stringArray;
    private List<string> stringList;
    private static string[] staticStrings = new string[] { "a", "b", "c" };

    public string[] LazyInitializationWithCoalesceAssignment
    {
        get { return stringArray ??= (string[])staticStrings.Clone(); } // Compliant
    }

    public List<string> LazyInitializationListWithCoalesceAssignment
    {
        get { return stringList ??= new List<string>(staticStrings); } // Compliant
    }

    public string[] LazyInitializationArrow => stringArray ??= (string[])staticStrings.Clone(); // Compliant
}

class DictionaryTypes
{
    private Dictionary<int, string> dict = new();
    private SortedDictionary<int, string> sortedDict = new();
    private SortedList<int, string> sortedList = new();

    public Dictionary<int, string> DictProperty => new Dictionary<int, string>(dict);
//                                                 ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^ Noncompliant {{Refactor 'DictProperty' into a method, properties should not copy collections.}}

    public SortedDictionary<int, string> SortedDictProperty => new SortedDictionary<int, string>(sortedDict);
//                                                             ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^ Noncompliant {{Refactor 'SortedDictProperty' into a method, properties should not copy collections.}}

    public SortedList<int, string> SortedListProperty => new SortedList<int, string>(sortedList);
//                                                       ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^ Noncompliant {{Refactor 'SortedListProperty' into a method, properties should not copy collections.}}

    public Dictionary<int, string> DictPropertyWithCapacity => dict;                    // Compliant

    public SortedDictionary<int, string> SortedDictPropertyWithComparer => sortedDict;  // Compliant

    public SortedList<int, string> SortedListPropertyWithCapacity => sortedList;        // Compliant
}

class CollectionExpressionArguments
{
    private List<string> stringList = new();
    private HashSet<int> intSet = new();
    private Dictionary<int, string> dict = new();

    public List<string> CopyFromWithElement => [with(stringList)];                                      // Noncompliant NET-4961
    public HashSet<int> CopyWithComparerFromWithElement => [with(intSet, EqualityComparer<int>.Default)];  // Noncompliant NET-4961
    public Dictionary<int, string> DictionaryCopyFromWithElement
    {
        get { return [with(dict)]; }    // Noncompliant NET-4961
    }

    public List<string> CompliantWithCapacity => [with(capacity: 10)];
    public HashSet<int> CompliantWithComparer => [with(EqualityComparer<int>.Default)];
}

class CollectionExpressionArgumentsSortedTypes
{
    private SortedSet<int> sortedSet = new();
    private SortedDictionary<int, string> sortedDict = new();
    private SortedList<int, string> sortedList = new();

    public SortedSet<int> SortedSetCopyFromWithElement => [with(sortedSet)];                                                // Noncompliant NET-4961
    public SortedDictionary<int, string> SortedDictCopyFromWithElement => [with(sortedDict)];                               // Noncompliant NET-4961
    public SortedList<int, string> SortedListCopyWithComparerFromWithElement => [with(sortedList, Comparer<int>.Default)];  // Noncompliant NET-4961

    public SortedSet<int> CompliantSortedSetWithComparer => [with(Comparer<int>.Default)];
    public SortedList<int, string> CompliantSortedListWithCapacity => [with(capacity: 10)];
}

class CollectionExpressionArgumentsMixed
{
    private List<int> list = new();

    public List<int> CopyFromWithElementPlusElement => [with(list), 1];                                     // Noncompliant NET-4961
    public List<int> CopyFromWithElementPlusSpread => [with(list), ..list];                                 // Noncompliant NET-4961
}

class CollectionExpressionCopies
{
    private string[] stringArray = new string[10];
    private List<string> stringList = new();
    private string name = "name";

    public List<string> SpreadArrow => [..stringList];
//                                      ^^^^^^^^^^^^ Noncompliant {{Refactor 'SpreadArrow' into a method, properties should not copy collections.}}

    public string[] SpreadWithOtherElements => ["first", ..stringArray, "last"];    // Noncompliant NET-1677
    public List<string[]> ArrayAsElement => [stringArray];                          // Compliant, the array is referenced, not copied
    public string[] TwoSpreads => [..stringArray, ..stringList];                    // Noncompliant, reported once per collection expression

    public string[] Literals => ["a", "b"];                                         // Compliant
    public string[] StringElements => [name, name];                                 // Compliant, a string is not a copied collection
    public string[] ElementOfArray => [stringArray[0]];                             // Compliant
    public IEnumerable<string> ReturnsField => stringList;                          // Compliant
    public string[] SpreadInMethod() => [..stringArray];                            // Compliant, not a property
    public Func<string[]> SpreadInLambda => () => [..stringArray];                  // Compliant, lambda

    public string[] SpreadInSetter
    {
        get => null;
        set => stringArray = [..value];                                             // Compliant, setter
    }

    public string[] LazyInitialization
    {
        get { return stringArray ??= [..stringList]; }                              // Compliant, lazy initialization
    }
}

class CollectionExpressionNestedCopies
{
    private string[] stringArray = new string[10];
    private List<string> stringList = new();

    public string[] SpreadOfToArray => [..stringArray.ToArray()];                                         // Noncompliant, reported once
    public List<string> SpreadOfCopyConstructor => [..new List<string>(stringList)];                      // Noncompliant, reported once
    public string[] SpreadOfClone => [..(string[])stringArray.Clone()];                                   // Noncompliant, reported once
    public List<string> WithElementPlusSpreadOfToArray => [with(stringList), ..stringArray.ToArray()];    // Noncompliant, reported once
}
