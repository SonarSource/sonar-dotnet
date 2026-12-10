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

namespace SonarAnalyzer.Core.Semantics.Extensions;

public static class RefKindExtensions
{
    private static readonly ImmutableArray<RefKind> None = ImmutableArray.Create(RefKind.None);
    private static readonly ImmutableArray<RefKind> Ref = ImmutableArray.Create(RefKind.Ref);
    private static readonly ImmutableArray<RefKind> Out = ImmutableArray.Create(RefKind.Out);
    private static readonly ImmutableArray<RefKind> NoneRefOrIn = ImmutableArray.Create(RefKind.None, RefKind.Ref, RefKindEx.In);

    extension(RefKind parameterRefKind)
    {
        /// <summary>
        /// The ref kinds an argument can be written with on the call side (none, <c>ref</c>, <c>out</c> or <c>in</c>) to be passed to a parameter of this ref kind.
        /// On the call side, <c>in</c> is optional or can be <c>ref</c> instead. A <c>ref readonly</c> parameter also accepts <c>in</c>.
        /// </summary>
        public ImmutableArray<RefKind> AcceptedCallSideRefKinds =>
            parameterRefKind switch
            {
                RefKind.None => None,
                RefKind.Ref => Ref,
                RefKind.Out => Out,
                RefKindEx.In or RefKindEx.RefReadOnlyParameter => NoneRefOrIn,
                _ => ImmutableArray.Create(parameterRefKind),
            };
    }
}
