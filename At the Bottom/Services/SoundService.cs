using System.IO;
using System.Media;
using System.Diagnostics;

namespace At_the_Bottom.Services
{
    public class SoundService
    {
        private readonly Dictionary<string, SoundPlayer>
            sounds = new(StringComparer.OrdinalIgnoreCase);

        private readonly string soundsPath = Path.Combine(
            AppContext.BaseDirectory,
            "Assets",
            "Sounds"
        );

        private long blockStepsUntil = 0;

        public bool IsEnabled { get; set; } = true;

        public SoundService()
        {
            LoadSounds();
        }

        private void LoadSounds()
        {
            if (!Directory.Exists(soundsPath))
                return;

            foreach (string path in
                     Directory.GetFiles(soundsPath, "*.wav"))
            {
                string name =
                    Path.GetFileNameWithoutExtension(path);

                byte[] data = File.ReadAllBytes(path);

                SoundPlayer player = new(
                    new MemoryStream(data)
                );

                player.Load();

                sounds[name] = player;
            }
        }

        public void Play(string soundName)
        {
            if (!IsEnabled)
                return;

            if (!sounds.TryGetValue(soundName, out var player))
                return;

            long now = Environment.TickCount64;

            if (soundName == "step" && now < blockStepsUntil)
                return;

            if (soundName == "aggro")
                blockStepsUntil = now + 2600;

            player.Play();
        }

        public void Stop()
        {
            foreach (var player in sounds.Values)
                player.Stop();
        }
    }
}