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

public partial class MainWindow : Window
{
    internal GameViewModel Vm;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly Dictionary<int, Button> tileButtons = [];
    Grid? boardHost;
    string settingsReturn = "menu";
    bool confirming;
    Guid? celebratedGame;
    Guid? renderedGame;
    double renderedZoom;
    bool renderedBusy;
    string T(string key) => key.StartsWith("grid-",StringComparison.Ordinal)
        ? key.EndsWith("Level",StringComparison.Ordinal) ? Vm.Text["editor"] : Vm.Text["customGrid"]+" "+key[5..Math.Min(key.Length,11)]+"…"+key[^4..]
        : Vm.Text[key];
    Brush R(string key) => (Brush)FindResource(key);
    Brush BoardBackground() => Vm.Preferences.Background == "custom" ? Vm.CustomBackground.Brush ?? BackgroundArt.Create("felt") : BackgroundArt.Create(Vm.Preferences.Background);
    public MainWindow()
    {
        InitializeComponent();
        string? smokePath = Environment.GetCommandLineArgs().Contains("--smoke") ? Path.Combine(AppContext.BaseDirectory, "SmokeData") : null;
        if(smokePath != null) { ShowActivated=false; ShowInTaskbar=false; WindowStartupLocation=WindowStartupLocation.Manual; Left=-10000; Top=-10000; }
        Vm = new(smokePath); profileRoot=Vm.DataDirectory; DataContext = Vm;
        Vm.BoardChanged += DrawBoard;
        Vm.ScreenChanged += RenderScreen;
        timer.Tick += (_, _) => Vm.Tick(); timer.Start();
        ApplyTheme(); RenderScreen();
        Loaded += async (_, _) => { if (smokePath != null) await Smoke.Run(this, Vm); else StartUpdateChecks(); };
    }
    TextBlock Text(string value, double size = 16, string brush = "Text") => new() { Text = value, FontSize = Math.Max(12,size), Foreground = R(brush=="Accent"?"AccentText":brush), TextWrapping = TextWrapping.Wrap };
    TextBlock TitleText(string value, double size = 34) => new() { Text = value, FontSize = size, FontFamily = new("Georgia"), Foreground = R("Text"), Margin = new(0, 8, 0, 12) };
    Button Button(string label, Action action, bool primary = false)
    {
        var b = new Button { Content = label, HorizontalContentAlignment = HorizontalAlignment.Center };
        AutomationProperties.SetName(b, label);
        if (primary) b.Style=(Style)FindResource("PrimaryButton");
        b.Click += (_, _) => action(); return b;
    }
    static void Bind(DependencyObject obj, DependencyProperty property, string path) => BindingOperations.SetBinding(obj, property, new Binding(path) { Mode = BindingMode.OneWay });
    internal void RefreshAppearance() { ApplyTheme(); RenderScreen(); }
    void ApplyTheme()
    {
        string[] values = Vm.Preferences.Theme switch
        {
            "light" => ["#F3F1E9", "#FFFFFF", "#203A30", "#52665B", "#82988A", "#264E3C", "#FFFFFF", "#264E3C", "#F8FAF6", "#E2EDDF", "#276650"],
            "contrast" => ["#000000", "#101010", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFE15B", "#000000", "#FFE15B", "#000000", "#333333", "#77EDFF"],
            _ => ["#102722", "#19372F", "#F7F3E8", "#B8C9BF", "#446357", "#E8C782", "#192D25", "#E8C782", "#112C24", "#2B4F40", "#91DCC5"]
        };
        string[] keys = ["Surface", "Panel", "Text", "Muted", "Line", "Accent", "AccentInk", "AccentText", "Input", "SelectedSurface", "Focus"];
        for(int i=0;i<keys.Length;i++) Application.Current.Resources[keys[i]] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(values[i]));
    }
    void RenderScreen()
    {
        SettingsButton.Content = T("settings"); Footer.Text = T("footer");
        AutomationProperties.SetName(FullscreenButton, T("fullscreen"));
        AutomationProperties.SetName(SettingsButton, T("settings"));
        LanguageButton.Content = Vm.Preferences.Language == "pl" ? "PL / EN" : "EN / PL";
        if(UpdateBanner.Visibility==Visibility.Visible) RenderUpdateBanner();
        ContentArea.Children.Clear(); boardHost = null; tileButtons.Clear();
        switch(Vm.Screen)
        {
            case "game": RenderGame(); break;
            case "new": RenderNew(); break;
            case "settings": RenderSettings(); break;
            case "help": RenderHelp(); break;
            case "results": RenderResults(); break;
            case "library": RenderLibrary(); break;
            case "stats": RenderStats(); break;
            case "calendar": RenderCalendar(); break;
            case "editor": RenderEditor(); break;
            case "tutorial": RenderTutorial(); break;
            default: RenderMenu(); break;
        }
    }
    ComboBox Combo(string[] ids,string selected,Action<string> change,Func<string,string>? label=null)
    {
        var combo=new ComboBox();foreach(var id in ids)combo.Items.Add(new ComboBoxItem{Content=label?.Invoke(id)??T(id),Tag=id});combo.SelectedIndex=Array.IndexOf(ids,selected);
        AutomationProperties.SetName(combo,string.Join(", ",ids.Select(id=>label?.Invoke(id)??T(id))));
        combo.SelectionChanged+=(_,_)=>{if(combo.SelectedItem is ComboBoxItem item)change((string)item.Tag);};return combo;
    }
    CheckBox Check(string key,bool value,Action<bool> change)
    {
        var c=new CheckBox {Content=T(key),IsChecked=value};AutomationProperties.SetName(c,T(key));c.Checked+=(_,_)=>{change(true);Vm.SavePreferences();};c.Unchecked+=(_,_)=>{change(false);Vm.SavePreferences();};return c;
    }
    void RenderHelp()
    {
        var p=Page(T("helpTitle"));p.Children.Add(Button(T("tutorial"),()=>{tutorialStep=0;tutorialGame=null;Vm.Navigate("tutorial");},true));var text=Text(T("helpText"),17);text.LineHeight=27;text.MaxWidth=900;text.HorizontalAlignment=HorizontalAlignment.Left;p.Children.Add(text);p.Children.Add(Button(T("back"),()=>Vm.Navigate("menu"),true));
    }
    void OpenSettings() {if(Vm.Busy || !ContentArea.IsEnabled)return;if(Vm.Screen!="settings")settingsReturn=Vm.Screen;Vm.Navigate("settings");}
    void Language_Click(object sender,RoutedEventArgs e) {if(!confirming && ContentArea.IsEnabled)Vm.ChangeLanguage(Vm.Preferences.Language=="pl"?"en":"pl");}
    void Settings_Click(object sender,RoutedEventArgs e) {if(!confirming)OpenSettings();}
    void Fullscreen_Click(object sender,RoutedEventArgs e)=>Fullscreen();
    void Fullscreen(){ if(WindowStyle==WindowStyle.None){WindowStyle=WindowStyle.SingleBorderWindow;WindowState=WindowState.Normal;}else{WindowStyle=WindowStyle.None;WindowState=WindowState.Maximized;} }
    void Window_KeyDown(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.F11){Fullscreen();e.Handled=true;return;}
        if(e.OriginalSource is System.Windows.Controls.Primitives.TextBoxBase || Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase)return;
        if(Vm.Screen!="game" || confirming || Vm.Busy)return;
        if(e.Key==Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Vm.CanUndo){Vm.Undo();e.Handled=true;return;}
        if(e.Key==Key.Escape){Vm.TogglePause();e.Handled=true;return;}
        if(e.Key==Key.H && Vm.Playing){Vm.Hint();e.Handled=true;return;}
        if(!Vm.Playing || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down))return;
        var current=tileButtons.Values.FirstOrDefault(b=>b.IsKeyboardFocused);
        if(current==null){tileButtons.Values.FirstOrDefault()?.Focus();e.Handled=true;return;}
        int id=(int)current.Tag;var p=Vm.Game!.Positions.Single(p=>p.Id==id);
        var candidates=Rules.Active(Vm.Game).Where(q=>q.Id!=id).Select(q=>new{P=q,DX=(q.X-p.X)*38+(q.Z-p.Z)*5,DY=(q.Y-p.Y)*47-(q.Z-p.Z)*7});
        var next=candidates.Where(q=>e.Key switch{Key.Left=>q.DX<-.1,Key.Right=>q.DX>.1,Key.Up=>q.DY<-.1,_=>q.DY>.1})
            .OrderBy(q=>Math.Sqrt(q.DX*q.DX+q.DY*q.DY)+ (e.Key is Key.Left or Key.Right?Math.Abs(q.DY)*3:Math.Abs(q.DX)*3)).FirstOrDefault();
        if(next!=null)tileButtons[next.P.Id].Focus();e.Handled=true;
    }
    void Window_Closing(object? sender,CancelEventArgs e){if(Vm.Busy){e.Cancel=true;return;}if (!Vm.Close() && MessageBox.Show(T("saveError") + " " + T("exit") + "?", Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) { e.Cancel=true; return; }
        timer.Stop(); StopUpdateChecks();}
}
