using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using AmazonPlaylistParser.Models;

namespace AmazonPlaylistParser.Services
{
    public class PlaylistParser : IDisposable
    {
        private IWebDriver _driver;
        private readonly bool _headless;

        public PlaylistParser(bool headless = true)
        {
            _headless = headless;
        }

        private void InitializeDriver()
        {
            if (_driver == null)
            {
                var options = new ChromeOptions();
                
                if (_headless)
                {
                    options.AddArgument("--headless");
                }
                
                options.AddArgument("--no-sandbox");
                options.AddArgument("--disable-dev-shm-usage");
                options.AddArgument("--disable-gpu");
                options.AddArgument("--window-size=1920,1080");
                options.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

                _driver = new ChromeDriver(options);
            }
        }

        public async Task<Playlist> ParsePlaylistAsync(string url)
        {
            return await Task.Run(() => ParsePlaylist(url));
        }

        private Playlist ParsePlaylist(string url)
        {
            InitializeDriver();

            var playlist = new Playlist();

            try
            {
                _driver.Navigate().GoToUrl(url);

                var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(15));
                wait.Until(d => d.FindElements(By.TagName("music-app")).Count > 0);
                Thread.Sleep(3000);

                try
                {
                    var h1Elements = _driver.FindElements(By.TagName("h1"));
                    if (h1Elements.Count > 0)
                    {
                        playlist.Name = h1Elements[0].Text.Trim();
                    }
                }
                catch { }

                try
                {
                    var musicImages = _driver.FindElements(By.TagName("music-image"));
                    if (musicImages.Count > 0)
                    {
                        var imgElement = musicImages[0];
                        playlist.Avatar = imgElement.GetAttribute("src") ?? "";
                        
                        if (string.IsNullOrEmpty(playlist.Avatar))
                        {
                            var imgs = imgElement.FindElements(By.TagName("img"));
                            if (imgs.Count > 0)
                            {
                                playlist.Avatar = imgs[0].GetAttribute("src") ?? "";
                            }
                        }
                    }
                }
                catch { }

                try
                {
                    var descElements = _driver.FindElements(By.ClassName("secondaryText"));
                    if (descElements.Count > 0)
                    {
                        playlist.Description = descElements[0].Text.Trim();
                    }
                }
                catch { }

                var songs = new List<Song>();

                try
                {
                    var songRows = _driver.FindElements(By.TagName("music-image-row"));
                    
                    foreach (var row in songRows)
                    {
                        try
                        {
                            var song = new Song();
                            var columns = row.FindElements(By.CssSelector("[class*='col']"));
                            
                            if (columns.Count > 0)
                            {
                                if (columns.Count >= 1) song.SongName = columns[0].Text.Trim();
                                if (columns.Count >= 2) song.ArtistName = columns[1].Text.Trim();
                                if (columns.Count >= 3) song.AlbumName = columns[2].Text.Trim();
                                if (columns.Count >= 4) song.Duration = columns[3].Text.Trim();
                            }
                            else
                            {
                                var links = row.FindElements(By.TagName("a"));
                                if (links.Count > 0)
                                {
                                    song.SongName = links[0].Text.Trim();
                                }
                            }

                            if (!string.IsNullOrEmpty(song.SongName))
                            {
                                songs.Add(song);
                            }
                        }
                        catch { }
                    }
                }
                catch { }

                if (songs.Count == 0)
                {
                    try
                    {
                        var musicLinks = _driver.FindElements(By.TagName("music-link"));
                        
                        foreach (var link in musicLinks)
                        {
                            try
                            {
                                var text = link.Text.Trim();
                                if (!string.IsNullOrEmpty(text))
                                {
                                    songs.Add(new Song { SongName = text, ArtistName = "N/A", AlbumName = "N/A", Duration = "N/A" });
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                }

                if (songs.Count == 0)
                {
                    try
                    {
                        var js = (IJavaScriptExecutor)_driver;
                        var script = @"
                            let songs = [];
                            let rows = document.querySelectorAll('music-image-row');
                            rows.forEach(row => {
                                let song = { name: '', artist: '', album: '', duration: '' };
                                if (row.shadowRoot) {
                                    let content = row.shadowRoot.querySelector('.content');
                                    if (content) {
                                        let cols = content.querySelectorAll('[class*=""col""]');
                                        if (cols.length > 0) song.name = cols[0].textContent.trim();
                                        if (cols.length > 1) song.artist = cols[1].textContent.trim();
                                        if (cols.length > 2) song.album = cols[2].textContent.trim();
                                        if (cols.length > 3) song.duration = cols[3].textContent.trim();
                                    }
                                }
                                if (song.name) songs.push(song);
                            });
                            return JSON.stringify(songs);
                        ";

                        var result = js.ExecuteScript(script) as string;
                        if (!string.IsNullOrEmpty(result))
                        {
                            var jsonSongs = System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(result);
                            if (jsonSongs != null)
                            {
                                foreach (var jsonSong in jsonSongs)
                                {
                                    songs.Add(new Song
                                    {
                                        SongName = jsonSong.GetValueOrDefault("name", ""),
                                        ArtistName = jsonSong.GetValueOrDefault("artist", ""),
                                        AlbumName = jsonSong.GetValueOrDefault("album", ""),
                                        Duration = jsonSong.GetValueOrDefault("duration", "")
                                    });
                                }
                            }
                        }
                    }
                    catch { }
                }

                foreach (var song in songs)
                {
                    playlist.Songs.Add(song);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to parse playlist: {ex.Message}", ex);
            }

            return playlist;
        }

        public void Dispose()
        {
            if (_driver != null)
            {
                _driver.Quit();
                _driver.Dispose();
                _driver = null;
            }
        }
    }
}