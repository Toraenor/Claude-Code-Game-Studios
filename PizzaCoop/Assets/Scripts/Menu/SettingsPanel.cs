using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The Settings screen (design/ux/alpha-player-flow.md section 3), shared by the main menu and the pause menu:
/// master, music and SFX volume, reduce effects, fullscreen, and Back. Changes apply and save immediately through
/// <see cref="GameSettings"/>.
/// </summary>
public static class SettingsPanel
{
    /// <summary>Builds the panel inside <paramref name="parent"/> (centred) and fills <paramref name="nav"/> with its rows.</summary>
    /// <param name="onResetProgress">When set, a RESET PROGRESS row is added (story 019); it should ask for a confirmation.</param>
    public static VisualElement Build(VisualElement parent, UiNav nav, Action onBack, Action onResetProgress = null)
    {
        VisualElement face = UiTheme.MakePanel(parent, out VisualElement holder, 900f);
        holder.style.alignSelf = Align.Center;
        face.style.alignItems = Align.Center;
        face.style.paddingTop = 28f * UiTheme.Scale;
        VisualElement title = UiTheme.OutlinedText(face, "SETTINGS", UiTheme.H1Size, UiTheme.Accent, true, 3f, TextAnchor.MiddleCenter);
        title.style.marginBottom = 24f * UiTheme.Scale;

        nav.AddSlider(face, "Master volume", () => GameSettings.Master, v => GameSettings.Master = v);
        nav.AddSlider(face, "Music volume", () => GameSettings.Music, v => GameSettings.Music = v);
        nav.AddSlider(face, "Sound effects", () => GameSettings.Sfx, v => GameSettings.Sfx = v);
        nav.AddToggle(face, "Reduce effects", () => GameSettings.ReduceEffects, v => GameSettings.ReduceEffects = v);
        if (Application.platform != RuntimePlatform.WebGLPlayer)
            nav.AddToggle(face, "Fullscreen", () => GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
        if (onResetProgress != null) nav.AddButton(face, "RESET PROGRESS", onResetProgress, false, 520f);
        UiItem back = nav.AddButton(face, "BACK", onBack, true, 420f);
        Label hint = UiTheme.Text(face, "Reduce effects turns off screen shake, hit-stop and bouncing menus.", UiTheme.SmallSize, UiTheme.DisabledText, false, TextAnchor.MiddleCenter);
        hint.style.marginTop = 4f * UiTheme.Scale;
        nav.Back = onBack;
        nav.FocusFirst();
        return holder;
    }
}
