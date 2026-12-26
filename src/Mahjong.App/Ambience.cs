using System.IO;
using System.Windows.Media;

namespace Mahjong.App;

public sealed partial class GameViewModel
{
    readonly MediaPlayer ambient = new();
    bool opened;
    void SyncAudio()
    {
        if (!IsZen || !Playing || !Preferences.Ambience || Preferences.Muted)
        {
            if (opened) ambient.Pause();
            return;
        }
        if (!opened)
        {
            ambient.MediaEnded += (_,_) => { ambient.Position = TimeSpan.Zero; SyncAudio(); };
            ambient.MediaFailed += (_,_) => { };
            ambient.Open(new Uri(Path.Combine(AssetDirectory,"audio","rain.wav")));
            opened=true;
        }
        ambient.Volume=Preferences.Volume * .65;
        ambient.Play();
    }
}