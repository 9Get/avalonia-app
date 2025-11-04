using System.Collections.ObjectModel;

namespace AmazonPlaylistParser.Models
{
    public class Playlist
    {
        public string Name { get; set; } = "";
        public string Avatar { get; set; } = "";
        public string Description { get; set; } = "";
        public ObservableCollection<Song> Songs { get; set; } = new ObservableCollection<Song>();
    }
}