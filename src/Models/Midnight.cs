namespace Pawstep {
internal sealed partial class Sculpt {
    internal static readonly ModelSpec Midnight = new ModelSpec(
        "Midnight", "月牙黑貓", (r, pose, neutral) => r.CatBody(pose, neutral),
        // Fur, stripes, socks, inner ears, bell, collar, pupils, iris, highlights, blush, outline, stars
        colors: new[]{0x37344e,0x242239,0xfff1d6,0xf68991,0xffb937,0x31bfae,0x141124,0xffce51,0xffffff,0xf68b8d,0x201c31,0xffc442},
        cursorColors: new[]{0x29283D,0x1D1C30,0x444259,0x151629,0x100F21,0xFFC94F},
        crescent: true);
}
}
