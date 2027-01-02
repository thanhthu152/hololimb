using System;
using System.Collections.Generic;
using MixedReality.Toolkit;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

namespace HoloLimb.MagicPiano
{
    // One opt-in scan of the existing OpenXR plane provider. Do not start a second
    // XR session, consume another manager's change stream, or add a mesh observer.
    public sealed class PianoTableScan
    {
        readonly List<XRPlaneSubsystem> providers = new List<XRPlaneSubsystem>();
        XRPlaneSubsystem provider;
        PlaneDetectionMode priorMode;
        double nextPoll, timeout;
        public bool Running => provider != null;

        public void Start(double now)
        {
            SubsystemManager.GetSubsystems(providers);
            foreach (var planes in providers)
            {
                if (planes.running || !planes.subsystemDescriptor.supportsHorizontalPlaneDetection) continue;
                try
                {
                    priorMode = planes.requestedPlaneDetectionMode;
                    provider = planes;
                    planes.requestedPlaneDetectionMode = PlaneDetectionMode.Horizontal;
                    planes.Start();
                    timeout = now + 6;
                    nextPoll = now + .25;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("No table scan available. " + ex.Message);
                    Stop();
                }
                break;
            }
        }

        public bool Poll(double now, Transform piano, Vector3 eyes, out float height)
        {
            height = 0;
            if (!Running || now < nextPoll) return false;
            if (now >= timeout || !provider.running)
            {
                Stop();
                return false;
            }
            nextPoll = now + .25;
            try
            {
                using (var changes = provider.GetChanges(Allocator.Temp))
                {
                    foreach (var p in changes.added)
                        if (Match(p, piano, eyes, out height)) return true;
                    foreach (var p in changes.updated)
                        if (Match(p, piano, eyes, out height)) return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Table scan stopped. " + ex.Message);
                Stop();
            }
            return false;
        }

        static bool Match(BoundedPlane plane, Transform piano, Vector3 eyes, out float height)
        {
            height = 0;
            if (plane.trackingState != TrackingState.Tracking || plane.classification != PlaneClassification.Table)
                return false;
            var pose = PlayspaceUtilities.TransformPose(plane.pose);
            pose.position += pose.rotation * new Vector3(plane.center.x, 0, plane.center.y);
            return Fits(pose, plane.extents, new Pose(piano.position, piano.rotation), eyes, out height);
        }

        // Test the whole rotated footprint against the finite tabletop, not an infinite plane.
        public static bool Fits(Pose table, Vector2 extent, Pose piano, Vector3 eyes, out float height)
        {
            height = 0;
            if (Vector3.Dot(table.up, Vector3.up) < .996f) return false;
            float offset = Vector3.Dot(table.position - piano.position, table.up) / table.up.y;
            height = piano.position.y + offset;
            float drop = eyes.y - height;
            if (drop < .16f || drop > .62f) return false;
            var inv = Quaternion.Inverse(table.rotation);
            Vector3 local = inv * (piano.position + Vector3.up * offset - table.position);
            Vector3 halfWidth = inv * piano.right * .175f;
            Vector3 halfDepth = inv * piano.forward * .078f;
            return Mathf.Abs(local.x) + Mathf.Abs(halfWidth.x) + Mathf.Abs(halfDepth.x) <= extent.x
                && Mathf.Abs(local.z) + Mathf.Abs(halfWidth.z) + Mathf.Abs(halfDepth.z) <= extent.y;
        }

        public void Stop()
        {
            if (!Running) return;
            try
            {
                if (provider.running) provider.Stop();
                provider.requestedPlaneDetectionMode = priorMode;
            }
            catch (Exception ex) { Debug.LogWarning("Plane provider unavailable. " + ex.Message); }
            finally { provider = null; }
        }
    }
}
