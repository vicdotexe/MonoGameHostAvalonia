using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GameImpl.Components;

public sealed class ModelInstance
{
    public Model Model;
    public Transform Transform = new();
    private Matrix[] _boneAbs;

    public ModelInstance(Model model)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
        _boneAbs = new Matrix[Model.Bones.Count];
        Model.CopyAbsoluteBoneTransformsTo(_boneAbs);
    }

    public void Draw(Matrix view, Matrix proj)
    {
        var worldRoot = Transform.ToWorld();

        Model.CopyAbsoluteBoneTransformsTo(_boneAbs);
        foreach (var mesh in Model.Meshes)
        {
            foreach (var effect in mesh.Effects)
            {
                if (effect is BasicEffect be)
                {
                    be.World = _boneAbs[mesh.ParentBone.Index] * worldRoot;
                    be.View = view;
                    be.Projection = proj;

                    be.EnableDefaultLighting();
                    be.PreferPerPixelLighting = true;
                    be.SpecularPower = 32f;
                }
                else if (effect is IEffectMatrices mats)
                {
                    mats.World = _boneAbs[mesh.ParentBone.Index] * worldRoot;
                    mats.View = view;
                    mats.Projection = proj;
                }
            }
            mesh.Draw();
        }
    }
}