using System;
using System.Collections.Generic;
using MixedReality.Toolkit;
using UnityEngine;
using UnityEngine.XR;

namespace HoloLimb.MagicPiano
{
    public enum PlayingHand { Either, Left, Right }

    [Serializable]
    public sealed class TouchSettings
    {
        public PlayingHand hand = PlayingHand.Either;
        [Tooltip("Trigger height above the unpressed key in millimetres.")]
        [Range(-5, 15)] public float pressHeight = 4;
        [Tooltip("Lift needed above the trigger plane before another strike, in millimetres.")]
        [Range(4, 25)] public float releaseTravel = 10;
        [Tooltip("Inactive area on either side of a seam in millimetres.")]
        [Range(0, 6)] public float edgeMargin = 1.5f;
        [Range(.05f, .4f)] public float debounceSeconds = .14f;
    }

    public sealed class PianoTouches
    {
        static readonly TrackedHandJoint[] Tips = {
            TrackedHandJoint.ThumbTip, TrackedHandJoint.IndexTip, TrackedHandJoint.MiddleTip,
            TrackedHandJoint.RingTip, TrackedHandJoint.LittleTip
        };
        readonly bool[] armed = new bool[10];
        readonly TouchSettings settings;
        double availableAt;
        int candidate;
        public int CandidateTip { get; private set; }
        float bestDistance;

        public PianoTouches(TouchSettings settings) { this.settings = settings; }

        public void Reset()
        {
            Array.Clear(armed, 0, armed.Length);
            availableAt = 0;
        }

        public void BeginFrame()
        {
            candidate = CandidateTip = -1;
            bestDistance = float.MaxValue;
        }

        // All tips must cross from above. Consume even a suppressed crossing, so a held
        // finger, lateral slide, or low tracking reacquisition cannot generate a new hit.
        public void Observe(int tip, bool valid, Vector3 local, int target, int requestedTip = -1)
        {
            if (!valid)
            {
                armed[tip] = false;
                return;
            }
            float trigger = PianoKeyboard.Surface + settings.pressHeight * .001f;
            if (local.y >= trigger + settings.releaseTravel * .001f) armed[tip] = true;
            if (!armed[tip] || local.y > trigger) return;
            armed[tip] = false;
            if (local.y < -.012f) return;
            int key = PianoKeyboard.KeyAt(local, settings.edgeMargin * .001f);
            if (key < 0) return;
            // Resolve simultaneous contacts to one note. Prefer the cue, then the nearest centre.
            float distance = Mathf.Abs(local.x - PianoKeyboard.Centre(key)) - (key == target ? 1f : 0f);
            if (tip == requestedTip) distance -= .5f;
            if (distance >= bestDistance) return;
            candidate = key;
            CandidateTip = tip;
            bestDistance = distance;
        }

        public int EndFrame(double now)
        {
            if (candidate < 0 || now < availableAt) return -1;
            availableAt = now + settings.debounceSeconds;
            return candidate;
        }

        public int Read(Transform keyboard, int target, double now, int requestedTip)
        {
            var hands = XRSubsystemHelpers.HandsAggregator;
            BeginFrame();
            // The aggregator returns a cached joint list in TrackedHandJoint order.
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                bool allowed = settings.hand != (left ? PlayingHand.Right : PlayingHand.Left);
                XRNode node = left ? XRNode.LeftHand : XRNode.RightHand;
                IReadOnlyList<HandJointPose> joints = null;
                bool valid = allowed && hands != null && hands.TryGetEntireHand(node, out joints);
                for (int finger = 0; finger < Tips.Length; finger++)
                {
                    Vector3 local = valid ? keyboard.InverseTransformPoint(joints[(int)Tips[finger]].Position) : default;
                    Observe(side * 5 + finger, valid, local, target, requestedTip);
                }
            }
            return EndFrame(now);
        }
    }
}
