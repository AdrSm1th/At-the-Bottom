using System.IO;
using System.Windows.Media;
using System.Diagnostics;

namespace At_the_Bottom.Services
{
    public class SoundService
    {
        private readonly MediaPlayer player = new();

        private readonly string soundsPath = Path.Combine(
            AppContext.BaseDirectory,
            "Assets",
            "Sounds"
        );

        public bool IsEnabled { get; set; } = true;

        public double Volume { get; set; } = 0.15;

        public void Play(string soundName)
        {
            if (!IsEnabled)
                return;

            string path = Path.Combine(
                soundsPath,
                soundName + ".wav"
            );

            if (!File.Exists(path))
            {
                Debug.WriteLine($"Звук не найден: {path}");
                return;
            }

            player.Stop();
            player.Open(new Uri(path));
            player.Volume = Math.Clamp(Volume, 0.0, 1.0);
            player.Play();
        }

        public void Stop()
        {
            player.Stop();
        }
    }
}