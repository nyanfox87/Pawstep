namespace Pawstep {
internal sealed partial class Sculpt {
    internal static readonly ModelSpec Snow = new ModelSpec(
        "Snow", "雪白虎斑", (r, pose, neutral) => r.CatBody(pose, neutral),
        // Fur, stripes, socks, inner ears, bell, collar, pupils, iris, highlights, blush, outline, stars
        colors: new[]{0xfff7e8,0xa4a0b3,0xfffbf2,0xfa929b,0xfdb933,0x2cafab,0x1b192b,0x31708c,0xffffff,0xfa858c,0x302941,0xffc442},
        cursorColors: new[]{0xFBF4E9,0xBDBAC4,0xFFFFFF,0x8F8CA3,0x343044,0x29526A},
        crescent: false);
}
}
