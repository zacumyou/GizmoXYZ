using System;
using Game;
using Game.Input;
using Game.Tools;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GizmoXYZ {
// Editor inspector shortcuts can consume the same chord before the mod action resolves.
// Read the registered bindings, not hard-coded keys, and consume only eligible commands.
internal static class EditorInput {
    private static int handledFrame = -1;
    internal static bool Poll(World world) {
        var tools = world.GetOrCreateSystemManaged<ToolSystem>();
        if (!Mod.Ready || !tools.actionMode.IsEditor()) return false;
        if (handledFrame == Time.frameCount) return true;
        var input = InputManager.instance;
        if (!Application.isFocused || input.hasInputFieldFocus || input.overlayActive) return false;
        var session = world.GetOrCreateSystemManaged<GizmoSession>();
        string command = null;
        if (session.Held) {
            if (Pressed("Cancel")) command = "cancel";
            else if (Pressed("Confirm")) command = "confirm";
            else if (Pressed("Rotate")) command = "rotate";
            else if (Pressed("Space")) command = "space";
            else if (!session.PickingReference && Pressed("Ground")) command = "ground";
        } else {
            if(MoveItInterop.Active(tools.activeTool)){
                if(Pressed("Duplicate")){session.Command("duplicate");handledFrame=Time.frameCount;return true;}
                if(Pressed("EditPanel")||Pressed("Edit")){session.Command("edit");handledFrame=Time.frameCount;return true;}
                return false;
            }
            if ((Pressed("EditPanel") || Pressed("Edit")) && session.BeginEditorSubObject()) { handledFrame=Time.frameCount;return true; }
            if (session.CanDuplicate(tools.selected) && Pressed("Duplicate")) command = "duplicate";
            else if (session.CanEdit(tools.selected) && (Pressed("EditPanel") || Pressed("Edit"))) command = "edit";
        }
        if (command == null) return session.EditorSubObject;
        handledFrame = Time.frameCount;
        Diagnostics.Event("editor.shortcut", command);
        session.Command(command);
        return true;
    }
    internal static bool Pressed(string name) {
        var action = Mod.Options.GetAction(name);
        if (action.WasPressedThisFrame()) return true;
        var keyboard = Keyboard.current;
        if (keyboard == null) return false;
        foreach (var binding in action.bindings) {
            if (!binding.isKeyboard || !binding.isSet) continue;
            var key = InputControlPath.TryFindControl<ButtonControl>(keyboard, binding.path);
            if (key == null || !key.wasPressedThisFrame) continue;
            bool valid = true, ctrl = false, shift = false, alt = false;
            foreach (var modifier in binding.modifiers) {
                var path = modifier.m_Path ?? "";
                var button = InputControlPath.TryFindControl<ButtonControl>(keyboard, path);
                if (button == null || !button.isPressed) { valid = false; break; }
                ctrl |= path.IndexOf("ctrl", StringComparison.OrdinalIgnoreCase) >= 0;
                shift |= path.IndexOf("shift", StringComparison.OrdinalIgnoreCase) >= 0;
                alt |= path.IndexOf("alt", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            if (valid && keyboard.ctrlKey.isPressed == ctrl && keyboard.shiftKey.isPressed == shift && keyboard.altKey.isPressed == alt) return true;
        }
        return false;
    }
}
}
