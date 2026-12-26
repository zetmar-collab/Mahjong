using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Mahjong.Core;

namespace Mahjong.App;

public partial class MainWindow
{
    DateOnly month = DateOnly.FromDateTime(DateTime.Today).AddDays(1-DateTime.Today.Day);
    HashSet<DateOnly> CompletedDays() => Vm.Results.Where(r=>r.ChallengeDate!=null)
        .Select(r=>DateOnly.ParseExact(r.ChallengeDate!,"yyyy-MM-dd",CultureInfo.InvariantCulture)).ToHashSet();
    static int Streak(HashSet<DateOnly> dates)
    {
        int count=0;
        var day=DateOnly.FromDateTime(DateTime.Today);
        if(!dates.Contains(day)) day=day.AddDays(-1);
        while(dates.Contains(day)){count++;day=day.AddDays(-1);}
        return count;
    }
    void RenderCalendar()
    {
        var days=CompletedDays();
        var culture=CultureInfo.GetCultureInfo(L("pl-PL","en-GB"));
        var today=DateOnly.FromDateTime(DateTime.Today);
        var page=Page(L("Kalendarz wyzwań","Challenge calendar"),L("Seria dni","Daily streak")+" · "+Streak(days));
        var nav=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};
        var prev=Button("‹",()=>{month=month.AddMonths(-1);RenderScreen();});prev.IsEnabled=month.Year>1 || month.Month>1;
        nav.Children.Add(prev);nav.Children.Add(TitleText("  "+month.ToString("MMMM yyyy",culture)+"  ",26));
        var next=Button("›",()=>{month=month.AddMonths(1);RenderScreen();});next.IsEnabled=month<today.AddDays(1-today.Day);
        nav.Children.Add(next);page.Children.Add(nav);
        var grid=new UniformGrid{Columns=7,MaxWidth=820};
        for(int i=1;i<=7;i++){var label=Text(culture.DateTimeFormat.AbbreviatedDayNames[i%7],14,"Muted");label.TextAlignment=TextAlignment.Center;grid.Children.Add(label);}
        for(int i=0;i<((int)month.DayOfWeek+6)%7;i++)grid.Children.Add(new Border());
        var count=DateTime.DaysInMonth(month.Year,month.Month);
        int wins=0;
        for(int i=0;i<count;i++)
        {
            var date=month.AddDays(i);bool won=days.Contains(date);
            if(won)wins++;
            var b=Button((date.Day)+(won?"  ✓":""),()=>ConfirmReplace(()=>Vm.NewGame(daily:date)),date==today);
            b.IsEnabled=date<=today;grid.Children.Add(b);
        }
        page.Children.Add(grid);
        page.Children.Add(Text($"{wins} / {count}   "+(wins==count?L("★ Złoty medal","★ Gold medal"):wins>=15?L("★ Srebrny medal","★ Silver medal"):wins>=7?L("★ Brązowy medal","★ Bronze medal"):L("Medale za 7, 15 i wszystkie dni","Medals for 7, 15 and all days")),18,"AccentText"));
        page.Children.Add(Button(T("back"),()=>Vm.Navigate("menu")));
    }
    void RenderStats()
    {
        var results=Vm.Results;
        var timed=results.Where(r=>!r.Zen && r.FamilyPlayers==null).ToList();
        var page=Page(L("Statystyki","Statistics"),ProfileName);
        var cards=new UniformGrid{Columns=3};
        void Card(string caption,string value)
        {
            var stack=new StackPanel();stack.Children.Add(Text(caption,14,"Muted"));stack.Children.Add(TitleText(value,24));
            cards.Children.Add(new Border{Background=R("Panel"),Padding=new(16),Margin=new(5),CornerRadius=new(12),Child=stack});
        }
        int started=Math.Max(results.Count,Vm.Preferences.Started);
        Card(L("Ukończone partie","Completed games"),results.Count.ToString());
        Card(L("Ukończone / rozpoczęte","Completion rate"),started==0?"—":$"{results.Count*100d/started:0}%");
        Card(L("Średni czas solo","Average solo time"),timed.Count==0?"—":GameTime.Format(timed.Average(x=>x.Seconds)));
        Card(L("Najczęściej ukończony układ","Most completed layout"),results.Count==0?"—":T(results.GroupBy(r=>r.LayoutId).MaxBy(g=>g.Count())!.Key));
        Card(L("Bez pomocy","Unassisted"),results.Count(r=>!ResultQuery.Assisted(r)).ToString());
        Card(L("Seria wyzwań","Daily streak"),Streak(CompletedDays()).ToString());
        page.Children.Add(cards);
        page.Children.Add(Text(L("Dla starszych wersji znamy tylko ukończone partie. Archiwum jest liczone osobno.","Only completed games are known for older versions. Archives are counted separately."),13,"Muted"));
        page.Children.Add(TitleText(L("Odznaki","Badges"),26));
        void Badge(bool earned,string label)=>page.Children.Add(Text((earned?"★   ":"☆   ")+label,18,earned?"AccentText":"Muted"));
        Badge(results.Count>0,L("Pierwsze zwycięstwo","First victory"));
        Badge(results.Any(r=>!ResultQuery.Assisted(r)),L("Bez podpowiedzi, cofania i tasowania","No hints, undo or shuffle"));
        var days=CompletedDays();
        Badge(days.Any(day=>day.Year>1 && days.Contains(day.AddDays(-1)) && days.Contains(day.AddDays(-2))),L("Trzy wyzwania z rzędu","Three consecutive challenges"));
        Badge(results.Any(r=>r.Rounds>1 && r.Round==r.Rounds),L("Ukończony turniej","Tournament completed"));
        var players=results.SelectMany(r=>r.FamilyPlayers??[]).GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase);
        foreach(var player in players)page.Children.Add(Text(player.Key+"  ·  "+player.Sum(p=>p.Points)+" "+L("pkt","pts")+"  ·  "+T("rounds")+" "+player.Count(),16));
        page.Children.Add(Button(T("back"),()=>Vm.Navigate("menu")));
    }
}