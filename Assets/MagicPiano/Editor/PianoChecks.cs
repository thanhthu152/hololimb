using System;
using UnityEditor;
using UnityEngine;

namespace HoloLimb.MagicPiano.Editor
{
    public static class PianoChecks
    {
        public static void Check(bool success, string description)
        {
            if (!success) throw new InvalidOperationException("Magic Piano check failed: " + description);
        }

        [MenuItem("Tools/HoloLimb/Check Magic Piano")]
        public static void Run()
        {
            var s = new PianoSession(new PracticeLevel(3, 2), 0, false, 10, .5f);
            int cue = s.Target;
            Check(s.Press(0, 10.25) == PianoSession.Hit.Retry && s.Target == cue, "retry keeps cue");
            Check(s.Press(cue, 11) == PianoSession.Hit.Correct, "first note");
            Check(s.Press(cue, 11.1) == PianoSession.Hit.Ignored, "feedback lockout");
            s.Pause(11.25);
            Check(!s.Tick(17) && s.Press(4, 17) == PianoSession.Hit.Ignored, "rest");
            s.Resume(19.25);
            Check(!s.Tick(19.49) && s.Tick(19.5), "resume delay");
            s.Pause(20);
            s.Resume(25);
            s.Press(s.Target, 26.5);
            Check(s.Complete && s.Correct == 2 && s.Incorrect == 1, "counts");
            Check(Math.Abs(s.Accuracy - 66.667) < .001 && s.MeanResponse == 1.5 && s.Duration == 3.5, "timing and accuracy");
            Check(s.CsvRow(0) == "1,2,2,1,66.7,1.500,3.500,2,Either", "invariant CSV");
            for (int d = 0; d < 3; d++)
            {
                int count = 5 * (d + 1);
                var exercise = new PianoSession(new PracticeLevel(3 + 2 * d, count), d, false, 0, .35f);
                int seen = 0;
                for (int i = 0; i < count; i++)
                {
                    exercise.Tick(i);
                    Check(exercise.Active(exercise.Target), "cue in range");
                    seen |= 1 << exercise.Target;
                    exercise.Press(exercise.Target, i + .5);
                }
                Check(exercise.Complete && exercise.Correct == count && exercise.Accuracy == 100, "level " + d);
                Check(seen == ((1 << exercise.KeyCount) - 1) << exercise.First, "all available notes used");
            }

            var finger = new PianoSession(new PracticeLevel(3, 5), 0, false, 0, .35f, PlayingHand.Left);
            Check(finger.RequestedTip == 2, "left middle finger");
            Check(finger.Press(3, .2, 7) == PianoSession.Hit.Retry && finger.Target == 3, "opposite hand");
            Check(finger.Press(3, .5, 2) == PianoSession.Hit.Correct && finger.Tick(1) && finger.RequestedTip == 3, "mirrored left hand");

            var touches = new PianoTouches(new TouchSettings());
            var high = new Vector3(0, .045f, 0);
            var low = new Vector3(0, .018f, 0);
            int Frame(double now, Vector3 p, bool valid = true)
            {
                touches.BeginFrame();
                touches.Observe(0, valid, p, 3);
                return touches.EndFrame(now);
            }
            Check(Frame(0, low) < 0 && Frame(.2, high) < 0 && Frame(.3, low) == 3, "downward crossing");
            Check(Frame(1, low) < 0 && Frame(2, low + Vector3.right * .044f) < 0, "hold and slide");
            Check(Frame(3, high) < 0 && Frame(4, low, false) < 0 && Frame(5, low) < 0, "tracking loss");
            Frame(6, high);
            Check(Frame(6.1, low) == 3 && Frame(6.13, high) < 0 && Frame(6.15, low) < 0, "debounce");
            touches.BeginFrame();
            for (int i = 0; i < 10; i++) touches.Observe(i, true, high, 4);
            touches.BeginFrame();
            for (int i = 0; i < 10; i++) touches.Observe(i, true, i == 9 ? low + Vector3.right * .044f : low, 4);
            Check(touches.EndFrame(7) == 4, "prefer target during simultaneous presses");
            Check(PianoKeyboard.KeyAt(new Vector3(.022f, .018f, 0), .0015f) < 0, "seam");
            for (int i = 0; i < 7; i++)
                Check(PianoKeyboard.KeyAt(new Vector3(PianoKeyboard.Centre(i), .02f, 0), .0015f) == i, "key " + i);
            var eyes = new Vector3(0, .38f, -.35f);
            var piano = new Pose(Vector3.up * .01f, Quaternion.Euler(0, 25, 0));
            Check(PianoTableScan.Fits(Pose.identity, new Vector2(.35f, .21f), piano, eyes, out float y)
                && Mathf.Abs(y) < .0001f, "rotated instrument fits table");
            Check(!PianoTableScan.Fits(Pose.identity, new Vector2(.2f, .09f), piano, eyes, out _), "reject overhang");
            Check(!PianoTableScan.Fits(new Pose(Vector3.down, Quaternion.identity), Vector2.one, piano, eyes, out _), "reject floor");
            Check(!PianoTableScan.Fits(new Pose(Vector3.zero, Quaternion.Euler(90, 0, 0)), Vector2.one, piano, eyes, out _), "reject wall");
            Debug.Log("Magic Piano logic checks passed.");
        }
    }
}
