using System.Numerics;
using System.Runtime.InteropServices;

namespace LuluPet.Core.Animation;

public enum PetCharacter { Lulu, Lumei }
public enum PetAction
{
    Idle, Walk, Sleep, Happy, Eat, Drag, Angry, Surprised,
    HeadPat, BellyPoke, Hug, Land, Stretch, Yawn, LookAround, Wave, Hop, Doze
}
public enum PetPart { Body, LeftLeg, RightLeg, Blink, Chew, Bubble, UpperLid, LowerLid, Hand }

public readonly record struct EyelidMask(int LeftEyeX, int RightEyeX, int Y, int RadiusX, int RadiusY);

// Regions are measured in pixels on the original texture. The first layer is furthest back.
public readonly record struct PetLayer(PetPart Part, string? Texture, int X, int Y, int Width, int Height)
{
    public bool IsExpression => Part is PetPart.Blink or PetPart.Chew or PetPart.UpperLid or PetPart.LowerLid;

    public (int Width, int Height) SourceSize => Part switch
    {
        PetPart.Blink or PetPart.UpperLid or PetPart.LowerLid => (176, 60),
        PetPart.Chew or PetPart.Bubble => (Width, Height),
        _ => (PetMotion.Canvas, PetMotion.Canvas)
    };

    public EyelidMask? CustomMask { get; init; }
    public EyelidMask? Mask => CustomMask ?? Part switch
    {
        PetPart.UpperLid => new(34, 142, 0, 35, Height),
        PetPart.LowerLid => new(34, 142, Height, 38, Height),
        _ => null
    };
}

[StructLayout(LayoutKind.Sequential)]
public readonly struct LayerPose(Matrix3x2 transform, float opacity = 1)
{
    public readonly Matrix3x2 Transform = transform;
    public readonly float Opacity = opacity;
}

/// <summary>One source of motion for DirectComposition, WPF and offline playback checks.</summary>
public sealed class PetMotion
{
    public const int Canvas = 512;
    public const int Ground = 464;
    public const int SamplesPerSecond = 60;
    private int Hip => Character == PetCharacter.Lumei ? 397 : 421;
    private static readonly Vector2 Feet = new(256, Ground);
    private static readonly PetLayer Blink = new(PetPart.Blink, "blink.png", 0, 0, 176, 60);
    // The unmarked skin above and below the closed-eye line forms two moving eyelids.
    private static readonly PetLayer UpperLid = Blink with { Part = PetPart.UpperLid, Height = 29 };
    private static readonly PetLayer LowerLid = Blink with { Part = PetPart.LowerLid, Y = 44, Height = 16 };
    private static readonly PetLayer Chew = new(PetPart.Chew, "chew.png", 0, 0, 72, 32);
    private static readonly PetLayer Bubble = new(PetPart.Bubble, null, 0, 0, 72, 72);
    private static readonly PetMotion[][] Clips = Enum.GetValues<PetCharacter>()
        .Select(character => Enum.GetValues<PetAction>().Select(action => new PetMotion(action, character)).ToArray()).ToArray();

    private PetMotion(PetAction action, PetCharacter character)
    {
        Character = character;
        Action = action;
        Duration = TimeSpan.FromSeconds(action switch
        {
            PetAction.Idle => 3.5,
            PetAction.Walk => 1,
            PetAction.Sleep => 3,
            PetAction.Land => 1.5,
            PetAction.Eat or PetAction.Wave => 2.5,
            _ => 2
        });
        var pose = action switch
        {
            PetAction.Hug or PetAction.Stretch or PetAction.Hop or PetAction.Wave => PetAction.Happy,
            PetAction.BellyPoke or PetAction.Yawn => PetAction.Surprised,
            PetAction.HeadPat or PetAction.Land or PetAction.LookAround or PetAction.Doze => PetAction.Idle,
            _ => action
        };
        var texture = (character == PetCharacter.Lumei ? "lumei/" : "") + pose.ToString().ToLowerInvariant() + ".png";
        var body = new PetLayer(PetPart.Body, texture, 0, 0, Canvas, Canvas);
        // Lumei has closer-set eyes and a lower brow line under the ruffled bonnet.
        var girl = character == PetCharacter.Lumei;
        var blink = girl ? Blink with
        {
            Texture = "lumei/blink.png", CustomMask = new EyelidMask(44, 133, 31, 31, 27)
        } : Blink;
        var upper = girl ? UpperLid with
        {
            Texture = blink.Texture, Height = 24, CustomMask = new EyelidMask(44, 133, 9, 27, 19)
        } : UpperLid;
        var lower = girl ? LowerLid with
        {
            Texture = blink.Texture, CustomMask = new EyelidMask(44, 133, 16, 28, 16)
        } : LowerLid;
        var chew = girl ? Chew with { Texture = "lumei/chew.png" } : Chew;
        // Align the cut with the gap between paw and bonnet, not the edge of the canvas.
        int wrist = girl ? 374 : 390;
        int handTop = girl ? 237 : 221;
        int handWidth = girl ? 24 : 44;
        Layers = Array.AsReadOnly<PetLayer>(action switch
        {
            PetAction.Idle or PetAction.HeadPat or PetAction.Doze or PetAction.Yawn => [body, lower, upper, blink],
            PetAction.Sleep => [body, Bubble],
            PetAction.Eat => [body, lower, upper, blink, chew],
            // The shorts overlap the hip joint so no seam opens when one foot lifts.
            PetAction.Walk => [
                new(PetPart.LeftLeg, texture, 156, Hip - 5, 106, Ground - Hip + 11),
                new(PetPart.RightLeg, texture, 262, Hip - 5, 100, Ground - Hip + 11),
                body with { Height = Hip + 1 }
            ],
            // A one-pixel overlap keeps the moving hand attached to the sleeve.
            PetAction.Wave => [
                new(PetPart.Hand, texture, wrist, handTop, handWidth, 89),
                body with { Width = wrist + 1 },
                new(PetPart.Body, texture, wrist, 0, handWidth, handTop)
            ],
            _ => [body]
        });
    }

    public PetCharacter Character { get; }
    public PetAction Action { get; }
    public TimeSpan Duration { get; }
    public IReadOnlyList<PetLayer> Layers { get; }
    public int SampleCount => (int)(Duration.TotalSeconds * SamplesPerSecond);

    public static PetMotion For(PetAction action, PetCharacter character = PetCharacter.Lulu) => Clips[(int)character][(int)action];

    public LayerPose Sample(PetLayer layer, TimeSpan elapsed)
    {
        var ticks = Math.Max(0, elapsed.Ticks) % Duration.Ticks;
        return SampleAt(layer, (float)((double)ticks / Duration.Ticks));
    }

    // The loop endpoint is implicit. Both renderers start the next cycle at phase zero.
    public LayerPose[] CreateTrack(PetLayer layer)
    {
        var samples = new LayerPose[SampleCount];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = SampleAt(layer, (float)i / samples.Length);
        }

        return samples;
    }

    private LayerPose SampleAt(PetLayer layer, float phase)
    {
        var angle = MathF.Tau * phase;
        var wave = MathF.Sin(angle);
        var ease = (1 - MathF.Cos(angle)) / 2;
        switch (Action)
        {
            case PetAction.HeadPat:
            case PetAction.Yawn:
            case PetAction.Doze:
            case PetAction.Idle:
            case PetAction.Eat:
                var eating = Action == PetAction.Eat;
                var bite = eating ? 0.5f - 0.5f * MathF.Cos(5 * angle) : 0;
                var rise = eating ? 0.9f * wave - 1.25f * bite : 1.8f * wave;
                var body = Action switch
                {
                    PetAction.HeadPat => Matrix3x2.CreateRotation(0.03f * wave, Feet)
                        * Matrix3x2.CreateScale(1, 1 - 0.018f * wave * wave, Feet),
                    PetAction.Doze => Matrix3x2.CreateRotation(-0.025f * ease, Feet)
                        * Matrix3x2.CreateScale(1, 1 - 0.06f * ease, Feet),
                    PetAction.Yawn => Matrix3x2.CreateScale(1, 1 + 0.032f * ease, Feet),
                    _ => Matrix3x2.CreateScale(1, 1 + rise / 340, Feet)
                };
                if (layer.Part is PetPart.Blink or PetPart.UpperLid or PetPart.LowerLid)
                {
                    var amount = eating
                        ? Pulse(phase, 0.65f, 0.095f)
                        : MathF.Max(Pulse(phase, 0.29f, 0.037f), Pulse(phase, 0.79f, 0.037f));
                    if (Action is PetAction.HeadPat or PetAction.Doze or PetAction.Yawn)
                        amount = Math.Min(1, 3 * ease);
                    var origin = Character == PetCharacter.Lumei
                        ? Matrix3x2.CreateTranslation(169, 141 + layer.Y)
                        : Matrix3x2.CreateTranslation(168, 131 + layer.Y);
                    if (layer.Part == PetPart.Blink)
                        return new(origin * body, Math.Clamp(3 * amount - 2, 0, 1));

                    // Occlude the fixed irises from both sides before showing the closed-eye line.
                    var lower = layer.Part == PetPart.LowerLid;
                    var stretch = lower ? 0.46f + 1.4f * amount : 0.27f + 1.14f * amount;
                    var lid = Matrix3x2.CreateScale(1, stretch, new Vector2(0, lower ? layer.Height : 0));
                    var opacity = Math.Clamp(3.5f * amount, 0, 1);
                    if (Character == PetCharacter.Lumei)
                        opacity *= 1 - Math.Clamp(5 * amount - 4, 0, 1);
                    return new(lid * origin * body, opacity);
                }

                if (layer.Part == PetPart.Chew)
                {
                    var mouth = Character == PetCharacter.Lumei
                        ? Matrix3x2.CreateTranslation(221, 224)
                        : Matrix3x2.CreateTranslation(220, 244);
                    // Keep the small tongue from blending with the closed smile for most of a bite.
                    var open = Character == PetCharacter.Lumei ? Math.Clamp(4 * bite - 1.5f, 0, 1) : bite;
                    return new(mouth * body, open);
                }

                return new(body);

            case PetAction.Sleep:
                var breath = Matrix3x2.CreateScale(1, 1 + 0.009f * wave, Feet);
                if (layer.Part == PetPart.Bubble)
                {
                    // Keep the point touching the snout fixed in the breathing body's coordinates.
                    var radius = 22 + 9 * wave;
                    var bubble = Matrix3x2.CreateTranslation(-36, -36)
                        * Matrix3x2.CreateScale(radius / 31)
                        * Matrix3x2.CreateTranslation((Character == PetCharacter.Lumei ? 81 : 78) - 0.72f * radius,
                            (Character == PetCharacter.Lumei ? 407 : 381) - 0.70f * radius);
                    return new(bubble * breath);
                }

                return new(breath);

            case PetAction.Walk:
                var bob = -2.4f * wave * wave;
                if (layer.Part == PetPart.Body)
                {
                    return new(Matrix3x2.CreateTranslation(0, bob));
                }

                var side = layer.Part == PetPart.LeftLeg ? 1 : -1;
                var reach = 7 * side * wave;
                var lift = 9 * MathF.Max(0, side * MathF.Cos(angle));
                // The stance foot stays on the ground while the opposite leg swings forward.
                var leg = new Matrix3x2(1, 0, reach / (Ground - Hip),
                    1 - (lift + bob) / (Ground - Hip), 0, 0);
                return new(Matrix3x2.CreateTranslation(layer.X, layer.Y - Hip) * leg
                    * Matrix3x2.CreateTranslation(0, Hip + bob));

            case PetAction.Land:
                var squash = Pulse(phase, 0.19f, 0.19f);
                return new(Matrix3x2.CreateScale(1 + 0.012f * squash, 1 - 0.018f * squash, Feet)
                    * Matrix3x2.CreateTranslation(0, -9 * Pulse(phase, 0.48f, 0.22f) - 4 * Pulse(phase, 0.81f, 0.12f)));
            case PetAction.BellyPoke:
                return new(Matrix3x2.CreateScale(1 + 0.04f * wave * ease, 1 - 0.024f * wave * ease, Feet)
                    * Matrix3x2.CreateTranslation(5 * MathF.Sin(angle * 3) * ease, 0));
            case PetAction.Hug:
                return new(Matrix3x2.CreateScale(1 + 0.04f * ease, 1 + 0.025f * ease, Feet)
                    * Matrix3x2.CreateRotation(0.03f * wave, Feet));
            case PetAction.Stretch:
                return new(Matrix3x2.CreateScale(1 - 0.045f * ease, 1 + 0.068f * ease, Feet));
            case PetAction.LookAround:
                return new(new Matrix3x2(1 - 0.05f * wave * wave, 0, -0.042f * wave, 1,
                    12.8f * wave * wave + Ground * 0.042f * wave, 0));
            case PetAction.Wave:
                var lean = Matrix3x2.CreateRotation(-0.052f * ease, Feet);
                var gesture = layer.Part == PetPart.Hand
                    ? new Matrix3x2(1, 0.29f * MathF.Sin(angle * 3), 0, 1, 0, 0)
                    : Matrix3x2.Identity;
                return new(gesture * Matrix3x2.CreateTranslation(layer.X, layer.Y) * lean);
            case PetAction.Hop:
                return new(Matrix3x2.CreateTranslation(0, -25 * wave * wave));
            case PetAction.Angry:
                return new(Matrix3x2.CreateRotation(0.005f * MathF.Sin(3 * angle), Feet)
                    * Matrix3x2.CreateScale(1, 1 - 0.012f * wave * wave, Feet)
                    * Matrix3x2.CreateTranslation(0, -6 * wave * wave));
            case PetAction.Drag:
                return new(Matrix3x2.CreateRotation(2.4f * MathF.PI / 180 * wave, new Vector2(256, 94)));
            case PetAction.Happy:
                return new(Matrix3x2.CreateRotation(0.65f * MathF.PI / 180 * wave, new Vector2(256, 430))
                    * Matrix3x2.CreateTranslation(0, -7 * wave * wave));
            case PetAction.Surprised:
                return new(Matrix3x2.CreateTranslation(0, -2 * (1 - MathF.Cos(angle))));
            default:
                throw new InvalidOperationException("Unknown pet motion.");
        }
    }

    private static float Pulse(float phase, float center, float width)
    {
        var distance = MathF.Abs(phase - center) / width;
        var t = Math.Clamp((1 - distance) / 0.75f, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
