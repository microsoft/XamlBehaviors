// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System.ComponentModel;
using Microsoft.Xaml.Interactivity.Design.Properties;
using Microsoft.VisualStudio.DesignTools.Extensibility;
using Microsoft.VisualStudio.DesignTools.Extensibility.Metadata;
using Microsoft.VisualStudio.DesignTools.Extensibility.PropertyEditing;
using Editors = Microsoft.VisualStudio.DesignTools.Extensibility.PropertyEditing.Editors;

[assembly: ProvideMetadata(typeof(Microsoft.Xaml.Interactivity.Design.MetadataTableProvider))]

namespace Microsoft.Xaml.Interactivity.Design;

partial class MetadataTableProvider : IProvideAttributeTable
{
    private AttributeTableBuilder _attributeTableBuilder;

    public AttributeTable AttributeTable
    {
        get
        {
            if (_attributeTableBuilder == null)
            {
                _attributeTableBuilder = new AttributeTableBuilder();
            }

            #region IncrementalUpdateBehavior
            AddAttributes(Targets.IncrementalUpdateBehavior, new DescriptionAttribute(Resources.Description_IncrementalUpdateBehavior));

            AddAttributes(Targets.IncrementalUpdateBehavior, "Phase",
                new DescriptionAttribute(Resources.Description_IncrementalUpdateBehavior_Phase),
                new CategoryAttribute(Resources.Category_Common_Properties));
            #endregion

            #region EventTriggerBehavior
            AddAttributes(Targets.EventTriggerBehavior, new DescriptionAttribute(Resources.Description_EventTriggerBehavior));

            AddAttributes(Targets.EventTriggerBehavior, "EventName",
                new DescriptionAttribute(Resources.Description_EventTriggerBehavior_EventName),
                CreateEditorAttribute<Editors.EventPickerPropertyValueEditor>(),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.EventTriggerBehavior, "SourceObject",
                new DescriptionAttribute(Resources.Description_EventTriggerBehavior_SourceObject),
                CreateEditorAttribute<Editors.ElementBindingPickerPropertyValueEditor>(),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.EventTriggerBehavior, "Actions",
                new DescriptionAttribute(Resources.Description_EventTriggerBehavior_Actions));
            #endregion

            #region Event triggers
            AddEventTriggerAttributes(Targets.CheckedTriggerBehavior, Resources.Description_CheckedTriggerBehavior);
            AddEventTriggerAttributes(Targets.ClickTriggerBehavior, Resources.Description_ClickTriggerBehavior);
            AddEventTriggerAttributes(Targets.GotFocusTriggerBehavior, Resources.Description_GotFocusTriggerBehavior);
            AddEventTriggerAttributes(Targets.ImageFailedTriggerBehavior, Resources.Description_ImageFailedTriggerBehavior);
            AddEventTriggerAttributes(Targets.ImageOpenedTriggerBehavior, Resources.Description_ImageOpenedTriggerBehavior);
            AddEventTriggerAttributes(Targets.ItemClickTriggerBehavior, Resources.Description_ItemClickTriggerBehavior);
            AddAttributes(Targets.ItemClickTriggerBehavior, "UseClickedItem",
                new DescriptionAttribute(Resources.Description_ItemClickTriggerBehavior_UseClickedItem),
                new CategoryAttribute(Resources.Category_Common_Properties));
            AddEventTriggerAttributes(Targets.KeyboardAcceleratorInvokedTriggerBehavior, Resources.Description_KeyboardAcceleratorInvokedTriggerBehavior);
            AddEventTriggerAttributes(Targets.LoadedTriggerBehavior, Resources.Description_LoadedTriggerBehavior);
            AddEventTriggerAttributes(Targets.LostFocusTriggerBehavior, Resources.Description_LostFocusTriggerBehavior);
            AddEventTriggerAttributes(Targets.ManipulationCompletedTriggerBehavior, Resources.Description_ManipulationCompletedTriggerBehavior);
            AddEventTriggerAttributes(Targets.ManipulationStartedTriggerBehavior, Resources.Description_ManipulationStartedTriggerBehavior);
            AddEventTriggerAttributes(Targets.PointerCanceledTriggerBehavior, Resources.Description_PointerCanceledTriggerBehavior);
            AddEventTriggerAttributes(Targets.PointerCaptureLostTriggerBehavior, Resources.Description_PointerCaptureLostTriggerBehavior);
            AddEventTriggerAttributes(Targets.PointerEnteredTriggerBehavior, Resources.Description_PointerEnteredTriggerBehavior);
            AddEventTriggerAttributes(Targets.PointerExitedTriggerBehavior, Resources.Description_PointerExitedTriggerBehavior);
            AddEventTriggerAttributes(Targets.PointerMovedTriggerBehavior, Resources.Description_PointerMovedTriggerBehavior);
            AddEventTriggerAttributes(Targets.PointerPressedTriggerBehavior, Resources.Description_PointerPressedTriggerBehavior);
            AddEventTriggerAttributes(Targets.QuerySubmittedTriggerBehavior, Resources.Description_QuerySubmittedTriggerBehavior);
            AddEventTriggerAttributes(Targets.SelectionChangedTriggerBehavior, Resources.Description_SelectionChangedTriggerBehavior);
            AddEventTriggerAttributes(Targets.SizeChangedTriggerBehavior, Resources.Description_SizeChangedTriggerBehavior);
            AddEventTriggerAttributes(Targets.SuggestionChosenTriggerBehavior, Resources.Description_SuggestionChosenTriggerBehavior);
            AddAttributes(Targets.SuggestionChosenTriggerBehavior, "UseSelectedItem",
                new DescriptionAttribute(Resources.Description_SuggestionChosenTriggerBehavior_UseSelectedItem),
                new CategoryAttribute(Resources.Category_Common_Properties));
            AddEventTriggerAttributes(Targets.TappedTriggerBehavior, Resources.Description_TappedTriggerBehavior);
            AddEventTriggerAttributes(Targets.UncheckedTriggerBehavior, Resources.Description_UncheckedTriggerBehavior);
            AddEventTriggerAttributes(Targets.UnloadedTriggerBehavior, Resources.Description_UnloadedTriggerBehavior);
            #endregion

            #region DataTriggerBehavior
            AddAttributes(Targets.DataTriggerBehavior, new DefaultBindingPropertyAttribute("Binding"));

            AddAttributes(Targets.DataTriggerBehavior, "Binding",
                new DescriptionAttribute(Resources.Description_DataTriggerBehavior_Binding),
                CreateEditorAttribute<Editors.PropertyBindingPickerPropertyValueEditor>(),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.DataTriggerBehavior, "ComparisonCondition",
                new DescriptionAttribute(Resources.Description_DataTriggerBehavior_ComparisonCondition),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.DataTriggerBehavior, "Value",
                new DescriptionAttribute(Resources.Description_DataTriggerBehavior_Value),
                new CategoryAttribute(Resources.Category_Common_Properties),
                new TypeConverterAttribute(typeof(StringConverter)));

            AddAttributes(Targets.DataTriggerBehavior, "Actions",
                new DescriptionAttribute(Resources.Description_DataTriggerBehavior_Actions));
            #endregion

            #region ChangePropertyAction
            AddAttributes(Targets.ChangePropertyAction, new DescriptionAttribute(Resources.Description_ChangePropertyAction));

            AddAttributes(Targets.ChangePropertyAction, "PropertyName",
                CreateEditorAttribute<Editors.PropertyPickerPropertyValueEditor>(),
                new CategoryAttribute(Resources.Category_Common_Properties),
                new DescriptionAttribute(Resources.Description_ChangePropertyAction_PropertyName));

            AddAttributes(Targets.ChangePropertyAction, "TargetObject",
                new DescriptionAttribute(Resources.Description_ChangePropertyAction_TargetObject),
                CreateEditorAttribute<Editors.ElementBindingPickerPropertyValueEditor>(),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.ChangePropertyAction, "Value",
                new DescriptionAttribute(Resources.Description_ChangePropertyAction_Value),
                new CategoryAttribute(Resources.Category_Common_Properties),
                new BrowsableAttribute(false));

            #endregion ChangePropertyAction

            #region ChangeDependencyPropertyAction
            AddAttributes(Targets.ChangeDependencyPropertyAction, new DescriptionAttribute(Resources.Description_ChangeDependencyPropertyAction));

            AddAttributes(Targets.ChangeDependencyPropertyAction, "DependencyProperty",
                new BrowsableAttribute(false));

            AddAttributes(Targets.ChangeDependencyPropertyAction, "TargetObject",
                new DescriptionAttribute(Resources.Description_ChangeDependencyPropertyAction_TargetObject),
                CreateEditorAttribute<Editors.ElementBindingPickerPropertyValueEditor>(),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.ChangeDependencyPropertyAction, "Value",
                new DescriptionAttribute(Resources.Description_ChangeDependencyPropertyAction_Value),
                new CategoryAttribute(Resources.Category_Common_Properties),
                new BrowsableAttribute(false));
            #endregion ChangeDependencyPropertyAction

            #region InvokeCommandAction
            AddAttributes(Targets.InvokeCommandAction,
                new DescriptionAttribute(Resources.Description_InvokeCommandAction),
                new DefaultBindingPropertyAttribute("Command"));

            AddAttributes(Targets.InvokeCommandAction, "Command",
                new CategoryAttribute(Resources.Category_Common_Properties),
                CreateEditorAttribute<Editors.PropertyBindingPickerPropertyValueEditor>(),
                new DescriptionAttribute(Resources.Description_InvokeCommandAction_Command));

            AddAttributes(Targets.InvokeCommandAction, "CommandParameter",
                new TypeConverterAttribute(typeof(StringConverter)),
                new CategoryAttribute(Resources.Category_Common_Properties),
                new DescriptionAttribute(Resources.Description_InvokeCommandAction_CommandParameter),
                new EditorBrowsableAttribute(EditorBrowsableState.Advanced));

            AddAttributes(Targets.InvokeCommandAction, "InputConverter",
                new CategoryAttribute(Resources.Category_Common_Properties),
                new DescriptionAttribute(Resources.Description_InvokeCommandAction_InputConverter),
                new EditorBrowsableAttribute(EditorBrowsableState.Advanced));

            AddAttributes(Targets.InvokeCommandAction, "InputConverterParameter",
                new TypeConverterAttribute(typeof(StringConverter)),
                new CategoryAttribute(Resources.Category_Common_Properties),
                new DescriptionAttribute(Resources.Description_InvokeCommandAction_InputConverterParameter),
                new EditorBrowsableAttribute(EditorBrowsableState.Advanced));

            AddAttributes(Targets.InvokeCommandAction, "InputConverterLanguage",
                new CategoryAttribute(Resources.Category_Common_Properties),
                new DescriptionAttribute(Resources.Description_InvokeCommandAction_InputConverterLanguage),
                new TypeConverterAttribute(typeof(CultureInfoNamesConverter)),
                new EditorBrowsableAttribute(EditorBrowsableState.Advanced));
            #endregion

            #region ControlStoryboardAction
            AddAttributes(Targets.ControlStoryboardAction, new DescriptionAttribute(Resources.Description_ControlStoryboardAction));

            AddAttributes(Targets.ControlStoryboardAction, "ControlStoryboardOption",
                new DescriptionAttribute(Resources.Description_ControlStoryboardAction_ControlStoryboardOption),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.ControlStoryboardAction, "Storyboard",
                new DescriptionAttribute(Resources.Description_ControlStoryboardAction_Storyboard),
                new CategoryAttribute(Resources.Category_Common_Properties),
                CreateEditorAttribute<Editors.StoryboardPickerPropertyValueEditor>(),
                new TypeConverterAttribute(typeof(TypeConverter)));
            #endregion

            #region GotoStateAction
            AddAttributes(Targets.GoToStateAction, new DescriptionAttribute(Resources.Description_GoToStateAction));

            AddAttributes(Targets.GoToStateAction, "StateName",
                CreateEditorAttribute<Editors.StatePickerPropertyValueEditor>(),
                new DescriptionAttribute(Resources.Description_GoToStateAction_StateName),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.GoToStateAction, "UseTransitions",
                new DescriptionAttribute(Resources.Description_GoToStateAction_UseTransitions),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.GoToStateAction, "TargetObject",
                new CategoryAttribute(Resources.Category_Common_Properties),
                new DescriptionAttribute(Resources.Description_GoToStateAction_TargetObject),
                CreateEditorAttribute<Editors.ElementBindingPickerPropertyValueEditor>());
            #endregion

            #region NavigateToPageAction
            AddAttributes(Targets.NavigateToPageAction, new DescriptionAttribute(Resources.Description_NavigateToPageAction));

            AddAttributes(Targets.NavigateToPageAction, "TargetPage",
                CreateEditorAttribute<Editors.PagePickerPropertyValueEditor>(),
                new DescriptionAttribute(Resources.Description_NavigateToPageAction_TargetPage),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.NavigateToPageAction, "Parameter",
                new DescriptionAttribute(Resources.Description_NavigateToPageAction_Parameter),
                new CategoryAttribute(Resources.Category_Common_Properties),
                new TypeConverterAttribute(typeof(StringConverter)));
            #endregion

            #region PlaySoundAction
            AddAttributes(Targets.PlaySoundAction, new DescriptionAttribute(Resources.Description_PlaySoundAction));

            AddAttributes(Targets.PlaySoundAction, "Source",
                CreateEditorAttribute<Editors.UriPropertyValueEditor>(),
                new DescriptionAttribute(Resources.Description_PlaySoundAction_Source),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.PlaySoundAction, "Volume",
                new NumberRangesAttribute(0, 0, 1, 1, canBeAuto: false),
                new NumberIncrementsAttribute(0.001, 0.01, 0.1),
                new DescriptionAttribute(Resources.Description_PlaySoundAction_Volume),
                new CategoryAttribute(Resources.Category_Common_Properties));
            #endregion

            #region CallMethodAction
            PropertyOrder order = PropertyOrder.Default;

            AddAttributes(Targets.CallMethodAction, new DescriptionAttribute(Resources.Description_CallMethodAction),
                new DefaultBindingPropertyAttribute("TargetObject"));

            AddAttributes(Targets.CallMethodAction, "TargetObject",
                new PropertyOrderAttribute(order = PropertyOrder.CreateAfter(order)),
                new DescriptionAttribute(Resources.Description_CallMethodAction_TargetObject),
                CreateEditorAttribute<Editors.ElementBindingPickerPropertyValueEditor>(),
                new CategoryAttribute(Resources.Category_Common_Properties));

            AddAttributes(Targets.CallMethodAction, "MethodName",
                new PropertyOrderAttribute(order = PropertyOrder.CreateAfter(order)),
                new DescriptionAttribute(Resources.Description_CallMethodAction_MethodName),
                new CategoryAttribute(Resources.Category_Common_Properties));
            #endregion

            #region Collections
            AddAttributes(Targets.ActionCollection, new CategoryAttribute(Resources.Category_Name_Actions));
            AddAttributes(Targets.BehaviorCollection, new ToolboxBrowsableAttribute(false));
            #endregion

            return _attributeTableBuilder.CreateTable();
        }
    }

    private void AddEventTriggerAttributes(string target, string description)
    {
        AddAttributes(target, new DescriptionAttribute(description));

        AddAttributes(target, "Actions",
            new DescriptionAttribute(Resources.Description_EventTrigger_Actions));
    }

    private static EditorAttribute CreateEditorAttribute<T>() where T : PropertyValueEditor
    {
        return PropertyValueEditor.CreateEditorAttribute(typeof(T));
    }
}