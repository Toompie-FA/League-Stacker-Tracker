using System.Buffers.Text;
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
        double baseAd;
        double growth;
        private record GameSnapshot(
            int _Kills, int _Cs, int _Level, double _Gametime, bool _HasUlt, string _SummonerName, double _BonusAD);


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

        private void Form1_Load_1(object sender, EventArgs e)
        {
            _timer.Start();
        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            GameSnapshot snapshot = await GetGameSnapshotAsync();
            CheckCharacter(snapshot);
        }

        private void CheckCharacter(GameSnapshot data)
        {
            System.Diagnostics.Debug.WriteLine($"Champ: {data._SummonerName}");
            switch (data._SummonerName)
            {
                case "Smolder":
                    baseAd = 58;
                    growth = 2.3;
                    this.Text = "Stacker Tracker - Smolder";
                    //GraphStacks();
                    break;
                case "bel'veth":
                    baseAd = 55;
                    this.Text = "Stacker Tracker - Bel'Veth";
                    growth = 1.5;
                    GraphStacks(EstimateBelvethStacks(data));
                    break;
                case "nasus":
                    baseAd = 67;
                    growth = 4;
                    this.Text = "Stacker Tracker - Nasus";
                    //GraphStacks();
                    break;
                case "viegar":
                    baseAd = 52;
                    growth = 2.7;
                    this.Text = "Stacker Tracker - Viegar";
                    //GraphStacks();
                    break;
                case "shyvana":
                    baseAd = 62;
                    growth = 4;
                    this.Text = "Stacker Tracker - Shyvana";
                    //GraphStacks();
                    break;
                default:
                    break;
            }
        }

        private bool BelvethUltCheck(GameSnapshot data)
        {
            if (data._HasUlt == true && data._Kills > _PreviousKills)
            {
                return true;
            }
            else if (data._HasUlt == false)
            {
                return false;
            }
            else
            {
                return false;
            }
        }

        private double EstimateBelvethStacks(GameSnapshot data)
        {
            double KillStacks = ((double)data._Cs / 4);
            if (data._Kills > _PreviousKills && BelvethUltCheck(data) == true)
            {
                KillStacks = +2.8;
            }
            else if (data._Kills > _PreviousKills && BelvethUltCheck(data) == false)
            {
                KillStacks = +1.8;
            }

            double stacksBase = ((double)data._Cs / 4);
            //do objectives stuff here
            _PreviousKills = data._Kills;

            return KillStacks + stacksBase;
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

                string _PlayerRiotID = doc.RootElement.GetProperty("riotId").GetString();

                int _Level = doc.RootElement
                    .GetProperty("level")
                    .GetInt32();

                bool _HasUlt = doc.RootElement
                    .GetProperty("abilities")
                    .GetProperty("R")
                    .GetProperty("abilityLevel")
                    .GetInt32() > 0;

                double _AD = doc.RootElement
                    .GetProperty("championStats")
                    .GetProperty("attackDamage")
                    .GetDouble();


                string _Champion = string.Empty;
                int _Kills = 0, _Cs = 0;
                foreach (JsonElement player in listDoc.RootElement.EnumerateArray())
                {
                    if (player.GetProperty("riotId").GetString() == _PlayerRiotID)
                    {
                        _Champion = player.GetProperty("championName").GetString() ?? "";
                        JsonElement scores = player.GetProperty("scores");
                        _Kills = scores.GetProperty("kills").GetInt32();
                        _Cs = scores.GetProperty("creepScore").GetInt32();
                        break;
                    }
                }
                //int _Kills, double _Cs, int _Level, double _Gametime, bool _HasUlt
                return new GameSnapshot(_Kills, _Cs, _Level, _GameTime, _HasUlt, _Champion, BonusAD(_AD, _Level));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Snapshot failed: {ex}");

                return new GameSnapshot(0, 0, 0, 0, false, string.Empty, 0);
            }
        }

        private double BonusAD(double _CurrentAD, int _Level)
        {
            double BaseAdAtLevel = baseAd + growth * (_Level - 1) * (0.7025 + 0.0175 * (_Level - 1));
            double bonusAd = _CurrentAD - BaseAdAtLevel;
            return bonusAd;
        }
    }
}
