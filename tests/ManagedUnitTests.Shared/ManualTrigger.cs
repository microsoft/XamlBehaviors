// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using Microsoft.Xaml.Interactivity;

namespace ManagedUnitTests;

/// <summary>
/// A trigger that never fires by itself, to declare actions in markup and run them with <c>Execute</c> in the tests (unlike
/// <c>EventTriggerBehavior</c>, it is trim-safe).
/// </summary>
public sealed class ManualTrigger : Trigger
{
}
