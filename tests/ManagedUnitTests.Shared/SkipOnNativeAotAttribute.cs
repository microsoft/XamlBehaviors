// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System;
#if NET8_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ManagedUnitTests;

/// <summary>
/// Skips a test when the tests are run as a Native AOT executable. Use it on tests of the types that are not AOT-safe (the ones marked
/// with <see cref="System.Diagnostics.CodeAnalysis.RequiresUnreferencedCodeAttribute"/>, like <c>EventTriggerBehavior</c>,
/// <c>ChangePropertyAction</c>, <c>CallMethodAction</c> and <c>DataTriggerBehavior</c>), and always state the reason.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class SkipOnNativeAotAttribute : ConditionBaseAttribute
{
    public SkipOnNativeAotAttribute(string reason)
        : base(ConditionMode.Exclude)
    {
        this.IgnoreMessage = "Not supported on Native AOT: " + reason;
    }

    public override string GroupName => nameof(SkipOnNativeAotAttribute);

    public override bool IsConditionMet
    {
        get
        {
#if NET8_0_OR_GREATER
            return !RuntimeFeature.IsDynamicCodeSupported;
#else
            return false;
#endif
        }
    }
}
