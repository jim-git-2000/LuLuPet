using System.Numerics;
using System.Runtime.InteropServices;

namespace LuluPet.Core.Animation;

public enum PetAction { Idle, Walk, Sleep, Happy, Eat, Drag, Angry, Surprised }
public enum PetPart { Body, LeftLeg, RightLeg, Blink, Chew, Bubble, UpperLid, LowerLid }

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

    public EyelidMask? Mask => Part switch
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
    private const int Hip = 421;
    private static readonly Vector2 Feet = new(256, Ground);
    private static readonly PetLayer Blink = new(PetPart.Blink, "blink.png", 0, 0, 176, 60);
    // The unmarked skin above and below the closed-eye line forms two moving eyelids.
    private static readonly PetLayer UpperLid = Blink with { Part = PetPart.UpperLid, Height = 29 };
    private static readonly PetLayer LowerLid = Blink with { Part = PetPart.LowerLid, Y = 44, Height = 16 };
    private static readonly PetLayer Chew = new(PetPart.Chew, "chew.png", 0, 0, 72, 32);
    private static readonly PetLayer Bubble = new(PetPart.Bubble, null, 0, 0, 72, 72);
    private static readonly PetMotion[] Clips = Enum.GetValues<PetAction>().Select(action => new PetMotion(action)).ToArray();

    private PetMotion(PetAction action)
    {
        Action = action;
        Duration = TimeSpan.FromSeconds(action switch
        {
            PetAction.Idle => 3.5,
            PetAction.Walk => 1,
            PetAction.Sleep => 3,
            PetAction.Eat => 2.5,
            _ => 2
        });
        var texture = action.ToString().ToLowerInvariant() + ".png";
        var body = new PetLayer(PetPart.Body, texture, 0, 0, Canvas, Canvas);
        Layers = Array.AsReadOnly<PetLayer>(action switch
        {
            PetAction.Idle => [body, LowerLid, UpperLid, Blink],
            PetAction.Sleep => [body, Bubble],
            PetAction.Eat => [body, LowerLid, UpperLid, Blink, Chew],
            // The shorts overlap the hip joint so no seam opens when one foot lifts.
            PetAction.Walk => [
                new(PetPart.LeftLeg, texture, 156, Hip - 5, 106, 54),
                new(PetPart.RightLeg, texture, 262, Hip - 5, 100, 54),
                body with { Height = Hip + 1 }
            ],
            _ => [body]
        });
    }

    public PetAction Action { get; }
    public TimeSpan Duration { get; }
    public IReadOnlyList<PetLayer> Layers { get; }
    public int SampleCount => (int)(Duration.TotalSeconds * SamplesPerSecond);

    public static PetMotion For(PetAction action) => Clips[(int)action];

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
        switch (Action)
        {
            case PetAction.Idle:
            case PetAction.Eat:
                var eating = Action == PetAction.Eat;
                var bite = eating ? 0.5f - 0.5f * MathF.Cos(5 * angle) : 0;
                var rise = eating ? 0.9f * wave - 1.25f * bite : 1.8f * wave;
                var body = Matrix3x2.CreateScale(1, 1 + rise / 340, Feet);
                if (layer.Part is PetPart.Blink or PetPart.UpperLid or PetPart.LowerLid)
                {
                    var amount = eating
                        ? Pulse(phase, 0.65f, 0.095f)
                        : MathF.Max(Pulse(phase, 0.29f, 0.037f), Pulse(phase, 0.79f, 0.037f));
                    var origin = Matrix3x2.CreateTranslation(168, 131 + layer.Y);
                    if (layer.Part == PetPart.Blink)
                        return new(origin * body, Math.Clamp(3 * amount - 2, 0, 1));

                    // Occlude the fixed irises from both sides before showing the closed-eye line.
                    var lower = layer.Part == PetPart.LowerLid;
                    var stretch = lower ? 0.46f + 1.4f * amount : 0.27f + 1.14f * amount;
                    var lid = Matrix3x2.CreateScale(1, stretch, new Vector2(0, lower ? layer.Height : 0));
                    return new(lid * origin * body, Math.Clamp(3.5f * amount, 0, 1));
                }

                if (layer.Part == PetPart.Chew)
                {
                    return new(Matrix3x2.CreateTranslation(220, 244) * body, bite);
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
                        * Matrix3x2.CreateTranslation(78 - 0.72f * radius, 381 - 0.70f * radius);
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

            case PetAction.Angry:
                return new(Matrix3x2.CreateRotation(0.005f * MathF.Sin(3 * angle), Feet)
                    * Matrix3x2.CreateScale(1, 1 + 0.002f * wave, Feet));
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
