using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using Mahjong.Core;

namespace Mahjong.App;

public sealed partial class GameViewModel
{
    internal string Slot(int index) => Path.Combine(DataDirectory, $"slot-{index}.json");
    internal void Resume(GameState saved)
    {
        if (Busy) return;
        try { PreserveOriginal(); }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){SetStatus("saveError");return;}
        if(Results.Any(r=>r.GameId==saved.GameId))
        {
            saved.GameId=Guid.NewGuid();
            if(Preferences.Started<int.MaxValue) Preferences.Started++;
            SavePreferences();
        }
        Game=saved; pairs=null; Selected=null; Highlight=null; Paused=false; hintIndex=0;
        SetStatus("ready"); Save(); Navigate("game");
    }
}

public partial class MainWindow
{
    string profileRoot = "";
    string L(string pl,string en) => Vm.Text.Language=="pl" ? pl : en;
    string ProfileName => Vm.DataDirectory==profileRoot ? L("Domowy","Home") : ReadProfile(Vm.DataDirectory) ?? "?";
    static string? ReadProfile(string folder)
    {
        try
        {
            var name=JsonSerializer.Deserialize<string>(Storage.ReadBounded(Path.Combine(folder,"name.json"),1024));
            return FamilyMatch.ValidName(name) ? name : null;
        }
        catch(Exception ex) when(DataError(ex)) { return null; }
    }

    internal void UseProfile(string folder)
    {
        if(Vm.Busy || folder==Vm.DataDirectory) return;
        try
        {
            var next=new GameViewModel(folder);
            if(!Vm.Close()) { next.Close(false); Vm.SetStatus("saveError"); return; }
            Vm.BoardChanged-=DrawBoard; Vm.ScreenChanged-=RenderScreen;
            Vm=next; DataContext=next; Vm.BoardChanged+=DrawBoard; Vm.ScreenChanged+=RenderScreen;
            familyMode=false; competitive=false; rounds=1; Array.Clear(familyNames);
            archiveRows=null;resultLayout="all"; settingsReturn="menu"; design.Clear();
            ApplyTheme(); RenderScreen();
        }
        catch(Exception ex) when(DataError(ex)) { Vm.SetStatus("loadError"); }
    }

    void RenderLibrary()
    {
        var page=Page(L("Profile i zapisy","Profiles and saves"),L("Aktywny profil","Active profile")+" · "+ProfileName);
        var profiles=new WrapPanel();
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"Home","Domowy"};
        profiles.Children.Add(Button(L("Domowy","Home"),()=>UseProfile(profileRoot),profileRoot==Vm.DataDirectory));
        var root=Path.Combine(profileRoot,"Profiles");
        try
        {
            if(Directory.Exists(root))
                foreach(var folder in Directory.GetDirectories(root))
                    if(Guid.TryParseExact(Path.GetFileName(folder),"N",out _) && ReadProfile(folder) is string name)
                    {
                        names.Add(name);
                        profiles.Children.Add(Button(name,()=>UseProfile(folder),folder==Vm.DataDirectory));
                    }
        }
        catch(Exception ex) when(DataError(ex)){Vm.SetStatus("loadError");}
        page.Children.Add(profiles);
        page.Children.Add(Text(T("playerName"),14,"Muted"));
        var form=new WrapPanel();
        var input=new TextBox{MaxLength=24,Width=230,Margin=new(4),Padding=new(8)};
        AutomationProperties.SetName(input,T("playerName")); form.Children.Add(input);
        var message=Text("",15,"AccentText"); Bind(message,TextBlock.TextProperty,nameof(Vm.Status));
        form.Children.Add(Button(L("Utwórz profil","Create profile"),()=>{
            string name=input.Text.Trim();
            if(!FamilyMatch.ValidName(name) || names.Contains(name))
            { MessageBox.Show(L("Wpisz unikalne imię (1–24 znaki).","Enter a unique name (1–24 characters)."));return; }
            try
            {
                string folder=Path.Combine(root,Guid.NewGuid().ToString("N"));
                Storage.Atomic(Path.Combine(folder,"name.json"),name);
                Storage.Atomic(Path.Combine(folder,"settings.json"),new Preferences{Language=Vm.Text.Language,CheckUpdates=Vm.Preferences.CheckUpdates});
                UseProfile(folder);
            }
            catch(Exception ex) when(DataError(ex)){Vm.SetStatus("saveError");}
        }));
        page.Children.Add(form);page.Children.Add(message);
        page.Children.Add(TitleText(L("Zapisane partie","Saved games"),24));
        page.Children.Add(Text(L("Zapisz bieżącą pozycję w jednym z pięciu miejsc. Po wznowieniu gra używa zwykłego autozapisu.","Save the current position in one of five slots. Resuming uses the regular autosave."),14,"Muted"));
        for(int i=1;i<=5;i++)
        {
            var path=Vm.Slot(i);
            bool exists=File.Exists(path);
            GameState? saved=null;
            if(exists) Storage.Load(path,Vm.Layouts,out saved);
            var row=new DockPanel{Margin=new(0,6,0,0)};
            var save=Button(L("Zapisz tutaj","Save here"),()=>{
                if(Vm.Game==null || (File.Exists(path) && !ConfirmSlot()))return;
                try { Storage.Atomic(path,Vm.Game,4194304); RenderScreen(); }
                catch(Exception ex) when(DataError(ex)){Vm.SetStatus("saveError");}
            });
            save.IsEnabled=Vm.Game?.Tiles.Count>0;
            DockPanel.SetDock(save,Dock.Right);row.Children.Add(save);
            if(saved!=null)
            {
                var load=Button(T("continue"),()=>ConfirmReplace(()=>{Vm.Resume(saved);return Task.CompletedTask;}));
                DockPanel.SetDock(load,Dock.Right);row.Children.Add(load);
            }
            var detail=saved==null ? exists ? T("loadError") : "—" :
                T(saved.LayoutId)+" · "+T(saved.SetId)+" · "+Vm.Text.Number(saved.Tiles.Count,"tile")+" · "+(saved.Zen?"Zen":GameTime.Format(saved.Seconds));
            var label=Text(i+"    "+detail,16);label.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(label);
            page.Children.Add(row);
        }
        page.Children.Add(Button(T("back"),()=>Vm.Navigate("menu")));
    }
    bool ConfirmSlot()=>MessageBox.Show(L("Zastąpić zapis w tym miejscu?","Replace this saved position?"),Title,
        MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
}