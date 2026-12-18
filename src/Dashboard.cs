using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Threading.Tasks;
using System.Text;
using Microsoft.Win32;
using FilePath=System.IO.Path;

namespace CoffeeControl {
partial class Dashboard : Window {
    const string Ink="#342017", Sub="#705340", Copper="#91451F", Paper="#F2E1CE", White="#FFF6E8", Mocha="#623823", Espresso="#100C0A";
    readonly string[] pages={"Обзор","Аналитика","Меню","Помощник","Настройки","Чеки"};
    readonly string[] symbolNames={"machine","levels","menu","chat","controls","receipt"};
    readonly List<Sale> data;
    readonly StackPanel body=new StackPanel();
    readonly StackPanel nav=new StackPanel();
    readonly ScrollViewer scroll=new ScrollViewer();
    readonly List<string> messages=new List<string>();
    readonly BitmapImage photo=new BitmapImage();
    readonly string goalPath=FilePath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CoffeeControl","goal.txt");
    readonly ControlTemplate buttonTemplate=(ControlTemplate)XamlReader.Parse(
        @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
        <Border Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}' Name='bg'>
        <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/>
        </Border><ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='Opacity' Value='0.76'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='bg' Property='Opacity' Value='0.55'/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate>");
    int days=30,page,metric;
    string category="Все категории",promo="Все продажи",draft="",search="";
    DateTime end,first,last;
    decimal goal=25000;
    Slice current,previous;
    static Brush ColorOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
    static TextBlock Text(string value,double size=14,string color=Ink,bool bold=false){
        return new TextBlock{Text=value,FontSize=size,Foreground=ColorOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    }
    static TextBlock Glyph(string glyph,string color,double size=17){
        var icon=Text(glyph,size,color);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");return icon;
    }
    static StackPanel Stack(params UIElement[] elements){
        var panel=new StackPanel();
        foreach(var element in elements)panel.Children.Add(element);
        return panel;
    }
    static StackPanel Row(params UIElement[] elements){
        var panel=Stack(elements);panel.Orientation=Orientation.Horizontal;return panel;
    }
    static Grid Pair(UIElement left,FrameworkElement right){
        var grid=new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        Grid.SetColumn(right,1);grid.Children.Add(left);grid.Children.Add(right);return grid;
    }
    static Border Box(UIElement child,string color=White,double pad=18,double radius=8){
        return new Border{Child=child,Background=ColorOf(color),Padding=new Thickness(pad),CornerRadius=new CornerRadius(radius)};
    }
    static Border Gap(double width=0,double height=0){return new Border{Width=width,Height=height};}
    static T Sized<T>(T element,double width) where T:FrameworkElement {element.Width=width;return element;}
    Button ButtonFor(object label,Action action,string bg=White,string fg=Ink,double height=36){
        var button=new Button{Template=buttonTemplate,Content=label,Height=height,Foreground=ColorOf(fg),Background=ColorOf(bg),Padding=new Thickness(13,0,13,0),FontSize=14,FontWeight=FontWeights.SemiBold,Cursor=Cursors.Hand};
        PressFeedback(button);
        button.Click+=(s,e)=>action();return button;
    }
    Button FilterMenu(string name,IEnumerable<string> options,Action<string> select){
        var button=ButtonFor(Row(Text(name,14,Ink,true),Gap(12),Glyph("\uE70D",Sub,11)),()=>{});
        var menu=new ContextMenu{FontSize=15,Padding=new Thickness(5)};
        foreach(var option in options){
            var item=new MenuItem{Header=option,Padding=new Thickness(10,6,12,6)};
            item.Click+=(s,e)=>{select(option);RefreshFilters();};menu.Items.Add(item);
        }
        button.Click+=(s,e)=>{menu.PlacementTarget=button;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;};
        return button;
    }
    void RefreshFilters(){messages.Clear();search="";Open(page);}
    public Dashboard(List<Sale> sales){
        data=sales;first=data.Min(r=>r.Time.Date);last=end=data.Max(r=>r.Time.Date);
        decimal saved;
        if(File.Exists(goalPath) && decimal.TryParse(File.ReadAllText(goalPath),out saved) && saved>0 && saved<=100000000)goal=saved;
        using(var stream=typeof(Dashboard).Assembly.GetManifestResourceStream("coffee.png")){
            photo.BeginInit();photo.CacheOption=BitmapCacheOption.OnLoad;photo.StreamSource=stream;photo.EndInit();photo.Freeze();
        }
        Title="Coffee Control Studio";Width=Math.Min(1340,SystemParameters.WorkArea.Width);Height=Math.Min(920,SystemParameters.WorkArea.Height);MinWidth=860;MinHeight=590;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=ColorOf(Espresso);
        FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;
        var layout=new DockPanel{Background=ColorOf(Espresso)};Content=layout;
        var masthead=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Center,Child=nav};
        var mast=Box(masthead,Ink,10,0);DockPanel.SetDock(mast,Dock.Top);layout.Children.Add(mast);
        scroll.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;scroll.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
        body.Width=1040;body.Margin=new Thickness(22,20,22,30);body.HorizontalAlignment=HorizontalAlignment.Center;
        scroll.Content=body;layout.Children.Add(scroll);
        scroll.SizeChanged+=(s,e)=>{double scale=Math.Min(1.16,Math.Max(.5,(scroll.ActualWidth-20)/1084));body.LayoutTransform=new ScaleTransform(scale,scale);};
        Open(0);
    }
    void Sidebar(){
        nav.Children.Clear();
        nav.Orientation=Orientation.Horizontal;
        var wordmark=Display("Coffee Control",25,White);
        nav.Children.Add(Row(Symbol("machine","#F6CB8A",38),Gap(10),wordmark,Gap(42)));
        foreach(int i in new[]{0,1,2,5,3,4}){
            int target=i;
            string fg=i==page?Ink:White;
            var tab=ButtonFor(Row(Symbol(symbolNames[i],fg,21),Gap(8),Text(pages[i],14,fg,true)),()=>Open(target),i==page?"#F6CB8A":Ink,fg,42);
            nav.Children.Add(tab);nav.Children.Add(Gap(4));
        }
    }
    public void Open(int which){
        bool changingPage=which!=page;
        page=which;Sidebar();body.Children.Clear();scroll.ScrollToTop();
        if(changingPage)Enter(body);
        current=new Slice(data,days,category,promo,end);
        previous=current.Start.AddDays(-days)>=first?new Slice(data,days,category,promo,current.Start.AddDays(-1)):null;
        var header=Row(Display(page==0?"Журнал продаж":pages[page],39,White),Gap(20),Text(current.Start.ToString("d MMMM")+"  —  "+end.ToString("d MMMM yyyy"),15,"#E1C5AA"));
        body.Children.Add(Pair(header,ButtonFor(Row(Glyph("\uE896",White,15),Gap(9),Text("Экспорт CSV",14,White,true)),Export,Mocha)));
        body.Children.Add(Gap(0,8));
        body.Children.Add(new Border{Height=1,Background=ColorOf("#563C2D")});body.Children.Add(Gap(0,10));
        if(page!=4){
            var filters=new StackPanel{Orientation=Orientation.Horizontal};
            foreach(int n in new[]{7,30,90,180}){
                int length=n;
                filters.Children.Add(ButtonFor(n+" дней",()=>{days=length;end=last;RefreshFilters();},days==n?Copper:White,days==n?White:Ink));
                filters.Children.Add(Gap(5));
            }
            filters.Children.Add(Gap(10));
            filters.Children.Add(FilterMenu(category,new[]{"Все категории"}.Concat(data.Select(r=>r.Category).Distinct()),v=>category=v));filters.Children.Add(Gap(9));
            filters.Children.Add(FilterMenu(promo,new[]{"Все продажи","По акции","Без акции"},v=>promo=v));
            var prev=ButtonFor(Glyph("\uE76B",Ink,13),()=>{end=end.AddDays(-days);RefreshFilters();});
            var next=ButtonFor(Glyph("\uE76C",Ink,13),()=>{end=end.AddDays(days);RefreshFilters();});
            prev.IsEnabled=previous!=null;next.IsEnabled=end<last;
            prev.Opacity=prev.IsEnabled?1:.35;next.Opacity=next.IsEnabled?1:.35;
            prev.ToolTip="Предыдущий период";next.ToolTip="Следующий период";
            body.Children.Add(Pair(filters,Row(prev,Gap(5),next,Gap(10),ButtonFor("Сбросить",()=>{days=30;end=last;category="Все категории";promo="Все продажи";RefreshFilters();},"#EAC5A2"))));
            body.Children.Add(Gap(0,17));
        }
        if(current.Rows.Count==0 && page!=4 && page!=3){body.Children.Add(Box(Text("В этой выборке нет продаж. Измените период или фильтры.",17)));return;}
        switch(page){
            case 0:Overview();break;
            case 1:Analytics();break;
            case 2:MenuView();break;
            case 3:Chat();break;
            case 4:Settings();break;
            case 5:Receipts();break;
        }
    }
}
}
