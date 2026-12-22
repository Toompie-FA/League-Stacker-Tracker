using System.Buffers.Text;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Eventing.Reader;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using static System.Net.WebRequestMethods;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Stacker_Tracker
{
    public partial class Form1 : Form
    {
//Try asol changes
        private readonly HttpClient _http;
        private readonly System.Windows.Forms.Timer _timer;
        int _PreviousKills = 0;
        double _PreviousHP = 0;
        double _PreviousMaxHP = 0;
        double _PreviousMana = 0;
        double baseAd;
        double growth;
        double PreGameTime = 20;
        double _killStacks;
        double _ObjStacks;
        private bool _GameActive; // whether the game is currently active
        double _CsStacks = 0;
        private int _EventsSeen = 0;      // how many events we've already handled
        private string _PlayerName = ""; // your game name, without the #tag
        private PictureBox[] objBoxes;
        private record GameSnapshot(
            int _Kills, int _Cs, int _Level, double _Gametime,
            bool _HasUlt, string _SummonerName, double _BonusAD,
            double _CurrentHP, double _MaxHP, double _AP, JsonElement Objs, double _CurrentMana);


        public Form1()
        {
            InitializeComponent();
            objBoxes = new[] { ObjIcon1, ObjIcon2, ObjIcon3, ObjIcon4 ,
            ObjIcon5 , ObjIcon6 , ObjIcon7 , ObjIcon8 , ObjIcon9};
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
            _GameActive = false;
            _timer.Start();
        }

        private void GameSummary(int _EStacks, GameSnapshot data)
        {

        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            GameSnapshot snapshot = await GetGameSnapshotAsync();
            await CheckCharacterAsync(snapshot);
        }

        private async Task CheckCharacterAsync(GameSnapshot data)
        {
            System.Diagnostics.Debug.WriteLine($"Champ: {data._SummonerName}");
            switch (data._SummonerName)
            {
                case "Smolder":
                    baseAd = 58;
                    growth = 2.3;
                    this.pictureBox1.Image = Properties.Resources.Stack_Smolder;
                    this.Text = "Stacker Tracker - Smolder";
                    GraphStacks(EstimateSmolderStacks(data));
                    break;
                case "Bel'Veth":
                    baseAd = 55;
                    this.Text = "Stacker Tracker - Bel'Veth";
                    this.pictureBox1.Image = Properties.Resources.Stack_Belveth;
                    growth = 1.5;
                    await CheckObjectiveAsync(data);
                    GraphStacks(EstimateBelvethStacks(data));
                    break;
                case "Nasus":
                    baseAd = 67;
                    growth = 4;
                    this.pictureBox1.Image = Properties.Resources.Stack_Nasus;
                    this.Text = "Stacker Tracker - Nasus";
                    GraphStacks(EstimateNasusStacks(data));
                    break;
                case "Veigar":
                    baseAd = 52;
                    growth = 2.7;
                    this.pictureBox1.Image = Properties.Resources.Stack_Veigar;
                    this.Text = "Stacker Tracker - Veigar";
                    GraphStacks(EstimateVeigarStacks(data));
                    break;
                case "Shyvana":
                    baseAd = 62;
                    growth = 4;
                    this.pictureBox1.Image = Properties.Resources.Stack_Shyvana;
                    this.Text = "Stacker Tracker - Shyvana";
                    await CheckObjectiveAsync(data);
                    GraphStacks(EstimateShyvanaStacks(data));
                    break;
                case "Sion":
                    baseAd = 68;
                    growth = 4;
                    this.pictureBox1.Image = Properties.Resources.Stack_Sion;
                    this.Text = "Stacker Tracker - Sion";
                    GraphStacks(EstimateSionStacks(data));
                    break;
                default:
                    SetNotGame();
                    break;
            }
        }

        private void SetNotGame()
        {
            this.pictureBox1.Image = Properties.Resources.LoadingSmall;
            this.Text = "Stacker Tracker - Waiting...";
            label1.Text = "Waiting";
            label2.Text = "Waiting";
            label3.Text = "Waiting";
            label4.Text = "Waiting";
        }

        //Nasus
        private double EstimateNasusStacks(GameSnapshot data)
        {
            //3 for kill/obj 1 for camp
            int newKills = data._Kills - _PreviousKills;
            if (newKills > 0)
                _killStacks += newKills * 10;
            _PreviousKills = data._Kills;

            if (data._Gametime > PreGameTime)
            {
                _killStacks = 0;
            }

            return _killStacks + data._Cs * 4.5;                
        }

        //shyvana
        private double EstimateShyvanaStacks(GameSnapshot data)
        {
            //3 for kill/obj 1 for camp
            int newKills = data._Kills - _PreviousKills;
            if (newKills > 0)
                _killStacks += newKills * 3;
            _PreviousKills = data._Kills;

            if (data._Gametime > PreGameTime)
            {
                _killStacks = 0;
            }

            return _killStacks + data._Cs / 4;
        }

        //Veigar
        private double EstimateVeigarStacks(GameSnapshot data)
        {
            if (data._Level < 9)
            {
                //less stacks with 
                int newKills = data._Kills - _PreviousKills;
                if (newKills > 0)
                    _killStacks += newKills * 8;

                if (data._CurrentMana - _PreviousMana > 13
                    )
                    _CsStacks += 1;
            }
            else if (data._Level >= 9)
            {
                //later level more cs with q
                int newKills = data._Kills - _PreviousKills;
                if (newKills > 0)
                    _killStacks += newKills * 8;

                if (data._CurrentMana - _PreviousMana > 13
                    )
                    _CsStacks += 1;
            }
            // save for next tick, AFTER comparing
            _PreviousMana = data._CurrentMana;
            _PreviousKills = data._Kills;

            if (data._Gametime > PreGameTime)
            {
                _killStacks = 0;
            }

            return _killStacks + data._Cs * 1.2;
        }
        //sion
        private double EstimateSionStacks(GameSnapshot data)
        {
            //15 for kill/large 4 for cs
            if (data._Level == 1) return 0;
            int newKills = data._Kills - _PreviousKills;
            if (newKills > 0)
                _killStacks += newKills * 15;
            _PreviousKills = data._Kills;

            if (data._Gametime > PreGameTime)
            {
                _killStacks = 0;
            }

            return _killStacks + data._Cs * 4;
        }

        //smolder

        private double EstimateSmolderStacks(GameSnapshot data)
        {
            if (data._Level < 9)
            {
                //less stacks with 
                int newKills = data._Kills - _PreviousKills;
                if (newKills > 0)
                    _killStacks += newKills * 12;
            }
            else if (data._Level >= 9)
            {
                //later level more cs with q
                int newKills = data._Kills - _PreviousKills;
                if (newKills > 0)
                    _killStacks += newKills * 8;
            }


            label4.Text = $"PMana: {_PreviousMana.ToString()}";
            // save for next tick, AFTER comparing
            _PreviousKills = data._Kills;
            label2.Text = $"Stack Calculation: {_killStacks:F1} + {data._Cs} = {(_killStacks + data._Cs * 1.2):F1}";

            if (data._Gametime > PreGameTime)
            {                
                _killStacks = 0;
            }

            return _killStacks + data._Cs * 1.2;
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

            label2.Text = $"Stack Calculation: {_killStacks:F1} + {data._Cs} / 4.0 + {_ObjStacks} = {(_killStacks + data._Cs / 4.0 + _ObjStacks):F1}";
            label3.Text = $"CS: {data._Cs}";

            if (data._Cs <= 0)
            {
                _killStacks = 0;
            }
            return _killStacks + data._Cs / 4.0 + _ObjStacks;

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

                string _PlayerRiotID = doc.RootElement.GetProperty("riotId").GetString() ?? "";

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

                double _CurrentMana = doc.RootElement
                    .GetProperty("championStats")
                    .GetProperty("resourceValue")
                    .GetDouble();

                string jsonEvent = await _http.GetStringAsync("https://127.0.0.1:2999/liveclientdata/eventdata");
                using JsonDocument docEvent = JsonDocument.Parse(jsonEvent);
                // Clone() so the element stays valid after docEvent is disposed
                JsonElement events = docEvent.RootElement.GetProperty("Events").Clone();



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
                _PlayerName = _PlayerRiotID.Split('#')[0];

                _GameActive = true;

                //int _Kills, double _Cs, int _Level, double _Gametime, bool _HasUlt
                return new GameSnapshot(_Kills, _Cs, _Level, _GameTime, _HasUlt,
                    _Champion, BonusAD(_AD, _Level), _CurrentHP, _MaxHP, _AP, events, _CurrentMana);
            }
            catch (Exception ex)
            {
                if (!_GameActive)
                {
                    System.Diagnostics.Debug.WriteLine($"Snapshot failed: {ex}");

                    return new GameSnapshot(0, 0, 0, 0, false, string.Empty, 0, 0, 0, 0, default, 0);
                }
                else if (_GameActive)
                {
                    //GameSummary();
                }
                System.Diagnostics.Debug.WriteLine($"Snapshot failed: {ex}");
                

                return new GameSnapshot(0, 0, 0, 0, false, string.Empty, 0, 0, 0, 0, default, 0);
            }
        }

        private double BonusAD(double _CurrentAD, int _Level)
        {
            double BaseAdAtLevel = baseAd + growth * (_Level - 1) * (0.7025 + 0.0175 * (_Level - 1));
            double bonusAd = _CurrentAD - BaseAdAtLevel;
            return bonusAd;
        }

        int _XSlot = 0;
        private void ObjIcon(string ObjType)
        {
            
            Image icon = ObjType switch
            {
                "Fire" => Properties.Resources.Obj_Infernal_Drake_Icon,
                "Earth" => Properties.Resources.Obj_Mountain_Drake_Icon,
                "Water" => Properties.Resources.Obj_Ocean_Drake_Icon,
                "Cloud" => Properties.Resources.Obj_Cloud_Drake_Icon,
                "Hextech" => Properties.Resources.Obj_Hextech_Drake_Icon,
                "Chemtech" => Properties.Resources.Obj_Chemtech_Drake_Icon,
                "Elder" => Properties.Resources.Obj_Elder_Dragon_Icon,
                "Baron" => Properties.Resources.Obj_Baron_Nashor_Icon,
                "Herald" => Properties.Resources.Obj_Rift_Herald_Icon,
                "Horde" => Properties.Resources.Obj_Voidgrubs_Icon,
                _ => null
            };

            if (icon == null) return; // unknown type

            foreach (PictureBox box in objBoxes)
            {
                if (box.Image == null)
                {
                    box.Image = icon;
                    box.Location = new Point(70 + _XSlot * 70, 30);
                    _XSlot++;
                    return; // stop after filling the first free one
                }
            }
        }

        private async Task CheckObjectiveAsync(GameSnapshot data)
        {
            // Snapshot failed (default element) or no event list yet
            if (data.Objs.ValueKind != JsonValueKind.Array) return;

            int total = data.Objs.GetArrayLength();
            if (total < _EventsSeen) // the list shrank, so a new game started
            {
                _EventsSeen = 0;
                _ObjStacks = 0;
                foreach (var b in objBoxes) b.Image = null; // clear last game's icons
            }

            int index = 0;
            foreach (JsonElement evt in data.Objs.EnumerateArray())
            {
                if (index++ < _EventsSeen) continue; // already handled

                string name = evt.GetProperty("EventName").GetString() ?? "";
                // Only DragonKill events have a DragonType
                string DragType = evt.TryGetProperty("DragonType", out JsonElement dragProp)
                    ? dragProp.GetString() ?? ""
                    : "";
                switch (name)
                {
                    case "DragonKill":
                        switch (DragType)
                        {
                            case "Infernal":
                                ObjIcon("Infernal");
                                break;
                            case "Mountain":
                                ObjIcon("Mountain");
                                break;
                            case "Ocean":
                                ObjIcon("Ocean");
                                break;
                            case "Cloud":
                                ObjIcon("Cloud");
                                break;
                            case "Hextech":
                                ObjIcon("Hextech");
                                break;
                            case "Chemtech":
                                ObjIcon("Chemtech");
                                break;
                            case "Elder":
                                ObjIcon("Elder");
                                break;
                        }
                        break;
                    case "BaronKill":
                        ObjIcon("Baron");
                        break;
                    case "HeraldKill":
                        ObjIcon("Herald");
                        break;
                    case "HordeKill":
                        ObjIcon("Horde");
                        break;
                    default:
                        continue; // not an objective we care about
                }
                double stacks = name switch 
                {
                    "DragonKill" or "BaronKill" or "HeraldKill" => EpicMonsterStacks(data._SummonerName),
                    "HordeKill" => GrubStacks(data._SummonerName),
                    _ => 0
                };
                if (stacks == 0) continue;

                bool iKilled = evt.TryGetProperty("KillerName", out JsonElement killer)
                    && killer.GetString() == _PlayerName;
                bool iAssisted = evt.TryGetProperty("Assisters", out JsonElement assisters)
                    && assisters.EnumerateArray().Any(a => a.GetString() == _PlayerName);

                System.Diagnostics.Debug.WriteLine($"{name}: killer={killer}, me={_PlayerName}");

                if (iKilled || iAssisted) _ObjStacks += stacks;
            }
            _EventsSeen = total;

        }

        private double GrubStacks(string CharName)
        {
            switch (CharName)
            {
                case "Bel'Veth":
                    return 2;
                case "Shyvana":
                    return 1;
            }
            return 0;
        }

        private double EpicMonsterStacks(string CharName)
        {
            switch (CharName)
            {
                case "Bel'Veth":
                    return 3;
                case "Shyvana":
                    return 3;
            }
            return 0;
        }
    }
}
