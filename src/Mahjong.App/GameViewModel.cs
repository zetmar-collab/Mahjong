using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media;
using Mahjong.Core;

namespace Mahjong.App;

public sealed class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) => execute();
    public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
}

public sealed partial class GameViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? BoardChanged;
    public event Action? ScreenChanged;
    public string DataDirectory { get; }
    public string AssetDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "Assets");
    public string SavePath => Path.Combine(DataDirectory, "game.json");
    public string ResultsPath => Path.Combine(DataDirectory, "results.json");
    public List<GameResult> Results { get; private set; } = [];
    public CustomBackground CustomBackground { get; }
    public bool ResultSaved => Game != null && Results.Any(r => r.GameId == Game.GameId && r.NameConfirmed);
    public bool CanSaveResult => Game?.Tiles.Count == 0 && Game.Family == null && !ResultSaved;
    public Preferences Preferences { get; }
    public Localizer Text { get; }
    public List<Layout> Layouts { get; }
    public GameState? Game { get; private set; }
    public string Screen { get; private set; } = "menu";
    public int? Selected { get; private set; }
    public Pair? Highlight { get; private set; }
    public bool Paused { get; private set; }
    public bool Busy { get; private set; }
    public bool HasSave => Game != null;
    public bool IsZen => Game?.Zen == true;
    public bool Playing => Screen == "game" && Game != null && !Paused && !Busy && Game.Tiles.Count > 0;
    public string Status { get; private set; } = "";
    string statusKey = "ready";
    public string Clock => GameTime.Format(Game?.Seconds ?? 0);
    public bool CanStart => !Busy;
    public string Remaining => Text.Number(Game?.Tiles.Count ?? 0, "tile");
    List<Pair>? pairs;
    public IReadOnlyList<Pair> AvailablePairs => pairs ??= Game == null ? [] : Rules.Pairs(Game);
    public string PairCount => Text.Number(AvailablePairs.Count, "pair");
    public double Progress => Game == null ? 0 : 100.0 * (Game.Initial.Count - Game.Tiles.Count) / Game.Initial.Count;
    public string ProgressLabel => Text["progress"] + " Â· " + Progress.ToString("0") + "%";
    public string FamilyTurn => Game?.Family is { } family ? Game.Tiles.Count == 0 ? FamilyWinner : Text["turn"] + ": " + family.Players[family.Turn].Name : "";
    public string FamilySummary => Game?.Family is { } family ? string.Join("   Â·   ", family.Players.Select((p, i) =>
        (i == family.Turn && Game.Tiles.Count > 0 ? "â–¶ " : "") + p.Name + ": " + p.Points)) : "";
    public string FamilyWinner => Game?.Family is { } family ? Text["familyWinners"] + ": " + string.Join(", ", family.Winners.Select(p => p.Name)) : "";
    public string HintCount => (Game?.Hints ?? 0).ToString();
    public string ShuffleLabel => $"{Text["shuffle"]} ({(Game?.ShuffleUsed == true ? 0 : 1)})";
    public string HintLabel => Text["hint"] + "   H";
    public string PauseLabel => Text[Paused ? "resume" : "pause"];
    public bool CanShuffle => Playing && Game?.ShuffleUsed == false;
    public bool CanUndo => Playing && Game!.Family == null && Game.Moves.Count > 0;
    int hintIndex;
    readonly Stopwatch clock = Stopwatch.StartNew();
    long lastTick;
    readonly MediaPlayer player = new();
    readonly SaveQueue writes;
    public ICommand HintCommand { get; }
    public ICommand ShuffleCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand UndoCommand { get; }
    bool preserveUnreadableSave;
    public GameViewModel(string? dataDirectory = null)
    {
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        writes = new(ex => { Log("save", ex); dispatcher.BeginInvoke(new Action(() => SetStatus("saveError"))); });
        DataDirectory = dataDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuietMahjong");
        CustomBackground = new(DataDirectory);
        Layouts = Catalog.LoadLayouts(Path.Combine(AssetDirectory, "layouts.json"));
        try { Preferences = JsonSerializer.Deserialize<Preferences>(Storage.ReadBounded(Path.Combine(DataDirectory, "settings.json"), 65536), Storage.Json) ?? new(); }
        catch { Preferences = new(); }
        if (Preferences.Language is not ("pl" or "en")) Preferences.Language = "en";
        if (Preferences.Theme is not ("dark" or "light" or "contrast")) Preferences.Theme = "dark";
        if (Preferences.Background is not ("felt" or "wood" or "forest" or "paper" or "minimal" or "custom")) Preferences.Background = "felt";
        if (!Catalog.Sets.Contains(Preferences.Set)) Preferences.Set = "geometry";
        Preferences.Designs = (Preferences.Designs ?? []).Where(id=>Workshop.Decode(id)!=null).Distinct().Take(64).ToList();
        foreach (var id in Preferences.Designs) Layouts.Add(Workshop.Decode(id)!);
        if (!Layouts.Any(l => l.Id == Preferences.Layout)) Preferences.Layout = "turtle";
        Preferences.Volume = double.IsFinite(Preferences.Volume) ? Math.Clamp(Preferences.Volume, 0, 1) : .35;
        Preferences.Zoom = double.IsFinite(Preferences.Zoom) ? Math.Clamp(Preferences.Zoom, 1, 3) : 1;
        Text = new(AssetDirectory, Preferences.Language);
        if (!CustomBackground.Load() && Preferences.Background == "custom")
        {
            Preferences.Background = "felt"; SetStatus("customBackgroundMissing");
        }
        LoadResults();
        if (File.Exists(SavePath))
        {
            if (Storage.Load(SavePath, Layouts, out var saved)) Game = saved;
            else { preserveUnreadableSave=true; SetStatus("loadError"); }
        }
        HintCommand = new RelayCommand(Hint, () => Playing);
        ShuffleCommand = new RelayCommand(async () => await Shuffle(), () => CanShuffle);
        PauseCommand = new RelayCommand(TogglePause, () => Screen == "game" && Game?.Tiles.Count > 0 && !Busy);
        UndoCommand = new RelayCommand(Undo, () => CanUndo);
        if (Game?.Tiles.Count == 0 && !Results.Any(r=>r.GameId==Game.GameId)) RecordVictory();
        player.MediaFailed += (_, _) => { };
    }
    public void Notify([CallerMemberName] string? property = null) => PropertyChanged?.Invoke(this, new(property));
    public void Refresh()
    {
        Notify(nameof(CanStart));
        foreach (var key in new[] { nameof(Progress), nameof(ProgressLabel), nameof(FamilyTurn), nameof(FamilySummary), nameof(FamilyWinner), nameof(CanUndo), nameof(Busy), nameof(Playing) }) Notify(key);
        foreach (var key in new[] { nameof(Clock), nameof(Remaining), nameof(PairCount), nameof(HintCount), nameof(ShuffleLabel), nameof(HintLabel), nameof(PauseLabel), nameof(Status), nameof(HasSave), nameof(CanShuffle) }) Notify(key);
        CommandManager.InvalidateRequerySuggested();
    }
    public void Tick()
    {
        long now = clock.ElapsedMilliseconds;
        if (Playing && !IsZen) Game!.Seconds = Math.Min(GameTime.MaxSeconds, Game.Seconds + (now - lastTick) / 1000.0);
        lastTick = now;
        Notify(nameof(Clock));
    }
    public void SetStatus(string key) { statusKey = key; Status = Text[key]; Notify(nameof(Status)); }
    public void Navigate(string screen)
    {
        Tick();
        if (Screen == "game") Save();
        Screen = screen;
        if (screen == "game") { lastTick = clock.ElapsedMilliseconds; }
        SyncAudio(); ScreenChanged?.Invoke(); Refresh();
        if (screen == "game") BoardChanged?.Invoke();
    }
    void PreserveOriginal()
    {
            if (preserveUnreadableSave && File.Exists(SavePath))
            {
                string folder = Path.Combine(DataDirectory,"Backups",Guid.NewGuid().ToString("N"),"previous");
                Directory.CreateDirectory(folder);
                File.Copy(SavePath,Path.Combine(folder,"game.json"));
                preserveUnreadableSave=false;
            }
    }
    public async Task NewGame(bool replay = false, string? dealCode = null, DateOnly? daily = null, string[]? players = null, bool competitive = false, int rounds = 1, bool nextRound = false)
    {
        if (Busy) return;
        Busy = true; SetStatus("working"); Refresh();
        try
        {
            var family = players == null ? null : FamilyMatch.Create(players);
            if (family != null) { family.Competitive = competitive || rounds > 1; family.Rounds = rounds; }
            GameState next;
            if (nextRound && Game?.Family != null && Game.Tiles.Count == 0)
            {
                family = Game.Family.NextRound();
                var current = Game;
                next = await Task.Run(() => Generator.New(new Layout(current.LayoutId,current.Positions.Count,current.Positions), current.SetId, Random.Shared.Next()));
            }
            else if (dealCode != null) next = await Task.Run(() => DealCode.Decode(dealCode, Layouts));
            else if (daily != null) next = await Task.Run(() => DealCode.Daily(daily.Value, Layouts));
            else if (replay && Game != null)
            {
                var old = Game;
                next = new() { LayoutId = old.LayoutId, SetId = old.SetId, Seed = old.Seed, Positions = old.Positions.ToList(),
                    Initial = new(old.Initial), Tiles = new(old.Initial), InitialSolution = old.InitialSolution.ToList(), ChallengeDate = old.ChallengeDate,
                    Family = old.Family?.Restart() };
                next.Solution = next.InitialSolution.ToList();
            }
            else
            {
                var layout = Layouts.Single(l => l.Id == Preferences.Layout);
                var set = Preferences.Set;
                int seed = Random.Shared.Next();
                next = await Task.Run(() => Generator.New(layout, set, seed));
            }
            if (family != null) next.Family = family;
            if(preserveUnreadableSave) await Task.Run(PreserveOriginal);
            next.Zen = Preferences.Zen && next.Family == null && next.ChallengeDate == null; next.Version = 2;
            if (Preferences.Started < int.MaxValue) Preferences.Started = Math.Max(Preferences.Started, Results.Count) + 1;
            Game = next; if (Preferences.LargeTiles) Preferences.Zoom = 1.5; SavePreferences(); pairs = null; Selected = null; Highlight = null; hintIndex = 0; Paused = false;
            SetStatus("ready"); Save(); Navigate("game");
        }
        catch (Exception ex) { Log("generation", ex); SetStatus(players != null && ex is ArgumentException ? "familyNamesError" : "generationError"); }
        finally { Busy = false; lastTick = clock.ElapsedMilliseconds; SyncAudio(); Refresh(); BoardChanged?.Invoke(); }
    }
    public void Choose(int id)
    {
        if (!Playing || !Game!.Tiles.ContainsKey(id)) return;
        Tick();
        var active = Rules.Active(Game);
        if (!Rules.Free(active.Single(p => p.Id == id), active)) { SetStatus("blocked"); Play("blocked"); return; }
        Highlight = null;
        if (Selected == id) Selected = null;
        else if (Selected is int first && GameActions.Remove(Game, first, id))
        {
            pairs = null; Selected = null; hintIndex = 0; Play("remove"); CheckState(); Save();
        }
        else { Selected = id; SetStatus("ready"); Play("select"); }
        Refresh(); BoardChanged?.Invoke();
    }
    void CheckState()
    {
        if (Game!.Tiles.Count == 0) { SyncAudio(); Game.CompletedAt ??= DateTimeOffset.UtcNow; Save(); SetStatus("won"); Play("win"); RecordVictory(); }
        else if (AvailablePairs.Count == 0) { SetStatus(Game.ShuffleUsed ? "noMovesEnd" : "noMovesShuffle"); Play("stuck"); }
        else SetStatus("ready");
    }
    public Task PendingResult { get; private set; } = Task.CompletedTask;
    void RecordVictory()
    {
        if (!Results.Any(r=>r.GameId==Game!.GameId)) PendingResult=WriteResult("",true);
    }
    async Task<bool> WriteResult(string name,bool automatic)
    {
        var game=Game!;
        Busy=true; Refresh();
        try
        {
            var result=await Task.Run(()=>ResultStore.SaveFinished(ResultsPath,game,name,automatic:automatic));
            int index=Results.FindIndex(r=>r.GameId==result.GameId);
            if(index<0) Results.Insert(0,result); else Results[index]=result;
            SetStatus(automatic?"won":"resultSaved");
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or InvalidDataException)
        { Log("result",ex); SetStatus("resultSaveError"); return false; }
        finally { Busy=false;Refresh();BoardChanged?.Invoke(); }
    }
    internal async Task RunFileAction(Action work)
    {
        if(Busy)return;
        Busy=true; Refresh(); SetStatus("working");
        try
        {
            Save(); SavePreferences();
            await Task.Run(()=>{if(!FlushSaves()) throw new IOException(); work();});
        }
        finally {Busy=false;Refresh();}
    }
    public void Undo()
    {
        if (!CanUndo || !GameActions.Undo(Game!)) return;
        pairs = null; Selected = null; Highlight = null; hintIndex = 0;
        SetStatus("undone"); Save(); Refresh(); BoardChanged?.Invoke();
    }
    public void Hint() => _ = HintAsync();
    public async Task HintAsync()
    {
        if (!Playing) return;
        var legal = AvailablePairs;
        if (legal.Count == 0) { CheckState(); return; }
        Selected = null;
        bool fallback = false;
        if (Preferences.HintMode is 1 or 2)
        {
            Tick(); Busy = true; SetStatus("working"); Refresh();
            try
            {
                var game = Game!;
                var expert = Preferences.HintMode == 2;
                var verified = expert ? await Task.Run(() => Coaching.Expert(game)) : null;
                fallback = expert && verified == null;
                Highlight = verified ?? await Task.Run(() => Coaching.Strategic(game, legal));
            }
            finally { Busy = false; lastTick = clock.ElapsedMilliseconds; Refresh(); }
        }
        else Highlight = legal[hintIndex % legal.Count];
        if (Game!.Family != null) Game.Family.AssistedTurn = true;
        hintIndex = (hintIndex + 1) % legal.Count;
        if (Game!.Hints < int.MaxValue) Game.Hints++;
        SetStatus(fallback ? "hintFallback" : "hintStatus"); Play("hint"); Save(); Refresh(); BoardChanged?.Invoke();
    }
    public async Task Shuffle()
    {
        if (!CanShuffle) return;
        Tick(); Busy = true; SetStatus("working"); Refresh();
        try
        {
            // Work on a private snapshot: UI never observes a partially changed board.
            var copy = JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(Game, Storage.Json), Storage.Json)!;
            bool success = await Task.Run(() => Generator.Shuffle(copy, Random.Shared.Next()));
            if (success) { if (copy.Family != null) copy.Family.AssistedTurn = true; Game = copy; pairs = null; Selected = null; Highlight = null; hintIndex = 0; SetStatus("shuffleDone"); Play("shuffle"); Save(); }
            else SetStatus("shuffleFailed");
        }
        catch (Exception ex) { Log("shuffle", ex); SetStatus("shuffleFailed"); }
        finally { Busy = false; lastTick = clock.ElapsedMilliseconds; SyncAudio(); Refresh(); BoardChanged?.Invoke(); }
    }
    public void TogglePause()
    {
        if (Busy || Screen != "game" || Game?.Tiles.Count is null or 0) return;
        Tick(); Paused = !Paused; SyncAudio(); lastTick = clock.ElapsedMilliseconds;
        Save(); Refresh(); BoardChanged?.Invoke();
    }
    public void PassTurn()
    {
        if (!Playing || Game?.Family == null) return;
        Tick(); Game.Family.Pass(); Game.Family.TurnStart = Game.Seconds; Selected = null; Highlight = null;
        SetStatus("turnPassed"); Save(); Refresh(); BoardChanged?.Invoke();
    }
    public void ChangeLanguage(string language)
    {
        Preferences.Language = language; Text.Language = language;
        Status = Text[statusKey]; SavePreferences(); Refresh(); ScreenChanged?.Invoke(); BoardChanged?.Invoke();
    }
    public void Save()
    {
        if (Game == null) return;
        try { writes.Enqueue(SavePath, Game); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { SetStatus("saveError"); }
    }
    public void SavePreferences()
    {
        SyncAudio();
        try { writes.Enqueue(Path.Combine(DataDirectory, "settings.json"), Preferences); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { SetStatus("saveError"); }
    }
    public void LoadResults()
    {
        try { Results = ResultStore.Load(ResultsPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { SetStatus("resultsLoadError"); }
    }
    public Task<bool> SaveResult(string player)
        => !Busy && CanSaveResult ? WriteResult(player,false) : Task.FromResult(false);
    public async Task<bool> ImportBackground(string path)
    {
        if (Busy) return false;
        Tick(); Busy = true; Refresh();
        try
        {
            await Task.Run(() => CustomBackground.Import(path));
            Preferences.Background = "custom"; SavePreferences(); SetStatus("customBackgroundLoaded");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException or FileFormatException or InvalidDataException)
        { SetStatus("customBackgroundError"); return false; }
        finally { Busy = false; lastTick = clock.ElapsedMilliseconds; Refresh(); }
    }
    public void Play(string name)
    {
        if (Preferences.Muted || Preferences.Volume <= 0) return;
        try { player.Stop(); player.Open(new Uri(Path.Combine(AssetDirectory, "audio", name + ".wav"))); player.Volume = Preferences.Volume; player.Play(); }
        catch { /* Unavailable audio must not affect play. */ }
    }
    void Log(string operation, Exception error)
    {
        // Exception types only: no player names, image paths or saved data.
        try
        {
            string path = Path.Combine(DataDirectory, "diagnostics.log");
            Directory.CreateDirectory(DataDirectory);
            if (File.Exists(path) && new FileInfo(path).Length > 65536) File.WriteAllText(path, "");
            File.AppendAllText(path, $"{DateTimeOffset.UtcNow:O} {operation} {error.GetType().Name}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
    public bool FlushSaves() => writes.Flush();
    public bool Close(bool save = true)
    {
        if (save) { Tick(); Save(); SavePreferences(); }
        if (!FlushSaves()) return false;
        ambient.Close(); player.Close(); return true;
    }
}
