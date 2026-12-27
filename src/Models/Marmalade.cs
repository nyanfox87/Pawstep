namespace Pawstep {
internal sealed partial class Sculpt {
    internal static readonly ModelSpec Marmalade = new ModelSpec(
        "Marmalade", "蜜橘虎斑", (r, pose, neutral) => r.CatBody(pose, neutral),
        // Fur, stripes, socks, inner ears, bell, collar, pupils, iris, highlights, blush, outline, stars
        colors: new[]{0xff9d50,0xbb522c,0xfff1d8,0xf98988,0xffc236,0x209c94,0x2d1e28,0x492630,0xffffff,0xfa7672,0x4a2830,0xffc442},
        cursorColors: new[]{0xFFA75A,0xDB692F,0xFFD385,0xBD502D,0x562C31,0x3D2330},
        crescent: false);
}
}
