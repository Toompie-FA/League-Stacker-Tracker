using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.Emit;
using System.Text.Json;
using static System.Net.WebRequestMethods;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Stacker_Tracker
{
    public partial class Form1 : Form
    {
        private readonly HttpClient _http;
        private readonly System.Windows.Forms.Timer _timer;
        int _PreviousKills = 0;
        int _PreviousCs = 0;
        double _PreviousHP = 0;
        double _PreviousMaxHP = 0;
        double baseAd;
        double growth;
        double _killStacks;
        private record GameSnapshot(
            int _Kills, int _Cs, int _Level, double _Gametime,
            bool _HasUlt, string _SummonerName, double _BonusAD,
            double _CurrentHP, double _MaxHP, double _AP);


        public Form1()
        {
            InitializeComponent();
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) =>
                    msg.RequestUri?.Host == "127.0.0.1"
            };
            _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(2) };
            _timer = new System.Windows.Forms.Timer { Interval = 1000 };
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
                    this.pictureBox1.Image = Properties.Resources.Smolder;
                    this.Text = "Stacker Tracker - Smolder";
                    //GraphStacks();
                    break;
                case "Bel'Veth":
                    baseAd = 55;
                    this.Text = "Stacker Tracker - Bel'Veth";
                    this.pictureBox1.Image = Properties.Resources.Belveth;
                    growth = 1.5;
                    GraphStacks(EstimateBelvethStacks(data));
                    break;
                case "Nasus":
                    baseAd = 67;
                    growth = 4;
                    this.pictureBox1.Image = Properties.Resources.Nasus;
                    this.Text = "Stacker Tracker - Nasus";
                    //GraphStacks();
                    break;
                case "Veigar":
                    baseAd = 52;
                    growth = 2.7;
                    this.pictureBox1.Image = Properties.Resources.Veigar;
                    this.Text = "Stacker Tracker - Veigar";
                    //GraphStacks();
                    break;
                case "Shyvana":
                    baseAd = 62;
                    growth = 4;
                    this.pictureBox1.Image = Properties.Resources.Shyvana;
                    this.Text = "Stacker Tracker - Shyvana";
                    //GraphStacks();
                    break;
                case "Sion":
                    baseAd = 68;
                    growth = 4;
                    this.pictureBox1.Image = Properties.Resources.Sion;
                    this.Text = "Stacker Tracker - Sion";
                    //GraphStacks();
                    break;
                default:
                    this.pictureBox1.Image = Properties.Resources.LoadingSmall;
                    this.Text = "Stacker Tracker - Waiting...";
                    break;
            }
        }

        //belveth
        private double BelvethUltHealth(GameSnapshot data)
        {
            switch (data._Level)
            {
                case >= 16:
                    return 100 + (1.5 * data._BonusAD) + (1.5 * data._AP);
                case >= 11:
                    return 250 + (1.5 * data._BonusAD) + (1.5 * data._AP);
                case >= 6:
                    return 400 + (1.5 * data._BonusAD) + (1.5 * data._AP);
                default:
                    return 0;
            }
        }

        private bool BelvethUltCheck(GameSnapshot data)
        {
            return data._HasUlt
                && data._Kills > _PreviousKills
                && (data._MaxHP - _PreviousMaxHP > BelvethUltHealth(data)
                    || data._CurrentHP - _PreviousHP > BelvethUltHealth(data));
        }

        private double EstimateBelvethStacks(GameSnapshot data)
        {
            int newKills = data._Kills - _PreviousKills;
            if (newKills > 0)
                _killStacks += newKills * (BelvethUltCheck(data) ? 3 : 2);

            // save for next tick, AFTER comparing
            _PreviousKills = data._Kills;
            _PreviousMaxHP = data._MaxHP;
            _PreviousHP = data._CurrentHP;

            label2.Text = $"Stack Calculation: {_killStacks:F1} + {data._Cs} / 4.0 = {(_killStacks + data._Cs / 4.0):F1}";
            label3.Text = $"CS: {data._Cs}";
            return _killStacks + data._Cs / 4.0;
        }

        private void GraphStacks(double stacks)
        {
            label1.Text = $"Estimated Stacks: {stacks:F1}";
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

                double _MaxHP = doc.RootElement
                    .GetProperty("championStats")
                    .GetProperty("maxHealth")
                    .GetDouble();

                double _CurrentHP = doc.RootElement
                    .GetProperty("championStats")
                    .GetProperty("currentHealth")
                    .GetDouble();

                double _AP = doc.RootElement
                    .GetProperty("championStats")
                    .GetProperty("abilityPower")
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
                this.TopMost = true;
                label4.Text = $"CS: {_Cs}";

                //int _Kills, double _Cs, int _Level, double _Gametime, bool _HasUlt
                return new GameSnapshot(_Kills, _Cs, _Level, _GameTime, _HasUlt,
                    _Champion, BonusAD(_AD, _Level), _CurrentHP, _MaxHP, _AP);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Snapshot failed: {ex}");

                return new GameSnapshot(0, 0, 0, 0, false, string.Empty, 0, 0, 0, 0);
            }
        }

        private double BonusAD(double _CurrentAD, int _Level)
        {
            double BaseAdAtLevel = baseAd + growth * (_Level - 1) * (0.7025 + 0.0175 * (_Level - 1));
            double bonusAd = _CurrentAD - BaseAdAtLevel;
            return bonusAd;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label4_Click(object sender, EventArgs e)
        {

        }
    }
}