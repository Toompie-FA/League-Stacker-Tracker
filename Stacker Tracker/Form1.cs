using System.Diagnostics.CodeAnalysis;
using System.Reflection.Emit;
using System.Text.Json;
using static System.Net.WebRequestMethods;

namespace Stacker_Tracker
{
    public partial class Form1 : Form
    {
        private readonly HttpClient _http;
        private readonly System.Windows.Forms.Timer _timer;
        int _PreviousKills = 0;
        int _PreviousCs = 0;
        private record GameSnapshot(
            int _Kills, int _Cs, int _Level, double _Gametime, bool _HasUlt, string _SummonerName);

        
        public Form1()
        {
            InitializeComponent();
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) =>
                    msg.RequestUri?.Host == "127.0.0.1"
            };
            _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(2) };
            _timer = new System.Windows.Forms.Timer { Interval = 500 };
            _timer.Tick += Timer_Tick;
        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            GameSnapshot snapshot = await GetGameSnapshotAsync();
            CheckCharacter(snapshot);
        }

        private void CheckCharacter(GameSnapshot data)
        {            
            switch ((data._SummonerName).ToLower())
            {
                case "smolder":
                    //GraphStacks();
                    break;
                case "bel'veth":
                    GraphStacks(EstimateBelvethStacks(data));
                    break;
                case "nasus":
                    //GraphStacks();
                    break;
                case "viegar":
                    //GraphStacks();
                    break;
                case "shyvana":
                    //GraphStacks();
                    break;
                default:                    
                    break;
            }
        }

        private double EstimateBelvethStacks(GameSnapshot data)
        {
            double stacks = ((double)data._Cs / 4);
            if (data._Kills > _PreviousKills && data._HasUlt == true)
            {
                    stacks =+ 2.8;
            }
            else if (data._Kills > _PreviousKills && data._HasUlt == false)
            {
                stacks =+ 1.8;
            }

            stacks = ((double)data._Cs / 4);

            //do objectives stuff here

            _PreviousKills = data._Kills;
            return stacks;
        }

        private void GraphStacks(double stacks)
        {

        }

        private async Task<GameSnapshot> GetGameSnapshotAsync()
        {
            try
            {
                string json = await _http.GetStringAsync("https://127.0.0.1:2999/liveclientdata/activeplayer");
                using JsonDocument doc = JsonDocument.Parse(json);

                //get game time through game stats endpoint, because the activeplayer endpoint doesn't have it
                string statsJson = await _http.GetStringAsync("https://127.0.0.1:2999/liveclientdata/gamestats");
                using JsonDocument statsDoc = JsonDocument.Parse(statsJson);

                //checking if dead and then respawn timer
                string listJson = await _http.GetStringAsync("https://127.0.0.1:2999/liveclientdata/playerlist");
                using JsonDocument listDoc = JsonDocument.Parse(listJson);

                double _GameTime = statsDoc.RootElement
                    .GetProperty("gameTime")
                    .GetDouble();

                string _PlayerRiotID = doc.RootElement
                    .GetProperty("riotId")
                    .GetString();

                int _Kills = doc.RootElement
                    .GetProperty("championStats")
                    .GetProperty("kills")
                    .GetInt32();

                int _Cs = doc.RootElement
                    .GetProperty("championStats")
                    .GetProperty("minionsKilled")
                    .GetInt32();

                int _Level = doc.RootElement
                    .GetProperty("level")
                    .GetInt32();

                bool _HasUlt = doc.RootElement
                    .GetProperty("abilities")
                    .EnumerateArray()
                    .Any(ability => ability.GetProperty("abilityId").GetString() == "R" &&
                                    ability.GetProperty("abilityLevel").GetInt32() > 0);

                string _SummonerName = doc.RootElement
                    .GetProperty("summonerName")
                    .GetString();

                foreach (JsonElement player in listDoc.RootElement.EnumerateArray())
                {
                    if (player.GetProperty("riotId").GetString() == _PlayerRiotID)
                    {
                        
                    }
                }
                //int _Kills, double _Cs, int _Level, double _Gametime, bool _HasUlt
                return new GameSnapshot(_Kills, _Cs, _Level, _GameTime, _HasUlt, _SummonerName);
            }
            catch (HttpRequestException)
            {
                return new GameSnapshot(0, 0, 0, 0, false, string.Empty);
            }
            catch (Exception)
            {
                return new GameSnapshot(0, 0, 0, 0, false, string.Empty);
            }
        }
    }
}
