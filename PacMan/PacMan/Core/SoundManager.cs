using System;
using System.IO;
using System.Media;

namespace PacMan.Core
{
    public static class SoundManager
    {
        private const int SampleRate = 22050;
        private const long CoinThrottleMs = 90;

        private enum WaveType
        {
            Square,
            Triangle,
            Sine
        }

        private readonly record struct Note(
            double StartFreq,
            double EndFreq,
            int DurationMs,
            double Volume = 0.25,
            WaveType Wave = WaveType.Square);

        private readonly record struct SoundClip(byte[] WavBytes, int DurationMs);

        private static readonly object SyncRoot = new();

        private static readonly SoundClip CoinClipA = CreateClip(
            new Note(520, 740, 68, 0.20, WaveType.Triangle));

        private static readonly SoundClip CoinClipB = CreateClip(
            new Note(440, 620, 68, 0.20, WaveType.Triangle));

        private static readonly SoundClip PowerUpClip = CreateClip(
            new Note(440, 440, 75, 0.24, WaveType.Square),
            new Note(554.37, 554.37, 75, 0.24, WaveType.Square),
            new Note(659.25, 880, 110, 0.26, WaveType.Square));

        private static readonly SoundClip LightOrbClip = CreateClip(
            new Note(587.33, 783.99, 80, 0.22, WaveType.Sine),
            new Note(783.99, 1046.50, 80, 0.24, WaveType.Triangle),
            new Note(1046.50, 1318.51, 80, 0.22, WaveType.Sine));

        private static readonly SoundClip EatGhostClip = CreateClip(
            new Note(980, 320, 120, 0.26, WaveType.Square),
            new Note(640, 1180, 160, 0.24, WaveType.Square));

        private static readonly SoundClip DeathClip = CreateClip(
            new Note(660, 490, 140, 0.26, WaveType.Square),
            new Note(490, 330, 160, 0.25, WaveType.Square),
            new Note(330, 140, 250, 0.24, WaveType.Triangle));

        private static readonly SoundClip WinClip = CreateClip(
            new Note(523.25, 523.25, 110, 0.24, WaveType.Square),
            new Note(659.25, 659.25, 110, 0.24, WaveType.Square),
            new Note(783.99, 783.99, 130, 0.25, WaveType.Square),
            new Note(1046.50, 1046.50, 380, 0.27, WaveType.Triangle));

        private static readonly SoundClip GameOverClip = CreateClip(
            new Note(440, 415, 160, 0.25, WaveType.Square),
            new Note(392, 349.23, 170, 0.24, WaveType.Square),
            new Note(329.63, 220, 370, 0.24, WaveType.Triangle));

        private static readonly SoundClip StartClip = CreateClip(
            new Note(523.25, 523.25, 95, 0.22, WaveType.Triangle),
            new Note(659.25, 659.25, 95, 0.22, WaveType.Triangle),
            new Note(783.99, 783.99, 100, 0.23, WaveType.Square),
            new Note(1046.50, 1046.50, 130, 0.24, WaveType.Square));

        private static readonly SoundClip ClickClip = CreateClip(
            new Note(740, 960, 45, 0.18, WaveType.Triangle));

        private static readonly SoundClip SelectClip = CreateClip(
            new Note(520, 680, 50, 0.18, WaveType.Triangle));

        private static readonly SoundClip BackClip = CreateClip(
            new Note(460, 300, 60, 0.18, WaveType.Triangle));

        private static readonly SoundClip ConfirmClip = CreateClip(
            new Note(660, 660, 55, 0.19, WaveType.Square),
            new Note(990, 990, 75, 0.21, WaveType.Triangle));

        private static SoundPlayer? activePlayer;
        private static MemoryStream? activeStream;
        private static long busyUntilTick;
        private static int currentPriority;
        private static long lastCoinTick;
        private static bool useAlternateCoin;

        public static bool IsMuted { get; private set; }

        public static bool ToggleMute()
        {
            SetMuted(!IsMuted);
            return IsMuted;
        }

        public static void SetMuted(bool muted)
        {
            lock (SyncRoot)
            {
                IsMuted = muted;
                if (muted)
                    StopAllInternal();
            }
        }

        public static void StopAll()
        {
            lock (SyncRoot)
            {
                StopAllInternal();
            }
        }

        public static void PlayCoin()
        {
            long now = Environment.TickCount64;
            SoundClip clip;
            lock (SyncRoot)
            {
                if (IsMuted || now - lastCoinTick < CoinThrottleMs)
                    return;

                lastCoinTick = now;
                useAlternateCoin = !useAlternateCoin;
                clip = useAlternateCoin ? CoinClipA : CoinClipB;
                PlayLocked(clip, priority: 1, now);
            }
        }

        public static void PlayPowerUp() => Play(PowerUpClip, priority: 2);

        public static void PlayLightOrb() => Play(LightOrbClip, priority: 2);

        public static void PlayEatGhost() => Play(EatGhostClip, priority: 2);

        public static void PlayStart() => Play(StartClip, priority: 2);

        public static void PlayClick() => Play(ClickClip, priority: 1);

        public static void PlaySelect() => Play(SelectClip, priority: 1);

        public static void PlayBack() => Play(BackClip, priority: 2);

        public static void PlayConfirm() => Play(ConfirmClip, priority: 2);

        public static void PlayDeath() => Play(DeathClip, priority: 3);

        public static void PlayWin() => Play(WinClip, priority: 3);

        public static void PlayGameOver() => Play(GameOverClip, priority: 3);

        private static void Play(SoundClip clip, int priority)
        {
            lock (SyncRoot)
            {
                if (IsMuted)
                    return;

                PlayLocked(clip, priority, Environment.TickCount64);
            }
        }

        private static void PlayLocked(SoundClip clip, int priority, long now)
        {
            if (now < busyUntilTick && priority < currentPriority)
                return;

            StopAllInternal();

            try
            {
                var stream = new MemoryStream(clip.WavBytes, writable: false);
                var player = new SoundPlayer(stream);
                player.Play();

                activeStream = stream;
                activePlayer = player;
                busyUntilTick = now + clip.DurationMs;
                currentPriority = priority;
            }
            catch
            {
                StopAllInternal();
            }
        }

        private static void StopAllInternal()
        {
            busyUntilTick = 0;
            currentPriority = 0;

            if (activePlayer != null)
            {
                try
                {
                    activePlayer.Stop();
                    activePlayer.Dispose();
                }
                catch
                {
                    // Ignore audio device errors during cleanup.
                }

                activePlayer = null;
            }

            if (activeStream != null)
            {
                activeStream.Dispose();
                activeStream = null;
            }
        }

        private static SoundClip CreateClip(params Note[] notes)
        {
            int totalDurationMs = 0;
            foreach (Note note in notes)
                totalDurationMs += note.DurationMs;

            byte[] wavBytes = SynthesizeWav(notes);
            return new SoundClip(wavBytes, totalDurationMs);
        }

        private static byte[] SynthesizeWav(params Note[] notes)
        {
            int totalSamples = 0;
            foreach (Note note in notes)
                totalSamples += Math.Max(1, SampleRate * note.DurationMs / 1000);

            int dataBytes = totalSamples * sizeof(short);
            using var ms = new MemoryStream(44 + dataBytes);
            using var writer = new BinaryWriter(ms);

            // RIFF/WAVE header: 16-bit PCM mono at 22050 Hz
            writer.Write("RIFF"u8);
            writer.Write(36 + dataBytes);
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(SampleRate);
            writer.Write(SampleRate * sizeof(short));
            writer.Write((short)sizeof(short));
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(dataBytes);

            int fadeSamples = Math.Max(1, SampleRate * 4 / 1000);
            double phase = 0.0;

            foreach (Note note in notes)
            {
                int sampleCount = Math.Max(1, SampleRate * note.DurationMs / 1000);
                int effectiveFade = Math.Min(fadeSamples, sampleCount / 2);

                for (int i = 0; i < sampleCount; i++)
                {
                    double t = sampleCount > 1 ? (double)i / (sampleCount - 1) : 0.0;
                    double freq = note.StartFreq + (note.EndFreq - note.StartFreq) * t;
                    phase += 2.0 * Math.PI * freq / SampleRate;

                    double sampleValue = note.Wave switch
                    {
                        WaveType.Square => Math.Sin(phase) >= 0.0 ? 1.0 : -1.0,
                        WaveType.Triangle => 2.0 * Math.Asin(Math.Sin(phase)) / Math.PI,
                        _ => Math.Sin(phase)
                    };

                    double envelope = 1.0;
                    if (effectiveFade > 0)
                    {
                        if (i < effectiveFade)
                            envelope = (double)i / effectiveFade;
                        else if (i >= sampleCount - effectiveFade)
                            envelope = (double)(sampleCount - 1 - i) / effectiveFade;
                    }

                    double scaled = sampleValue * note.Volume * envelope * short.MaxValue;
                    short pcm = (short)Math.Clamp(Math.Round(scaled), short.MinValue, short.MaxValue);
                    writer.Write(pcm);
                }
            }

            writer.Flush();
            return ms.ToArray();
        }
    }
}
