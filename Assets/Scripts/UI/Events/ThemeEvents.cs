using UnityEngine;

namespace UIToolkitDemo
{
    /// <summary>A seasonal or portrait/landscape theme was selected.</summary>
    public struct ThemeChangedEvent       { public string ThemeName; }

    /// <summary>The active theme camera changed; listeners should update their camera reference.</summary>
    public struct ThemeCameraUpdatedEvent { public Camera ActiveCamera; }
}
