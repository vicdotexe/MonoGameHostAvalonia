using Microsoft.Xna.Framework;

namespace GameImpl.Components;

public sealed class Transform
{
    public Vector3 Position = Vector3.Zero;
    public Vector3 Rotation = Vector3.Zero; // Yaw(Y), Pitch(X), Roll(Z)
    public Vector3 Scale = Vector3.One;

    public Transform? Parent { get; set; }

    public Matrix ToWorld()
    {
        var local = Matrix.CreateScale(Scale)
                 * Matrix.CreateFromYawPitchRoll(Rotation.Y, Rotation.X, Rotation.Z)
                 * Matrix.CreateTranslation(Position);
        if (Parent is null)
            return local;
        return local * Parent.ToWorld();
    }
}