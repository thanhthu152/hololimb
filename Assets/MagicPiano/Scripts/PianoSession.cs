using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace HoloLimb.MagicPiano
{
    [Serializable]
    public sealed class PracticeLevel
    {
        [Range(1, 7)] public int activeKeys;
        [Range(1, 24)] public int notes;

        public PracticeLevel(int activeKeys, int notes)
        {
            this.activeKeys = activeKeys;
            this.notes = notes;
        }
    }

    // Times use the caller's monotonic clock, so pauses and target reveals can be tested exactly.
    public sealed class PianoSession
    {
        public const string Notes = "CDEFGAB";
        public const string Shortcuts = "ASDFGHJ";
        static readonly int[] Easy = { 1, 0, 1, 2, 0 };
        static readonly int[] Medium = { 2, 3, 1, 0, 2, 4, 3, 2, 0, 1 };
        static readonly int[] Hard = { 3, 1, 4, 6, 5, 2, 0, 4, 2, 3, 6, 1, 5, 0, 3 };

        public int Count { get; private set; }
        public int Correct { get; private set; }
        public int Incorrect { get; private set; }
        public int Target { get; private set; }
        public int First { get; private set; }
        public int KeyCount { get; private set; }
        public bool Free { get; private set; }
        public PlayingHand FingerHand { get; private set; }
        public int RequestedTip
        {
            get
            {
                if (Target < 0 || FingerHand == PlayingHand.Either) return -1;
                // Tip indices 0..4 are left thumb to little, 5..9 right thumb to little.
                int column = Mathf.Clamp(Target - 1, 0, 4);
                return FingerHand == PlayingHand.Left ? 4 - column : 5 + column;
            }
        }
        public bool Paused { get; private set; }
        public bool Complete { get; private set; }
        public bool Revealing => !Free && !Complete && Target < 0;
        public float Accuracy => 100f * Correct / Mathf.Max(1, Correct + Incorrect);
        public double MeanResponse => Correct > 0 ? responseSum / Correct : 0;
        public double Duration { get; private set; }

        readonly int[] pattern;
        double started, pauseStart, targetShown, responseSum;
        readonly float revealDelay;

        public PianoSession(PracticeLevel level, int difficulty, bool free, double now, float delay, PlayingHand fingerHand = PlayingHand.Either)
        {
            Free = free;
            FingerHand = free ? PlayingHand.Either : fingerHand;
            Count = free ? 0 : Mathf.Clamp(level.notes, 1, 24);
            KeyCount = free ? 7 : Mathf.Clamp(level.activeKeys, 1, 7);
            First = (7 - KeyCount) / 2;
            pattern = difficulty == 0 ? Easy : difficulty == 1 ? Medium : Hard;
            started = targetShown = now;
            revealDelay = delay;
            Target = Free ? -1 : NoteAt(0, -1);
        }

        int NoteAt(int step, int previous)
        {
            int index = pattern[step % pattern.Length] % KeyCount;
            if (First + index == previous) index = (index + 1) % KeyCount;
            return First + index;
        }

        public bool Active(int key) => key >= First && key < First + KeyCount;

        int next;
        public bool Tick(double now)
        {
            if (Complete || Paused) return false;
            Duration = now - started;
            if (!Revealing || now < targetShown) return false;
            Target = next;
            targetShown = now;
            return true;
        }

        public enum Hit { Ignored, Retry, Correct, FreeNote }

        public Hit Press(int key, double now, int tip = -1)
        {
            if (Complete || Paused || Revealing || key < 0 || key > 6) return Hit.Ignored;
            Duration = now - started;
            if (Free)
            {
                Correct++;
                return Hit.FreeNote;
            }
            if (Target != key || (RequestedTip >= 0 && tip >= 0 && tip != RequestedTip))
            {
                Incorrect++;
                return Hit.Retry;
            }
            responseSum += now - targetShown;
            Correct++;
            Complete = Correct == Count;
            next = Complete ? -1 : NoteAt(Correct, key);
            Target = -1;
            targetShown = now + revealDelay;
            return Hit.Correct;
        }

        public void Pause(double now)
        {
            if (Complete || Paused) return;
            Duration = now - started;
            pauseStart = now;
            Paused = true;
        }

        public void Resume(double now)
        {
            if (!Paused) return;
            started += now - pauseStart;
            targetShown += now - pauseStart;
            Paused = false;
        }

        public string CsvRow(int difficulty) => string.Format(CultureInfo.InvariantCulture,
            "{0},{1},{2},{3},{4:F1},{5:F3},{6:F3},{7},{8}", difficulty + 1, Count, Correct,
            Incorrect, Accuracy, MeanResponse, Duration, Correct, FingerHand);

        public void SaveSummary(int difficulty)
        {
            if (!Complete || Free) return;
            try
            {
                string file = Path.Combine(Application.persistentDataPath, "MagicPiano.csv");
                bool header = !File.Exists(file) || new FileInfo(file).Length == 0;
                using (var writer = File.AppendText(file))
                {
                    if (header) writer.WriteLine("level,targets,correct,incorrect,accuracy_percent,mean_response_s,active_s,repetitions,finger_cues");
                    writer.WriteLine(CsvRow(difficulty));
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning("Magic Piano could not save this session. " + e.Message);
            }
        }
    }
}
