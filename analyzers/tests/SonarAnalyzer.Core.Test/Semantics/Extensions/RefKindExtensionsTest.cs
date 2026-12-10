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

namespace SonarAnalyzer.Core.Test.Semantics.Extensions;

[TestClass]
public class RefKindExtensionsTest
{
    [TestMethod]
    [DataRow(RefKind.None, new[] { RefKind.None })]
    [DataRow(RefKind.Ref, new[] { RefKind.Ref })]
    [DataRow(RefKind.Out, new[] { RefKind.Out })]
    [DataRow(RefKindEx.In, new[] { RefKind.None, RefKind.Ref, RefKindEx.In })]                              // "in" is optional on the call side and "ref" can be used instead (C# 12+; before, "ref" cannot be passed to "in" and the call binds to a "ref" overload)
    [DataRow(RefKindEx.RefReadOnlyParameter, new[] { RefKind.None, RefKind.Ref, RefKindEx.In })]
    public void AcceptedCallSideRefKinds(RefKind parameterRefKind, RefKind[] expected) =>
        parameterRefKind.AcceptedCallSideRefKinds.Should().BeEquivalentTo(expected);

    [TestMethod]
    public void AcceptedCallSideRefKinds_Unknown() =>
        ((RefKind)42).AcceptedCallSideRefKinds.Should().BeEquivalentTo([(RefKind)42]);
}
