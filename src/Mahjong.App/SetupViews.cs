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
    void RenderMenu()
    {
        var grid=new Grid{Margin=new(24,12,24,12)};grid.ColumnDefinitions.Add(new(){Width=new(5,GridUnitType.Star)});grid.ColumnDefinitions.Add(new(){Width=new(6,GridUnitType.Star)});
        var left=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new(12,0,48,0),MaxWidth=420};
        left.Children.Add(Text(T("solitaire").ToUpperInvariant(),12,"AccentText"));left.Children.Add(TitleText(T("subtitle"),46));
        var intro=Text(T("menuIntro"),16,"Muted");intro.LineHeight=25;intro.Margin=new(0,0,0,24);left.Children.Add(intro);
        if(Vm.HasSave)
        {
            left.Children.Add(Button(T("continue"),()=>Vm.Navigate("game"),true));
            left.Children.Add(Text(T(Vm.Game!.LayoutId)+" · "+T(Vm.Game.SetId)+" · "+(Vm.IsZen?"Zen":Vm.Clock),13,"Muted"));
        }
        left.Children.Add(Button(T("newGame"),()=>Vm.Navigate("new"),!Vm.HasSave));
        left.Children.Add(Button(T("familyMode"),OpenFamilyGame));
        left.Children.Add(Button(L("Profile i zapisy","Profiles and saves")+" · "+ProfileName,()=>{Vm.SetStatus("blank");Vm.Navigate("library");}));
        left.Children.Add(Button(T("daily"),()=>ConfirmReplace(()=>Vm.NewGame(daily:DateOnly.FromDateTime(DateTime.Now)))));
        var links=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new(0,12,0,0)};
        links.Children.Add(Button(L("Statystyki","Statistics"),()=>Vm.Navigate("stats")));
        links.Children.Add(Button(L("Kalendarz","Calendar"),()=>Vm.Navigate("calendar")));
        links.Children.Add(Button(T("help"),()=>Vm.Navigate("help")));links.Children.Add(Button(T("results"),()=>Vm.Navigate("results")));
        links.Children.Add(Button(T("settings"),OpenSettings));links.Children.Add(Button(T("exit"),Close));left.Children.Add(links);
        var message=Text("",13,"Muted");Bind(message,TextBlock.TextProperty,nameof(Vm.Status));message.Margin=new(4,20,0,0);left.Children.Add(message);
        grid.Children.Add(new ScrollViewer{Content=left,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalContentAlignment=VerticalAlignment.Center});
        var art=new Grid{Margin=new(12,12,0,12)};Grid.SetColumn(art,1);art.Children.Add(new Border{Background=BoardBackground(),CornerRadius=new(24)});
        var stage=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new(24)};
        var caption=Text(T("tableCaption").ToUpperInvariant(),12);caption.HorizontalAlignment=HorizontalAlignment.Center;stage.Children.Add(new Border{Child=caption,Background=R("Panel"),Padding=new(14,8,14,8),CornerRadius=new(8),HorizontalAlignment=HorizontalAlignment.Center});
        var canvas=new Canvas{Width=360,Height=310};var deck=Catalog.Deck(Vm.Preferences.Set,144).Distinct().ToArray();
        for(int i=0;i<6;i++)
        {
            var tile=new TileArt{Symbol=deck[(i*5)%deck.Length],Jade=Vm.Preferences.Set=="jade"};var box=new Viewbox{Width=90,Height=118,Child=tile,RenderTransform=new RotateTransform(i%2==0?-6:6,45,59)};
            Canvas.SetLeft(box,28+(i%3)*100);Canvas.SetTop(box,40+(i/3)*125);canvas.Children.Add(box);
        }
        stage.Children.Add(new Viewbox{Child=canvas,MaxHeight=390,Margin=new(0,12,0,12)});
        var note=Text(T("tableNote"),14);note.HorizontalAlignment=HorizontalAlignment.Center;stage.Children.Add(new Border{Child=note,Background=R("Panel"),Padding=new(14,8,14,8),CornerRadius=new(8),HorizontalAlignment=HorizontalAlignment.Center});
        art.Children.Add(stage);grid.Children.Add(art);ContentArea.Children.Add(grid);
    }
    StackPanel Page(string title, string subtitle="")
    {
        var scroll=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        var panel=new StackPanel {Margin=new(24,4,24,24)};
        panel.Children.Add(TitleText(title)); if(subtitle!="") panel.Children.Add(Text(subtitle,15,"Muted"));
        scroll.Content=panel;ContentArea.Children.Add(scroll);return panel;
    }
    void RenderNew()
    {
        var panel=Page(T("choose"),T("chooseSub"));
        AddFamilySetup(panel);
        panel.Children.Add(Button(T("editor"),()=>Vm.Navigate("editor")));
        var cards=new System.Windows.Controls.Primitives.UniformGrid {Columns=3,Margin=new(0,18,0,6)};
        foreach(var l in Vm.Layouts)
        {
            var stack=new StackPanel();
            var thumbnail=new Canvas {Width=240,Height=60};
            double maxX=l.Positions.Max(p=>p.X)+2, minX=l.Positions.Min(p=>p.X), maxY=l.Positions.Max(p=>p.Y)+2;
            double scale=Math.Min(220/(maxX-minX),54/maxY);
            foreach(var p in l.Positions.OrderBy(p=>p.Z))
            {
                var r=new Border {Width=scale*1.85,Height=scale*1.85,Background=p.Z==0?new SolidColorBrush(Color.FromRgb(119,159,137)):R("Accent"),BorderBrush=R("Surface"),BorderThickness=new(.5),CornerRadius=new(1)};
                Canvas.SetLeft(r,10+(p.X-minX)*scale+p.Z*1.5);Canvas.SetTop(r,4+p.Y*scale-p.Z*1.5);thumbnail.Children.Add(r);
            }
            stack.Children.Add(thumbnail);stack.Children.Add(Text(T(l.Id),19));stack.Children.Add(Text(T(l.Id+"Level")+" · "+Vm.Text.Number(l.Count,"tile")+" · "+Vm.Text.Number(l.Positions.Max(p=>p.Z)+1,"layer")+(Vm.Preferences.Layout==l.Id?" · "+T("chosen"):""),12,"Muted"));
            var b=Button("",()=>{Vm.Preferences.Layout=l.Id;Vm.SavePreferences();RenderScreen();});b.Content=stack;b.Padding=new(12);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            AutomationProperties.SetName(b,T(l.Id)+", "+T(l.Id+"Level"));
            if(Vm.Preferences.Layout==l.Id){b.BorderBrush=R("AccentText");b.Background=R("SelectedSurface");}
            cards.Children.Add(b);
        }
        panel.Children.Add(cards);
        panel.Children.Add(Text(T("tileSet"),16));
        var sets=new System.Windows.Controls.Primitives.UniformGrid {Columns=2};
        foreach(var set in Catalog.Sets)
        {
            var s=new StackPanel();s.Children.Add(Text(T(set)+(Vm.Preferences.Set==set?" · "+T("chosen"):""),17));
            var tiles=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            foreach(int rank in new[]{1,17,29}) { var symbol=set is "classic" or "jade"? Catalog.Deck(set,144)[(rank*4)%144] : new Symbol(set+rank,set+rank,set,rank); tiles.Children.Add(new Viewbox {Width=42,Height=54,Margin=new(5,6,5,0),Child=new TileArt{Symbol=symbol,Jade=set=="jade"}}); }
            s.Children.Add(tiles);var b=Button("",()=>{Vm.Preferences.Set=set;Vm.SavePreferences();RenderScreen();}); b.Content=s;AutomationProperties.SetName(b,T(set));
            if(Vm.Preferences.Set==set){b.BorderBrush=R("AccentText");b.Background=R("SelectedSurface");}sets.Children.Add(b);
        }
        panel.Children.Add(sets);
        var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new(0,12,0,0)};
        actions.Children.Add(Button(T("back"),()=>Vm.Navigate("menu")));
        var start=Button(T("start"),()=>ConfirmNew(false),true); Bind(start,IsEnabledProperty,nameof(Vm.CanStart));
        actions.Children.Add(start);panel.Children.Add(actions);
        actions.Children.Insert(1,Button(T("daily"),()=>ConfirmReplace(()=>Vm.NewGame(daily:DateOnly.FromDateTime(DateTime.Now),players:NewPlayers,competitive:competitive,rounds:rounds))));
        var codePanel=new StackPanel();codePanel.Children.Add(Text(T("dealCodeHelp"),13,"Muted"));
        var code=new TextBox {MaxLength=1024,Margin=new(4,12,4,8),TextWrapping=TextWrapping.Wrap};AutomationProperties.SetName(code,T("dealCode"));codePanel.Children.Add(code);
        codePanel.Children.Add(Button(T("loadCode"),()=>ConfirmReplace(()=>Vm.NewGame(dealCode:code.Text,players:NewPlayers,competitive:competitive,rounds:rounds))));
        panel.Children.Add(new Expander {Header=T("playCode"),Content=codePanel,Margin=new(4,16,4,8),Foreground=R("Text"),FontSize=15});
        var status=Text("",13,"Muted");Bind(status,TextBlock.TextProperty,nameof(Vm.Status));panel.Children.Add(status);
        DockActions(panel,actions);
    }
    void ConfirmNew(bool replay)
        => ConfirmReplace(()=>Vm.NewGame(replay,players:NewPlayers,competitive:competitive,rounds:rounds));
    void ConfirmReplace(Func<Task> start)
    {
        if(Vm.Busy || confirming)return;
        if(!Vm.HasSave || Vm.Game!.Tiles.Count==0) { _=start(); return; }
        confirming=true;
        var dialog=new Window {Owner=this,Title=T("confirm"),Width=560,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=R("Surface")};
        var card=new StackPanel {Margin=new(24)};
        card.Children.Add(TitleText(T("confirm"),30));card.Children.Add(Text(T("replace"),20));
        var actions=new StackPanel {Orientation=Orientation.Horizontal,Margin=new(0,20,0,0)};
        var yes=Button(T("start"),()=>dialog.DialogResult=true,true);yes.IsDefault=true;
        var cancel=Button(T("back"),()=>dialog.DialogResult=false);cancel.IsCancel=true;
        actions.Children.Add(yes);actions.Children.Add(cancel);card.Children.Add(actions);dialog.Content=card;
        bool accepted=false;
        try { accepted=dialog.ShowDialog()==true; } finally { confirming=false; }
        if(accepted) _=start();
    }
}
