using UnityEngine;
using UnityEngine.UI;
using static HoloLimb.MagicPiano.PianoArt;
using Screen = HoloLimb.MagicPiano.MagicPianoGame.Screen;

namespace HoloLimb.MagicPiano
{
    public sealed class PianoScreens
    {
        static readonly string[] FingerNames = { "thumb", "index finger", "middle finger", "ring finger", "little finger" };
        readonly PianoPanel panel;
        readonly bool desktop;
        Image progress;
        public Choice Enter { get; private set; }
        public Choice Escape { get; private set; }

        public PianoScreens(PianoPanel panel, bool desktop)
        {
            this.panel = panel;
            this.desktop = desktop;
        }

        public void Draw(Screen state, PianoSession session, int difficulty, PracticeLevel level, bool sound, bool retry, bool scanning)
        {
            panel.Begin();
            Enter = Choice.None;
            Escape = Choice.Menu;
            if (state != Screen.Adjust && state != Screen.Results)
            {
                if (state == Screen.Playing) panel.Header(sound, Choice.Pause, "Pause");
                else panel.Header(sound, Choice.Menu, "Menu");
            }
            switch (state)
            {
                case Screen.Place:
                    panel.Label("Set up your piano", 0, 9, 314, 19, White);
                    panel.Label(desktop ? "Adjust the position or lock it here to begin." :
                        "Look at a button and hold to choose.", 0, -13, 318, 12, Soft);
                    if (desktop)
                    {
                        panel.Button(Choice.Adjust, "Adjust position", -84, -44, 150);
                        panel.Button(Choice.Lock, "Lock position", 80, -44, 158, true);
                    }
                    else
                    {
                        panel.Button(Choice.Scan, "Find table", -109, -44, 100);
                        panel.Button(Choice.Adjust, "Adjust", -8, -44, 86);
                        panel.Button(Choice.Lock, "Lock position", 101, -44, 116, true);
                    }
                    Enter = Choice.Lock;
                    break;
                case Screen.Scan:
                    panel.Label(scanning ? "Looking for a tabletop" : "No tabletop found", 0, 10, 326, 16, White);
                    panel.Label(scanning ? "Look down at the table, or set it by touch." :
                        "Set the centre with a finger or adjust by hand.", 0, -11, 326, 12, Soft);
                    panel.Button(Choice.Sample, "Set by touch", -84, -44, 150, true);
                    panel.Button(Choice.Adjust, "Adjust position", 80, -44, 158);
                    break;
                case Screen.Sample:
                    panel.Label("Rest one index finger on the table", 0, 10, 326, 16, White);
                    panel.Label("Hold still at the centre of your piano.", 0, -11, 326, 12, Soft);
                    panel.Box(-58, -43, 192, 7, 3.5f, Slate);
                    progress = panel.Box(-154, -43, 1, 7, 3.5f, Green);
                    panel.Button(Choice.Place, "Cancel", 107, -43, 103);
                    Escape = Choice.Place;
                    break;
                case Screen.Adjust:
                    panel.Label("Align with the tabletop", 0, 53, 300, 15, White);
                    panel.Button(Choice.Left, "Left", -121, 20, 74);
                    panel.Button(Choice.Right, "Right", -40, 20, 74);
                    panel.Button(Choice.Nearer, "Closer", 41, 20, 74);
                    panel.Button(Choice.Farther, "Farther", 122, 20, 74);
                    panel.Button(Choice.Up, "Raise", -121, -15, 74);
                    panel.Button(Choice.Down, "Lower", -40, -15, 74);
                    panel.Button(Choice.TurnLeft, "Turn left", 41, -15, 74);
                    panel.Button(Choice.TurnRight, "Turn right", 122, -15, 74);
                    panel.Button(Choice.Centre, "Reset", -121, -50, 74, false, 26);
                    panel.Button(Choice.Place, "Back", -40, -50, 74, false, 26);
                    panel.Button(Choice.Lock, "Lock position", 81, -50, 155, true, 26);
                    Enter = Choice.Lock;
                    Escape = Choice.Place;
                    break;
                case Screen.Ready:
                    panel.Button(Choice.Easy, "Easy", -109, 4, 100, difficulty == 0);
                    panel.Button(Choice.Medium, "Medium", 0, 4, 100, difficulty == 1);
                    panel.Button(Choice.Hard, "Hard", 109, 4, 100, difficulty == 2);
                    panel.Button(Choice.Place, "Move", -132, -40, 54, false, 32, 12);
                    panel.Button(Choice.Free, "Free play", -64, -40, 68, false, 32, 12);
                    panel.Button(Choice.Fingers, "Fingers", 9, -40, 64, false, 32, 12);
                    panel.Button(Choice.Start, "Practice  ·  " + level.notes + (level.notes == 1 ? " note" : " notes"), 104, -40, 110, true, 32, 11);
                    Enter = Choice.Start;
                    Escape = Choice.Place;
                    break;
                case Screen.Fingers:
                    panel.Label("Choose one hand", 0, 10, 308, 18, White);
                    panel.Label(desktop ? "Follow the finger cues. The laptop checks notes only." :
                        "Match the finger and the turquoise key.", 0, -12, 326, 11.5f, Soft);
                    panel.Button(Choice.Setup, "Back", -128, -43, 62);
                    panel.Button(Choice.LeftHand, "Left hand", -29, -43, 118, true);
                    panel.Button(Choice.RightHand, "Right hand", 99, -43, 118, true);
                    Escape = Choice.Setup;
                    break;
                case Screen.Playing:
                    Play(session, retry);
                    Escape = Choice.Pause;
                    break;
                case Screen.Rest:
                    panel.Label("Take a break", -82, 4, 158, 18, White);
                    panel.Button(Choice.Resume, "Resume", 84, 3, 150, true);
                    panel.Button(Choice.Place, "Move piano", -109, -40, 100);
                    panel.Button(Choice.Setup, "Exercises", 0, -40, 100);
                    panel.Button(Choice.Restart, "Restart", 109, -40, 100);
                    Enter = Escape = Choice.Resume;
                    break;
                case Screen.Results:
                    Results(session);
                    Enter = Choice.Restart;
                    break;
            }
            panel.End();
        }

        public void SetSampleProgress(float amount)
        {
            float width = Mathf.Max(1, amount * 192);
            Size(progress, -154 + width / 2, -43, width, 7);
        }

        void Play(PianoSession s, bool retry)
        {
            if (s.Free)
            {
                panel.Label("Free play", 0, 5, 308, 19, Mint);
                panel.Label(desktop ? "Click a key or use A S D F G H J." : "Touch any key with a fingertip.", 0, -15, 312, 12, Soft);
                panel.Label(s.Correct + " notes played", -81, -45, 154, 13, White);
                panel.Button(Choice.Finish, "Finish", 83, -44, 150, true, 28);
                Enter = Choice.Finish;
                return;
            }

            bool good = s.Target < 0;
            string prompt = good ? "Well played!" : "Play " + PianoSession.Notes[s.Target];
            string help = good ? (s.Complete ? "Practice complete" : "Lift your finger") :
                retry ? "Try the turquoise key again" :
                desktop ? "Click the turquoise key or press " + PianoSession.Shortcuts[s.Target] :
                "Touch the turquoise key";
            if (s.RequestedTip >= 0)
            {
                string finger = s.FingerHand.ToString().ToLowerInvariant() + " " + FingerNames[s.RequestedTip % 5];
                help = (retry ? "Try again with your " : "Use your ") + finger;
                if (desktop && !retry) help += "  ·  Press " + PianoSession.Shortcuts[s.Target];
            }
            panel.Label(prompt, -47, 2, 222, 23, good ? Green : Mint, TextAnchor.MiddleLeft);
            panel.Label(s.Correct + " / " + s.Count, 104, 2, 106, 19, White, TextAnchor.MiddleRight);
            panel.Label(help, 0, -23, 316, 13, retry ? Peach : Soft, TextAnchor.MiddleLeft);
            float step = 320f / s.Count;
            for (int i = 0; i < s.Count; i++)
                panel.Box(-160 + step * (i + .5f), -47, step - 3, 8, 4,
                    i < s.Correct ? Green : i == s.Correct ? Mint : Slate);
        }

        void Results(PianoSession s)
        {
            panel.Logo(-144, 48);
            panel.Label(s.Free ? "Free play complete" : "Practice complete", -30, 48, 184, 17, Green, TextAnchor.MiddleLeft);
            panel.Label("Total  " + s.Duration.ToString("0.0") + " s", 100, 48, 114, 13, White, TextAnchor.MiddleRight);
            panel.Box(0, 29, 318, .8f, .4f, Slate);
            if (s.Free)
                panel.Label(s.Correct + " notes played", 0, 4, 308, 19, White);
            else
            {
                Metric(-119, s.Correct + " / " + s.Count, "Correct reps");
                Metric(-39, s.Incorrect.ToString(), "Incorrect");
                Metric(40, s.Accuracy.ToString("0.#") + "%", "Accuracy");
                Metric(119, s.MeanResponse.ToString("0.00") + " s", "Avg. response");
            }
            panel.Button(Choice.Menu, "Menu", -109, -43, 100);
            panel.Button(Choice.Setup, "Exercises", 0, -43, 100);
            panel.Button(Choice.Restart, "Replay", 109, -43, 100, true);
        }

        void Metric(float x, string value, string name)
        {
            panel.Label(value, x, 11, 76, 15, White);
            panel.Label(name, x, -10, 76, 10, Soft);
        }
    }
}
