using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Mahjong.Core;
using Microsoft.Win32;
using System.Globalization;

namespace Mahjong.App;

public partial class MainWindow
{
    void RenderSettings()
    {
        var page=Page(T("settings"),T("settingsIntro"));
        var cols=new Grid();cols.ColumnDefinitions.Add(new(){Width=new(1,GridUnitType.Star)});cols.ColumnDefinitions.Add(new(){Width=new(1,GridUnitType.Star)});
        var left=new StackPanel{Margin=new(0,0,10,0)};var right=new StackPanel{Margin=new(10,0,0,0)};Grid.SetColumn(right,1);cols.Children.Add(left);cols.Children.Add(right);
        var appearance=new StackPanel();
        appearance.Children.Add(Field(T("language"),Combo(["pl","en"],Vm.Preferences.Language,id=>Vm.ChangeLanguage(id),id=>id=="pl"?"Polski":"English")));
        appearance.Children.Add(Field(T("theme"),Combo(["light","dark","contrast"],Vm.Preferences.Theme,id=>{Vm.Preferences.Theme=id;Vm.SavePreferences();ApplyTheme();RenderScreen();})));
        appearance.Children.Add(Field(T("tileSet"),Combo(Catalog.Sets,Vm.Preferences.Set,id=>{Vm.Preferences.Set=id;Vm.SavePreferences();})));
        appearance.Children.Add(Text(T("nextGame"),13,"Muted"));
        appearance.Children.Add(Check("zenMode",Vm.Preferences.Zen,v=>Vm.Preferences.Zen=v));
        appearance.Children.Add(Check("ambience",Vm.Preferences.Ambience,v=>Vm.Preferences.Ambience=v));
        appearance.Children.Add(Check("largeTiles",Vm.Preferences.LargeTiles,v=>Vm.Preferences.LargeTiles=v));
        appearance.Children.Add(Field(T("hint"),Combo(["hintBasic","hintStrategy","hintExpert"],new[]{"hintBasic","hintStrategy","hintExpert"}[Math.Clamp(Vm.Preferences.HintMode,0,2)],id=>{Vm.Preferences.HintMode=id=="hintExpert"?2:id=="hintStrategy"?1:0;Vm.SavePreferences();})));
        appearance.Children.Add(Check("labels",Vm.Preferences.Labels,v=>Vm.Preferences.Labels=v));appearance.Children.Add(Check("reducedMotion",Vm.Preferences.ReducedMotion,v=>Vm.Preferences.ReducedMotion=v));
        left.Children.Add(Section(T("appearance"),appearance));
        var audio=new StackPanel();audio.Children.Add(Check("mute",Vm.Preferences.Muted,v=>Vm.Preferences.Muted=v));audio.Children.Add(Text(T("volume"),14,"Muted"));
        var slider=new Slider{Minimum=0,Maximum=1,Value=Vm.Preferences.Volume,TickFrequency=.1,IsSnapToTickEnabled=true};AutomationProperties.SetName(slider,T("volume"));
        var debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        debounce.Tick+=(_,_)=>{debounce.Stop(); if(slider.IsLoaded)Vm.SavePreferences();};
        slider.ValueChanged+=(_,_)=>{Vm.Preferences.Volume=slider.Value;debounce.Stop();debounce.Start();};
        slider.Unloaded+=(_,_)=>debounce.Stop();slider.PreviewMouseLeftButtonUp+=(_,_)=>Vm.Play("select");audio.Children.Add(slider);left.Children.Add(Section(T("sound"),audio));
        var backgrounds=new StackPanel();backgrounds.Children.Add(Text(T("backgroundIntro"),13,"Muted"));var swatches=new WrapPanel{Margin=new(0,12,0,8)};
        foreach(var id in new[]{"felt","wood","forest","paper","minimal"})
        {
            var preview=new StackPanel();preview.Children.Add(new Border{Width=112,Height=52,Background=BackgroundArt.Create(id),CornerRadius=new(6)});
            var label=Text(T(id),12);label.Margin=new(0,8,0,0);preview.Children.Add(label);
            if(Vm.Preferences.Background==id)preview.Children.Add(Text(T("chosen"),12,"AccentText"));
            var choose=Button("",()=>{Vm.Preferences.Background=id;Vm.SavePreferences();RenderScreen();});choose.Content=preview;choose.Padding=new(10);AutomationProperties.SetName(choose,T(id)+(Vm.Preferences.Background==id?", "+T("chosen"):""));
            if(Vm.Preferences.Background==id){choose.BorderBrush=R("AccentText");choose.Background=R("SelectedSurface");}swatches.Children.Add(choose);
        }
        backgrounds.Children.Add(swatches);backgrounds.Children.Add(Button(T("chooseBackground"),ChooseBackground));backgrounds.Children.Add(Text(T("customBackgroundHelp"),13,"Muted"));
        if(Vm.CustomBackground.Available)
        {
            var preview=new StackPanel{Orientation=Orientation.Horizontal};preview.Children.Add(new Border{Width=84,Height=44,Background=Vm.CustomBackground.Brush,CornerRadius=new(5),Margin=new(0,0,12,0)});preview.Children.Add(Text(T("customBackground"),14));
            var select=Button("",()=>{Vm.Preferences.Background="custom";Vm.SavePreferences();RenderScreen();});select.Content=preview;AutomationProperties.SetName(select,T("customBackground"));if(Vm.Preferences.Background=="custom")select.BorderBrush=R("AccentText");backgrounds.Children.Add(select);
        }
        right.Children.Add(Section(T("background"),backgrounds));
        right.Children.Add(UpdateSettings());
        var backup=new StackPanel();backup.Children.Add(Text(T("backupHelp"),13,"Muted"));var files=new WrapPanel{Margin=new(0,12,0,0)};files.Children.Add(Button(T("exportData"),ExportData));files.Children.Add(Button(T("importData"),ImportData));backup.Children.Add(files);right.Children.Add(Section(T("dataBackup"),backup));
        page.Children.Add(cols);
        var status=Text("",13,"Muted");Bind(status,TextBlock.TextProperty,nameof(Vm.Status));page.Children.Add(status);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};actions.Children.Add(Button(T("back"),()=>Vm.Navigate(settingsReturn)));page.Children.Add(actions);DockActions(page,actions);
    }
    async void ChooseBackground()
    {
        if(Vm.Busy) return;
        var dialog=new OpenFileDialog {Title=T("chooseBackground"),Filter=T("imageFilter"),CheckFileExists=true,Multiselect=false};
        if(dialog.ShowDialog(this)==true)
        {
            await Vm.ImportBackground(dialog.FileName);
            RenderScreen();
        }
    }
}
