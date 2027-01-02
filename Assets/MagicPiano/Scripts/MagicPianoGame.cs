using UnityEngine;
using UnityEngine.SceneManagement;
using static HoloLimb.MagicPiano.PianoArt;

namespace HoloLimb.MagicPiano
{
    public sealed class MagicPianoGame : MonoBehaviour
    {
        [Header("Scene resources")]
        [SerializeField] Font font;
        [SerializeField] Shader finish;
        [Header("Practice")]
        public PracticeLevel easy = new PracticeLevel(3, 5);
        public PracticeLevel medium = new PracticeLevel(5, 10);
        public PracticeLevel hard = new PracticeLevel(7, 15);
        [Range(.2f, 1.5f)] public float successSeconds = .45f;
        public bool saveLocalCsv;
        public bool sound = true;
        [Range(0, .2f)] public float volume = .17f;
        [Header("Table pose in metres")]
        [Range(.22f, .55f)] public float forwardReach = .35f;
        [Range(.2f, .6f)] public float belowEyes = .38f;
        [Range(0, .02f)] public float fingertipPad = .008f;
        public TouchSettings touch = new TouchSettings();

        public enum Screen { Place, Adjust, Scan, Sample, Ready, Fingers, Playing, Rest, Results }
        public Screen State { get; private set; }
        public PianoSession Session { get; private set; }
        public int Difficulty { get; private set; }
        public Transform Instrument { get; private set; }

        PianoArt art;
        PianoView view;
        PianoKeyboard keyboard;
        PianoAudio audioBank;
        PianoPanel panel;
        PianoPlacement placement;
        readonly PianoTableScan scan = new PianoTableScan();
        PianoTouches touches;
        PianoScreens screens;
        double retryUntil, finishAt;
        bool retry;
        PracticeLevel Level => Difficulty == 0 ? easy : Difficulty == 1 ? medium : hard;
        static double Now => Time.unscaledTimeAsDouble;

        void Start()
        {
            art = new PianoArt(font, finish);
            view = new PianoView(art, transform, false);
            audioBank = new PianoAudio(gameObject);
            touches = new PianoTouches(touch);
        }

        void Build()
        {
            Instrument = Child(transform, "Instrument", Vector3.zero);
            placement = new PianoPlacement(Instrument, view.Camera, view.Desktop, forwardReach, belowEyes);
            keyboard = new PianoKeyboard(art, Instrument, view.Desktop);
            panel = new PianoPanel(art, Instrument, new Vector3(0, .076f, .137f), 44);
            view.Locate(art, Instrument, panel.Root);
            screens = new PianoScreens(panel, view.Desktop);
            Show(Screen.Place);
        }

        void LateUpdate()
        {
            if (panel == null)
            {
                if (!view.Ready) return;
                Build();
            }
            double now = Now;
            if (State == Screen.Scan && scan.Running)
            {
                if (scan.Poll(now, Instrument, view.Camera.transform.position, out float height))
                {
                    placement.AlignHeight(height);
                    Show(Screen.Place);
                }
                else if (!scan.Running) Refresh();
            }
            if (State == Screen.Sample)
            {
                if (placement.SampleTable(touch.hand, fingertipPad)) Show(Screen.Place);
                else screens.SetSampleProgress(placement.Progress);
            }
            if (State == Screen.Playing)
            {
                if (Session.Complete && now >= finishAt) Show(Screen.Results);
                else if (Session.Tick(now)) Refresh();
                if (retry && now >= retryUntil)
                {
                    retry = false;
                    Refresh();
                }
            }

            var action = view.Pointer(panel, out var ray, out bool clicked, out bool over);
            if (action == Choice.None)
                action = view.Shortcut(screens.Enter, screens.Escape, State == Screen.Playing || State == Screen.Rest || State == Screen.Results);
            if (action != Choice.None) Act(action);

            int hover = -1;
            if (State == Screen.Playing && action == Choice.None)
            {
                int key;
                if (view.Desktop)
                {
                    if (!over) hover = keyboard.Pick(ray);
                    key = clicked ? hover : view.KeyDown();
                }
                else key = touches.Read(Instrument, Session.Target, now, Session.RequestedTip);
                if (key >= 0) Strike(key, now);
            }
            keyboard.Draw(Session, State == Screen.Playing, hover, now, Time.unscaledDeltaTime);
        }

        void Strike(int key, double now)
        {
            var hit = Session.Press(key, now, view.Desktop ? -1 : touches.CandidateTip);
            if (hit == PianoSession.Hit.Ignored) return;
            retry = hit == PianoSession.Hit.Retry;
            retryUntil = now + 1.4;
            keyboard.Strike(key, retry ? Peach : Session.Free ? Mint : Green, now);
            if (sound) audioBank.Play(key, retry ? volume * .48f : volume);
            if (Session.Complete)
            {
                finishAt = now + successSeconds;
                if (saveLocalCsv) Session.SaveSummary(Difficulty);
            }
            Refresh();
        }

        void Show(Screen state)
        {
            if (State == Screen.Scan) scan.Stop();
            State = state;
            retry = false;
            touches.Reset();
            Refresh();
        }

        void Refresh() => screens.Draw(State, Session, Difficulty, Level, sound, retry, scan.Running);

        void Begin(bool free, PlayingHand fingerHand = PlayingHand.Either)
        {
            audioBank.Stop();
            Session = new PianoSession(Level, Difficulty, free, Now, successSeconds, fingerHand);
            Show(Screen.Playing);
        }

        void Act(Choice action)
        {
            switch (action)
            {
                case Choice.Menu:
                    enabled = false;
                    SceneManager.LoadScene("MainMenu");
                    return;
                case Choice.Sound:
                    sound = !sound;
                    if (!sound) audioBank.Stop();
                    Refresh();
                    return;
                case Choice.Place: Show(Screen.Place); return;
                case Choice.Adjust: Show(Screen.Adjust); return;
                case Choice.Centre: placement.Centre(); return;
                case Choice.Scan: scan.Start(Now); Show(Screen.Scan); return;
                case Choice.Sample: placement.BeginSample(); Show(Screen.Sample); return;
                case Choice.Left: placement.Adjust(Vector3.left * .01f, 0); return;
                case Choice.Right: placement.Adjust(Vector3.right * .01f, 0); return;
                case Choice.Nearer: placement.Adjust(Vector3.back * .01f, 0); return;
                case Choice.Farther: placement.Adjust(Vector3.forward * .01f, 0); return;
                case Choice.Up: placement.Adjust(Vector3.up * .005f, 0); return;
                case Choice.Down: placement.Adjust(Vector3.down * .005f, 0); return;
                case Choice.TurnLeft: placement.Adjust(Vector3.zero, -5); return;
                case Choice.TurnRight: placement.Adjust(Vector3.zero, 5); return;
                case Choice.Lock: Show(Session != null && Session.Paused ? Screen.Rest : Screen.Ready); return;
                case Choice.Easy:
                case Choice.Medium:
                case Choice.Hard:
                    Difficulty = (int)action - (int)Choice.Easy;
                    Refresh();
                    return;
                case Choice.Setup: Session = null; Show(Screen.Ready); return;
                case Choice.Start: Begin(false); return;
                case Choice.Fingers:
                    if (touch.hand == PlayingHand.Either) Show(Screen.Fingers);
                    else Begin(false, touch.hand);
                    return;
                case Choice.LeftHand: Begin(false, PlayingHand.Left); return;
                case Choice.RightHand: Begin(false, PlayingHand.Right); return;
                case Choice.Free: Begin(true); return;
                case Choice.Restart: Begin(Session.Free, Session.FingerHand); return;
                case Choice.Pause:
                    if (Session.Complete) return;
                    Session.Pause(Now);
                    audioBank.Stop();
                    Show(Screen.Rest);
                    return;
                case Choice.Resume: Session.Resume(Now); Show(Screen.Playing); return;
                case Choice.Finish: Session.Pause(Now); Show(Screen.Results); return;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && State == Screen.Playing) Act(Choice.Pause);
        }

        void OnDestroy()
        {
            scan.Stop();
            audioBank?.Dispose();
            art?.Dispose();
        }
    }
}
