using LuluPet.Core.Animation;

namespace LuluPet.Core.Behavior;

public static class PetInteractions
{
    public static readonly TimeSpan Hold = TimeSpan.FromMilliseconds(800);
    public const double DragThreshold = 4;

    public static PetAction? Hit(double x, double y, double width, double height, bool mirrored)
    {
        if (width <= 0 || height <= 0) return null;
        x = (mirrored ? width - x : x) * PetMotion.Canvas / width;
        y = y * PetMotion.Canvas / height;
        if (x is >= 105 and <= 407 && y is >= 12 and < 222) return PetAction.HeadPat;
        if (x is >= 166 and <= 346 && y is >= 298 and <= 416) return PetAction.BellyPoke;
        return null;
    }

    private static readonly PetAction[] Tricks = [PetAction.Stretch, PetAction.Yawn, PetAction.LookAround,
        PetAction.Wave, PetAction.Hop, PetAction.Doze];

    public static PetAction NextTrick(PetAction? last, IPetRandom random)
    {
        var skip = last.HasValue ? Array.IndexOf(Tricks, last.Value) : -1;
        var index = random.NextInt(0, Tricks.Length - (skip >= 0 ? 1 : 0));
        return Tricks[skip >= 0 && index >= skip ? index + 1 : index];
    }
}
