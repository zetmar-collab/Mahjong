using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Mahjong.Core;

namespace Mahjong.App;

public partial class MainWindow
{
    readonly HashSet<int> design=[];
    void RenderEditor()
    {
        var page=Page(T("editor"),L("Zaznacz parzystą liczbę pól na siatce 12 × 8. Gra sprawdzi rozwiązanie przed dodaniem układu.",
            "Select an even number of cells on the 12 × 8 grid. The game verifies a solution before adding the layout."));
        var grid=new UniformGrid{Rows=8,Columns=12,Width=576,Height=336,Margin=new(0,10,0,10)};
        var summary=Text("",16,"AccentText");
        var add=Button(L("Sprawdź i dodaj","Verify and add"),()=>{
            var layout=Workshop.Decode(Workshop.Encode(design));
            if(layout==null)return;
            if(Generator.Sequence(layout.Positions,0,10000,150)==null){summary.Text=T("generationError");return;}
            if(!Vm.Layouts.Any(x=>x.Id==layout.Id))
            {
                if(Vm.Preferences.Designs.Count>=64){summary.Text=L("Limit 64 plansz.","64 layout limit.");return;}
                Vm.Layouts.Add(layout); Vm.Preferences.Designs.Add(layout.Id);
            }
            Vm.Preferences.Layout=layout.Id; Vm.SavePreferences(); Vm.Navigate("new");
        },true);
        void Count(){summary.Text=Vm.Text.Number(design.Count,"tile"); add.IsEnabled=design.Count>0 && design.Count%2==0;}
        for(int i=0;i<96;i++)
        {
            int index=i;
            var cell=new Button{Margin=new(2),Padding=new(0),MinWidth=0,MinHeight=0};
            AutomationProperties.SetName(cell,$"{1+i%12}, {1+i/12}");
            void Paint(){cell.Background=R(design.Contains(index)?"SelectedSurface":"Input");cell.Content=design.Contains(index)?"◆":"·";}
            cell.Click+=(_,_)=>{if(!design.Add(index))design.Remove(index);Paint();Count();}; Paint();grid.Children.Add(cell);
        }
        Count();page.Children.Add(grid);page.Children.Add(summary);
        var actions=new WrapPanel();actions.Children.Add(add);
        actions.Children.Add(Button(L("Wyczyść","Clear"),()=>{design.Clear();RenderScreen();}));
        actions.Children.Add(Button(T("back"),()=>Vm.Navigate("new")));page.Children.Add(actions);
    }
}