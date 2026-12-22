using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>
    /// A figure's sizes in metres, from build and girth, as the baker works them out (FigureRig.Build). Every garment is cut
    /// to these, so an outfit never changes anybody's proportions. In the baker's space: forward is -Z.
    /// </summary>
    public sealed class Measures
    {
        public const float UpperArm = .29f, Forearm = .26f;
        public readonly bool Woman;
        /// <summary>U012: broader or narrower shoulders, longer or shorter legs (1 = the standard figure).</summary>
        public readonly float Shoulders = 1, Legs = 1;
        public readonly float Girth, HipY, ShoulderWidth, ShoulderY, Thigh, Shin, Arm, Depth, TrunkTop, TrunkBottom, Front, Mid, Neck, UpperLeg, LowerLeg, HipX;
        /// <summary>The limbs under the cloth: a man's are a little thinner than his sleeves and trousers, so these hang over them.</summary>
        public readonly float BareArm, BareThigh, BareShin;

        public Measures(bool woman, float girth, float shoulders = 1, float legs = 1)
        {
            float G(float k) => Mathf.Lerp(1, girth, k);
            Woman = woman; Girth = girth; Shoulders = shoulders; Legs = legs;
            HipY = (woman ? .93f : .95f) * legs;
            ShoulderWidth = (woman ? .37f : .47f) * G(.5f) * shoulders;
            ShoulderY = (woman ? 1.37f : 1.45f) + (woman ? .93f : .95f) * (legs - 1);
            Thigh = (woman ? .058f : .069f) * G(.6f);
            Shin = (woman ? .045f : .057f) * G(.4f);
            Arm = (woman ? .046f : .056f) * G(.5f);
            Depth = .6f * G(.8f);
            TrunkTop = ShoulderWidth * .43f;
            TrunkBottom = (woman ? .13f : .165f) * girth;
            Front = -TrunkTop * Depth * .98f;
            Mid = -(TrunkTop + TrunkBottom) * .5f * Depth;
            Neck = ShoulderY - HipY - .02f;
            UpperLeg = HipY * .5f;
            LowerLeg = HipY * .47f;
            HipX = .09f * G(.5f);
            BareArm = Arm * (woman ? 1 : .84f);
            BareThigh = Thigh * (woman ? 1 : .86f);
            BareShin = Shin * (woman ? 1 : .86f);
        }

        BodyShape shape;
        /// <summary>The surface clothes are laid on.</summary>
        public BodyShape Shape => shape ??= new BodyShape(this);
        /// <summary>The thigh at the hip, where it is thickest.</summary>
        public float ThighTop => Thigh * 1.16f;
    }
}
