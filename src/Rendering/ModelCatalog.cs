using System;

namespace Pawstep {
// A model owns its appearance and chooses the rig that draws each pose.
// The tray, cursor builder and exporter all follow the same model order.
internal sealed class ModelSpec {
    internal readonly string Key, Name;
    internal readonly bool Biped, Crescent;
    internal readonly int[] Colors, CursorColors;
    internal readonly Action<Sculpt, Pose3D, bool> Draw;
    internal readonly Func<int, double, int> Light;
    internal readonly int Outline;

    internal ModelSpec(string key, string name, Action<Sculpt, Pose3D, bool> draw,
        int[] colors = null, int[] cursorColors = null, bool crescent = false,
        bool biped = false, Func<int, double, int> light = null, int outline = 0) {
        Key = key;
        Name = name;
        Draw = draw;
        Colors = colors;
        CursorColors = cursorColors;
        Crescent = crescent;
        Biped = biped;
        Light = light;
        Outline = outline;
    }
}

internal static class Catalog {
    internal static readonly ModelSpec[] All = {
        Sculpt.Midnight, Sculpt.Marmalade, Sculpt.Snow, Sculpt.FoxGirl
    };
    internal static readonly string[] Names = Array.ConvertAll(All, model => model.Name);
    internal static readonly int Default = IdOf(Sculpt.FoxGirl);
    internal static int IdOf(ModelSpec model) {
        int index = Array.IndexOf(All, model);
        if (index < 0) throw new ArgumentException("Unregistered model " + model.Key);
        return index;
    }
}
}
