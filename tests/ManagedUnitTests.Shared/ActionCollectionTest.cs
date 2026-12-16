// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;

namespace ManagedUnitTests;

[TestClass]
[OSCondition(OperatingSystems.Windows)]
public class ActionCollectionTest
{
    [UITestMethod]
    public void Constructor_DefaultConstructor_SetsVolumeCorrectly()
    {
        PlaySoundAction playSoundAction = new();
        Assert.AreEqual(0.5, playSoundAction.Volume, "Volume should be initialized to 0.5");
    }

    [UITestMethod]
    public void Invoke_RelativeSource_Invokes()
    {
        PlaySoundAction playSoundAction = new()
        {
            Source = "foo.wav"
        };
        bool result = (bool)playSoundAction.Execute(TestUtilities.GetPopupSender(), null);
        Assert.IsTrue(result);
    }

    [UITestMethod]
    public void Invoke_AbsoluteSource_Invokes()
    {
        PlaySoundAction playSoundAction = new()
        {
            Source = "ms-appx:///foo.wav"
        };
        bool result = (bool)playSoundAction.Execute(TestUtilities.GetPopupSender(), null);
        Assert.IsTrue(result);
    }

    [UITestMethod]
    public void Invoke_InvalidSource_ReturnsFalse()
    {
        PlaySoundAction playSoundAction = new();

        Assert.IsFalse((bool)playSoundAction.Execute(null, null),
            "PlaySoundAction.Execute should return false with a null source path.");
    }
}