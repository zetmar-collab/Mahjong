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
    void RenderGame()
    {
        if(Vm.Game==null){Vm.Navigate("menu");return;}
        var g=new Grid();g.RowDefinitions.Add(new(){Height=new(82)});g.RowDefinitions.Add(new(){Height=GridLength.Auto});g.RowDefinitions.Add(new(){Height=new(1,GridUnitType.Star)});g.RowDefinitions.Add(new(){Height=GridLength.Auto});g.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var header=new Grid();header.ColumnDefinitions.Add(new(){Width=new(1,GridUnitType.Star)});header.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        var title=new StackPanel();title.Children.Add(TitleText(T(Vm.Game.LayoutId),30));title.Children.Add(Text(T(Vm.Game.LayoutId+"Level")+" / "+T(Vm.Game.SetId)+(Vm.Game.ChallengeDate==null?"":" · "+T("daily")+" "+Vm.Game.ChallengeDate),12,"Muted"));header.Children.Add(title);
        var stats=new StackPanel {Orientation=Orientation.Horizontal,Margin=new(10,0,10,0)};
        foreach(var (key,path) in new[]{("time",nameof(Vm.Clock)),("remaining",nameof(Vm.Remaining)),("pairs",nameof(Vm.PairCount)),("hints",nameof(Vm.HintCount))})
        {
            if (Vm.IsZen && key=="time") continue;
            var s=new StackPanel {Margin=new(25,9,0,0)};s.Children.Add(Text(T(key),12,"Muted"));var value=Text("",22);value.Margin=new(0,7,0,0);Bind(value,TextBlock.TextProperty,path);s.Children.Add(value);stats.Children.Add(s);
        }
        var statsCard=new Border{Child=stats,Background=R("Panel"),CornerRadius=new(12),Padding=new(0,0,16,8),Margin=new(16,0,0,8)};Grid.SetColumn(statsCard,1);header.Children.Add(statsCard);g.Children.Add(header);
        if(Vm.Game.Family!=null){var score=FamilyScoreboard();Grid.SetRow(score,1);g.Children.Add(score);}
        boardHost=new Grid {ClipToBounds=true};Grid.SetRow(boardHost,2);g.Children.Add(boardHost);
        var progressPanel=new StackPanel{Margin=new(8,8,8,4)};
        var progressLabel=Text("",12,"Muted");Bind(progressLabel,TextBlock.TextProperty,nameof(Vm.ProgressLabel));progressPanel.Children.Add(progressLabel);
        var progress=new ProgressBar{Minimum=0,Maximum=100,Height=5,Margin=new(0,5,0,5),Foreground=R("AccentText"),Background=R("Panel")};Bind(progress,System.Windows.Controls.Primitives.RangeBase.ValueProperty,nameof(Vm.Progress));AutomationProperties.SetName(progress,T("progress"));progressPanel.Children.Add(progress);
        var status=Text("",13,"Muted");Bind(status,TextBlock.TextProperty,nameof(Vm.Status));progressPanel.Children.Add(status);Grid.SetRow(progressPanel,3);g.Children.Add(progressPanel);
        var bar=new Grid();Grid.SetRow(bar,4);
        var tools=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Center};
        var undo=Button(T("undo"),()=>{});undo.Command=Vm.UndoCommand;tools.Children.Add(undo);
        var hint=Button("",()=>{});hint.Command=Vm.HintCommand;Bind(hint,ContentControl.ContentProperty,nameof(Vm.HintLabel)); AutomationProperties.SetName(hint,T("hint"));tools.Children.Add(hint);
        var shuffle=Button("",()=>{});shuffle.Command=Vm.ShuffleCommand;Bind(shuffle,ContentControl.ContentProperty,nameof(Vm.ShuffleLabel));AutomationProperties.SetName(shuffle,T("shuffle"));tools.Children.Add(shuffle);
        var pause=Button("",()=>{});pause.Command=Vm.PauseCommand;Bind(pause,ContentControl.ContentProperty,nameof(Vm.PauseLabel));AutomationProperties.SetName(pause,T("pause"));tools.Children.Add(pause);
        tools.Children.Add(Button(T("menu"),()=>Vm.Navigate("menu")));bar.Children.Add(tools);g.Children.Add(bar);ContentArea.Children.Add(g);DrawBoard();
        tools.Children.Add(new Border{Width=16});
        var zoomOut=Button("−",()=>SetZoom(Vm.Preferences.Zoom-.25));AutomationProperties.SetName(zoomOut,T("zoomOut"));zoomOut.ToolTip=T("zoomOut");tools.Children.Add(zoomOut);
        tools.Children.Add(Button(T("zoomFit"),()=>SetZoom(1)));
        var zoomIn=Button("+",()=>SetZoom(Vm.Preferences.Zoom+.25));AutomationProperties.SetName(zoomIn,T("zoomIn"));zoomIn.ToolTip=T("zoomIn");tools.Children.Add(zoomIn);
        tools.Children.Add(Button(T("dealCode"),ShowDealCode));
    }
    void DrawBoard()
    {
        if(boardHost==null || Vm.Game==null || Vm.Screen!="game") return;
        bool pairRemoved=renderedGame==Vm.Game.GameId && tileButtons.Count==Vm.Game.Tiles.Count+2;
        if(!Vm.Paused && !Vm.Busy && renderedBusy==Vm.Busy && Vm.Game.Tiles.Count>0 && renderedGame==Vm.Game.GameId && renderedZoom==Vm.Preferences.Zoom
            && tileButtons.Count==Vm.Game.Tiles.Count && tileButtons.All(t=>t.Value.Content is TileArt art && Vm.Game.Tiles.TryGetValue(t.Key,out var s) && art.Symbol==s))
        {
            foreach(var (id,tile) in tileButtons)
            {
                var art=(TileArt)tile.Content;bool hint=Vm.Highlight is Pair pair && (pair.A==id || pair.B==id);
                bool changed=art.Selected!=(Vm.Selected==id) || art.Hint!=hint;
                art.Selected=Vm.Selected==id;
                if(art.Hint!=hint)
                {
                    art.BeginAnimation(OpacityProperty,null);
                    if(hint && !Vm.Preferences.ReducedMotion)art.BeginAnimation(OpacityProperty,new DoubleAnimation(.6,1,TimeSpan.FromMilliseconds(500)){AutoReverse=true,RepeatBehavior=new RepeatBehavior(2)});
                }
                art.Hint=hint;if(changed)art.InvalidateVisual();
                AutomationProperties.SetName(tile,SymbolName(art.Symbol)+", "+T(art.Blocked?"locked":"free")+(art.Selected?", "+T("selected"):""));
            }
            return;
        }
        // A busy render includes a blocking overlay; rebuild when loading ends.
        renderedGame=Vm.Game.GameId;renderedZoom=Vm.Preferences.Zoom;renderedBusy=Vm.Busy;
        int? focused=tileButtons.FirstOrDefault(p=>p.Value.IsKeyboardFocused).Value?.Tag as int?;
        boardHost.Children.Clear();tileButtons.Clear();
        boardHost.Children.Add(new Border {Background=BoardBackground(),CornerRadius=new(16)});
        if(Vm.Paused || Vm.Game.Tiles.Count==0)
        {
            var p=new Grid {VerticalAlignment=VerticalAlignment.Stretch,HorizontalAlignment=HorizontalAlignment.Center,MaxWidth=620,Margin=new(20)};
            p.Children.Add(new Border{Background=R("Surface"),CornerRadius=new(16),Padding=new(20),Child=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=OverlayText()}});boardHost.Children.Add(p);
            if(!Vm.Paused && !Vm.Busy && celebratedGame != Vm.Game.GameId)
            {
                celebratedGame = Vm.Game.GameId;
                if(!Vm.Preferences.ReducedMotion)
                {
                    boardHost.Children.Add(new VictoryCelebration(Vm.Game.GameId.GetHashCode()));
                    p.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(450)));
                }
            }
            return;
        }
        var positions=Vm.Game.Positions; var active=Rules.Active(Vm.Game);
        double minX=positions.Min(p=>p.X)*38, minY=positions.Min(p=>p.Y)*47-positions.Max(p=>p.Z)*7;
        var canvas=new Canvas {Width=(positions.Max(p=>p.X)*38-minX)+100+positions.Max(p=>p.Z)*5,Height=positions.Max(p=>p.Y)*47-minY+122};
        foreach(var p in active.OrderBy(p=>p.Z).ThenBy(p=>p.Y).ThenBy(p=>p.X))
        {
            var symbol=Vm.Game.Tiles[p.Id];bool free=Rules.Free(p,active);bool hint=Vm.Highlight is Pair pair && (pair.A==p.Id || pair.B==p.Id);
            var art=new TileArt {Symbol=symbol,Blocked=!free,Selected=Vm.Selected==p.Id,Hint=hint,Labels=Vm.Preferences.Labels,Jade=Vm.Game.SetId=="jade"};
            var tile=new Button {Content=art,Padding=new(0),Margin=new(0),Background=Brushes.Transparent,BorderThickness=new(0),Tag=p.Id,IsTabStop=false,ToolTip=SymbolName(symbol)+" · "+T(free?"free":"locked")};
            string name=SymbolName(symbol)+", "+T(free?"free":"locked")+(Vm.Selected==p.Id?", "+T("selected"):"");AutomationProperties.SetName(tile,name);
            Canvas.SetLeft(tile,12+p.X*38-minX+p.Z*5);Canvas.SetTop(tile,12+p.Y*47-minY-p.Z*7);Panel.SetZIndex(tile,p.Z*1000+(int)p.Y*10);
            tile.Click+=(_,_)=>Vm.Choose(p.Id); canvas.Children.Add(tile);tileButtons[p.Id]=tile;
            if(hint && !Vm.Preferences.ReducedMotion) art.BeginAnimation(OpacityProperty,new DoubleAnimation(.6,1,TimeSpan.FromMilliseconds(500)){AutoReverse=true,RepeatBehavior=new RepeatBehavior(2)});
        }
        var firstFree=active.FirstOrDefault(p=>Rules.Free(p,active)); if(firstFree!=null)tileButtons[firstFree.Id].IsTabStop=true;
        AddBoardViewport(canvas);
        if(pairRemoved && !Vm.Busy && !Vm.Preferences.ReducedMotion) ShowPairFeedback();
        if(focused.HasValue && tileButtons.TryGetValue(focused.Value,out var button)) button.Focus();
        if(Vm.Busy) boardHost.Children.Add(new Border{Background=new SolidColorBrush(Color.FromArgb(170,15,32,27)),Child=new TextBlock{Text=T("working"),Foreground=Brushes.White,FontSize=24,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
        if(Vm.AvailablePairs.Count==0)
        {
            var warning=new Border {Background=R("Surface"),CornerRadius=new(9),Padding=new(14),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new(15)};
            var s=new StackPanel();s.Children.Add(Text(T("noMoves"),20));s.Children.Add(Text(T(Vm.Game.ShuffleUsed?"noMovesEnd":"noMovesShuffle"),13));
            if(!Vm.Game.ShuffleUsed) {var b=Button(Vm.ShuffleLabel,()=>_=Vm.Shuffle(),true);b.IsEnabled=Vm.CanShuffle;s.Children.Add(b);} else s.Children.Add(Button(T("newGame"),()=>Vm.Navigate("new"),true));
            warning.Child=s;boardHost.Children.Add(warning);
        }
    }
    StackPanel OverlayText()
    {
        var p=new StackPanel();p.Children.Add(TitleText(T(Vm.Paused?"paused":"congratulations"),36));
        if(!Vm.Paused) p.Children.Add(Text(T("won"),22,"Accent"));
        if(!Vm.Paused && Vm.Game?.Family!=null){p.Children.Add(Text(Vm.FamilyWinner,24,"AccentText"));p.Children.Add(Text(Vm.FamilySummary,18));}
        p.Children.Add(Text(T(Vm.Paused?"pausedSub":"wonSub"),18));
        if(!Vm.Paused)p.Children.Add(Text((Vm.IsZen ? "Zen" : Vm.Clock)+" · "+T("hints")+": "+Vm.HintCount,16,"Muted"));
        if(!Vm.Paused)
        {
            p.Children.Add(Text(T(Vm.Busy?"working":Vm.Results.Any(r=>r.GameId==Vm.Game!.GameId)?"resultSaved":"resultSaveError"),14,"Accent"));
            if(!Vm.Busy && !Vm.ResultSaved && Vm.Game?.Family==null)
            {
                p.Children.Add(Text(T("playerName"),13,"Muted"));
                var input=new Grid();input.ColumnDefinitions.Add(new(){Width=new(1,GridUnitType.Star)});input.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
                var name=new TextBox {MaxLength=32,FontSize=16,Padding=new(8),Margin=new(5),MinWidth=140,VerticalContentAlignment=VerticalAlignment.Center};
                AutomationProperties.SetName(name,T("playerName"));input.Children.Add(name);
                var save=Button(T("saveResult"),async ()=>{await Vm.SaveResult(name.Text);},true);Grid.SetColumn(save,1);input.Children.Add(save);p.Children.Add(input);
            }
        }
        var actions=new WrapPanel();
        if (!Vm.Paused && Vm.Game?.Family is { Rounds: >1 } match)
        {
            var points = match.Standings;
            p.Children.Add(Text(T("rounds")+" "+match.Round+"/"+match.Rounds+" · "+string.Join("   ",match.Players.Select((player,i)=>player.Name+" "+points[i])),18));
            if(match.Round<match.Rounds) actions.Children.Add(Button(T("nextRound"),()=>_ = Vm.NewGame(nextRound:true),true));
            else p.Children.Add(TitleText("🏆 "+string.Join(" / ",match.Players.Where((_,i)=>points[i]==points.Max()).Select(player=>player.Name)),22));
        }
        actions.Children.Add(Button(T(Vm.Paused?"resume":"replay"),()=>{if(Vm.Paused)Vm.TogglePause();else _=Vm.NewGame(true);},true));
        if(!Vm.Paused){actions.Children.Add(Button(T("results"),()=>Vm.Navigate("results")));actions.Children.Add(Button(T("newGame"),()=>Vm.Navigate("new")));}
        actions.Children.Add(Button(T("menu"),()=>Vm.Navigate("menu")));p.Children.Add(actions);return p;
    }
    string SymbolName(Symbol s)
    {
        if(s.Family is "geometry" or "nature")return T((s.Family=="geometry"?"shape":"nature")+((s.Rank-1)%12))+" "+((s.Rank-1)/12+1);
        return T(s.Family)+" "+s.Rank;
    }
}
