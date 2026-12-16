// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.Xaml.Interactivity;

namespace ManagedUnitTests;

/// <summary>
/// A trigger that never fires by itself, to declare actions in markup and run them with <c>Execute</c> in the tests (unlike
/// <c>EventTriggerBehavior</c>, it is trim-safe).
/// </summary>
public sealed class ManualTrigger : Trigger
{
}