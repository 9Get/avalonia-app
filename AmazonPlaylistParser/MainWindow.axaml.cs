using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using System;
using Avalonia;
using AmazonPlaylistParser.Services;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace AmazonPlaylistParser
{
    public partial class MainWindow : Window
    {
        private PlaylistParser _parser;
        
        // Controls
        // private TextBox UrlTextBox;
        // private Button ParseButton;
        // private TextBlock StatusText;
        // private Image PlaylistImage;
        // private TextBlock PlaylistNameText;
        // private TextBlock PlaylistDescText;
        // private ListBox SongsListBox;

        public MainWindow()
        {
            InitializeComponent();
#if DEBUG
            this.AttachDevTools();
#endif
            // Find controls once during initialization
            UrlTextBox = this.FindControl<TextBox>("UrlTextBox");
            ParseButton = this.FindControl<Button>("ParseButton");
            StatusText = this.FindControl<TextBlock>("StatusText");
            PlaylistImage = this.FindControl<Image>("PlaylistImage");
            PlaylistNameText = this.FindControl<TextBlock>("PlaylistNameText");
            PlaylistDescText = this.FindControl<TextBlock>("PlaylistDescText");
            SongsListBox = this.FindControl<ListBox>("SongsListBox");
            
            Closed += MainWindow_Closed;
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            _parser?.Dispose();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }

        private async void ParseButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UrlTextBox.Text))
            {
                StatusText.Text = "Please enter a URL";
                return;
            }

            ParseButton.IsEnabled = false;
            StatusText.Text = "Parsing with Selenium (this may take a moment)...";
            
            _parser?.Dispose();
            _parser = new PlaylistParser(headless: true);

            try
            {
                var playlist = await _parser.ParsePlaylistAsync(UrlTextBox.Text);

                PlaylistNameText.Text = playlist.Name;
                PlaylistDescText.Text = playlist.Description;
                SongsListBox.ItemsSource = playlist.Songs;

                if (!string.IsNullOrEmpty(playlist.Avatar))
                {
                    await LoadImageAsync(playlist.Avatar);
                }

                StatusText.Text = $"Successfully parsed {playlist.Songs.Count} songs";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
                SongsListBox.ItemsSource = null;
            }
            finally
            {
                ParseButton.IsEnabled = true;
            }
        }
        
        private async Task LoadImageAsync(string url)
        {
            using (var httpClient = new HttpClient())
            {
                try
                {
                    var response = await httpClient.GetAsync(url);
                    response.EnsureSuccessStatusCode();
                    using (var stream = await response.Content.ReadAsStreamAsync())
                    {
                        PlaylistImage.Source = new Bitmap(stream);
                    }
                }
                catch (Exception ex)
                {
                    // Handle image loading error if necessary
                    PlaylistImage.Source = null;
                    Console.WriteLine($"Could not load image: {ex.Message}");
                }
            }
        }
    }
}