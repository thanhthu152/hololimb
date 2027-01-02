using MixedReality.Toolkit;
using UnityEngine;
using UnityEngine.XR;

namespace HoloLimb.MagicPiano
{
    public sealed class PianoPlacement
    {
        readonly Transform root, head;
        readonly bool desktop;
        readonly float reach, drop;
        Vector3 initial, sample;
        Quaternion forward;
        float angle;
        Vector3 adjustment;
        float stable;
        XRNode samplingHand;
        public float Progress => Mathf.Clamp01(stable / 1.25f);

        public PianoPlacement(Transform root, Camera camera, bool desktop, float reach, float drop)
        {
            this.root = root;
            head = camera.transform;
            this.desktop = desktop;
            this.reach = reach;
            this.drop = drop;
            Centre();
        }

        // The entire instrument and panel share this world pose. Never parent to the HMD.
        public void Centre()
        {
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude < .01f) flat = Vector3.forward;
            forward = desktop ? Quaternion.identity : Quaternion.LookRotation(flat);
            initial = desktop ? Vector3.zero : head.position + flat.normalized * reach - Vector3.up * drop;
            angle = 0;
            adjustment = Vector3.zero;
            Apply();
        }

        public void Adjust(Vector3 offset, float yaw)
        {
            adjustment += offset;
            float limit = desktop ? .04f : .20f;
            adjustment.x = Mathf.Clamp(adjustment.x, -limit, limit);
            adjustment.y = Mathf.Clamp(adjustment.y, -limit, limit);
            adjustment.z = Mathf.Clamp(adjustment.z, -limit, limit);
            angle = Mathf.Clamp(angle + yaw, -45, 45);
            Apply();
        }

        void Apply()
        {
            root.SetPositionAndRotation(initial + forward * adjustment, forward * Quaternion.Euler(0, angle, 0));
        }

        public void AlignHeight(float height)
        {
            initial.y = height;
            adjustment.y = 0;
            Apply();
        }

        public void BeginSample() { stable = 0; }

        // A seated player rests one index pad on the intended centre. The joint is above
        // the contact patch. Reject points near the face, on the floor, or outside reach.
        public bool SampleTable(PlayingHand hand, float padOffset)
        {
            var hands = XRSubsystemHelpers.HandsAggregator;
            if (hands != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    if ((i == 0 && hand == PlayingHand.Right) || (i == 1 && hand == PlayingHand.Left)) continue;
                    XRNode side = i == 0 ? XRNode.LeftHand : XRNode.RightHand;
                    if (!hands.TryGetJoint(TrackedHandJoint.IndexTip, side, out var joint)) continue;
                    Vector3 delta = joint.Position - head.position;
                    Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
                    if (delta.y > -.14f || delta.y < -.68f || flat.magnitude < .18f || flat.magnitude > .66f
                        || Vector3.Dot(flat, head.forward) < .04f) continue;
                    if (stable == 0 || samplingHand != side || (joint.Position - sample).sqrMagnitude > .000144f)
                    {
                        sample = joint.Position;
                        samplingHand = side;
                        stable = 0;
                    }
                    stable += Mathf.Min(.06f, Time.unscaledDeltaTime);
                    if (Progress < 1) return false;
                    initial = sample - Vector3.up * padOffset;
                    adjustment = Vector3.zero;
                    Apply();
                    return true;
                }
            }
            stable = 0;
            return false;
        }
    }
}
