using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

using MonoGame.Host;

namespace GameImpl.Components;

public sealed class FpsCamera(IMouse mouse, IKeyboard keyboard)
{
    public Transform Transform { get; } = new();

    public float MoveSpeed { get; set; } = 6f;
    public float LookSpeed { get; set; } = 0.0035f;

    public Matrix View { get; private set; }
    public Matrix Projection { get; private set; }

    private MouseState _prevMouse;
    private bool _mouseLookActive;

    public void SetProjection(float aspectRatio, float fovDeg = 60f, float near = 0.1f, float far = 2000f)
    {
        Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(fovDeg), aspectRatio, near, far);
    }

    public void Update(GameTime time)
    {
        float dt = (float)time.ElapsedGameTime.TotalSeconds;

        KeyboardState kb = keyboard.GetState();
        MouseState ms = mouse.GetState();

        float yaw = Transform.Rotation.Y;
        float pitch = Transform.Rotation.X;

        // look
        if (ms.RightButton is ButtonState.Pressed)
        {
            if (_mouseLookActive)
            {
                float dx = ms.X - _prevMouse.X;
                float dy = ms.Y - _prevMouse.Y;

                yaw -= dx * LookSpeed;
                pitch -= dy * LookSpeed;
                pitch = MathHelper.Clamp(pitch, -1.5f, 1.5f);

                Transform.Rotation = new Vector3(pitch, yaw, Transform.Rotation.Z);
            }
            else
            {
                _mouseLookActive = true;
            }
        }
        else
        {
            _mouseLookActive = false;
        }

        // move
        float speed = MoveSpeed;
        if (kb.IsKeyDown(Keys.LeftShift)) speed *= 2.0f;
        if (kb.IsKeyDown(Keys.LeftControl)) speed *= 0.35f;

        Vector3 forward = Vector3.Normalize(new Vector3(
            (float)Math.Sin(yaw) * (float)Math.Cos(pitch),
            (float)Math.Sin(pitch),
            (float)Math.Cos(yaw) * (float)Math.Cos(pitch)));

        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.Up));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

        Vector3 vel = Vector3.Zero;
        if (kb.IsKeyDown(Keys.W)) vel += forward;
        if (kb.IsKeyDown(Keys.S)) vel -= forward;
        if (kb.IsKeyDown(Keys.A)) vel -= right;
        if (kb.IsKeyDown(Keys.D)) vel += right;
        if (kb.IsKeyDown(Keys.Space)) vel += up;
        if (kb.IsKeyDown(Keys.C)) vel -= up;

        if (vel != Vector3.Zero) vel.Normalize();
        Transform.Position += vel * speed * dt;

        View = Matrix.CreateLookAt(Transform.Position, Transform.Position + forward, Vector3.Up);

        _prevMouse = ms;
    }
}