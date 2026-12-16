// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;

namespace ManagedUnitTests;

[TestClass]
[OSCondition(OperatingSystems.Windows)]
public class ResourceHelperTest
{
    // Every string of the en-us resources that the library reads, with the number of arguments that the code formats it with. A string
    // that is read but missing from the resources doesn't throw, it is an empty string, so the exception messages would silently be empty.
    private static readonly (string Name, int ArgumentCount)[] Resources =
    [
        ("CallMethodActionValidMethodNotFoundExceptionMessage", 2),
        ("CannotAttachBehaviorMultipleTimesExceptionMessage", 0),
        ("ChangePropertyActionCannotFindPropertyNameExceptionMessage", 2),
        ("ChangePropertyActionCannotSetValueExceptionMessage", 3),
        ("ChangeDependencyPropertyActionCannotSetValueExceptionMessage", 2),
        ("ChangePropertyActionPropertyIsReadOnlyExceptionMessage", 2),
        ("GoToStateActionTargetHasNoStateGroups", 1),
        ("InvalidLeftOperand", 2),
        ("InvalidOperands", 3),
        ("InvalidRightOperand", 2),
        ("DuplicateBehaviorInCollectionExceptionMessage", 0),
        ("InvalidAssociatedObjectExceptionMessage", 2),
        ("NonActionAddedToActionCollectionExceptionMessage", 0),
        ("NonBehaviorAddedToBehaviorCollectionExceptionMessage", 0)
    ];

    [UITestMethod]
    public void GetString_EveryResource_NotEmptyAndFormattable()
    {
        foreach ((string name, int argumentCount) in Resources)
        {
            string value = ResourceHelper.GetString(name);

            Assert.IsFalse(string.IsNullOrWhiteSpace(value), $"The resource {name} is missing or empty.");

            // Formatting with exactly the arguments of the code throws FormatException for a placeholder that is out of range
            object[] arguments = new object[argumentCount];
            Array.Fill(arguments, "argument");

            Assert.IsNotNull(string.Format(CultureInfo.InvariantCulture, value, arguments), $"The resource {name} can't be formatted.");
        }
    }
}