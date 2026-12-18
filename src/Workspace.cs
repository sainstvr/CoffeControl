using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using System.Text;
using Microsoft.Win32;

namespace CoffeeControl {
partial class Dashboard {
    static DataGrid Table(){
        var table=new DataGrid{Height=485,AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,CanUserResizeRows=false,HeadersVisibility=DataGridHeadersVisibility.Column,GridLinesVisibility=DataGridGridLinesVisibility.None,RowHeight=39,ColumnHeaderHeight=41,FontSize=15,Background=ColorOf(White),BorderThickness=new Thickness(0),RowBackground=ColorOf(White),AlternatingRowBackground=ColorOf("#F7E9D7"),Foreground=ColorOf(Ink)};
        var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
        header.Setters.Add(new Setter(Control.BackgroundProperty,ColorOf("#EBCDAA")));
        header.Setters.Add(new Setter(Control.ForegroundProperty,ColorOf("#432416")));
        header.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));
        header.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,0,0,0)));
        table.ColumnHeaderStyle=header;
        var style=new Style(typeof(DataGridCell));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(7,7,0,0)));
        table.CellStyle=style;
        return table;
    }
    static void Columns(DataGrid table,params string[] columns){
        foreach(var c in columns){
            var pair=c.Split('|');
            table.Columns.Add(new DataGridTextColumn{Header=pair[0],Binding=new System.Windows.Data.Binding(pair[1]){StringFormat=pair.Length>2?pair[2]:null,ConverterCulture=System.Globalization.CultureInfo.CurrentCulture},Width=new DataGridLength(pair[1]=="Item"?1.5:1,DataGridLengthUnitType.Star)});
        }
    }
    void MenuView(){
        var table=Table();
        Columns(table,"Название|Item","Категория|Category","Продано|Units","Чеки|Checks","Выручка, ₽|Sales|N2","Доля, %|Share|N1","Изменение|Trend");
        var old=previous==null?new List<Sale>():previous.Rows;
        var total=current.Revenue;
        var items=current.Rows.GroupBy(r=>r.Item).Select(g=>new {Item=g.Key,Category=g.First().Category,Units=g.Sum(r=>r.Qty),Checks=g.Count(),Sales=g.Sum(r=>r.Total),Share=100*g.Sum(r=>r.Total)/total,Trend=previous==null?"—":Delta(g.Sum(r=>r.Total),old.Where(r=>r.Item==g.Key).Sum(r=>r.Total))}).OrderByDescending(x=>x.Sales).ToList();
        table.ItemsSource=items;
        table.MouseDoubleClick+=(s,e)=>{if(table.SelectedIndex>=0){search="\""+items.First(x=>x.Equals(table.SelectedItem)).Item+"\"";Open(5);}};
        body.Children.Add(Box(Stack(Text("Меню  ·  "+items.Count+" поз.",20,Ink,true),Gap(0,6),Text("Нажмите заголовок для сортировки. Двойной щелчок по позиции откроет её чеки.",14,Sub),Gap(0,17),table)));
    }
    IEnumerable<Sale> Filtered(){
        if(search.Length>=2 && search.StartsWith("\"") && search.EndsWith("\""))
            return current.Rows.Where(r=>string.Equals(r.Item,search.Substring(1,search.Length-2),StringComparison.CurrentCultureIgnoreCase));
        return current.Rows.Where(r=>string.IsNullOrEmpty(search) || r.Item.IndexOf(search,StringComparison.CurrentCultureIgnoreCase)>=0 || r.Id.ToString()==search || r.Payment.IndexOf(search,StringComparison.CurrentCultureIgnoreCase)>=0);
    }
    void Receipts(){
        var table=Table();Columns(table,"№ чека|Id","Дата|Time|dd.MM HH:mm","Позиция|Item","Кол-во|Qty","Оплата|Payment","Скидка|Discount","Итого, ₽|Total|N2");
        var input=new TextBox{Foreground=ColorOf(Ink),Background=ColorOf("#FFFBF4"),BorderBrush=ColorOf("#AE8461"),Width=330,Padding=new Thickness(9),Text=search,FontSize=15};
        var count=Text("",15,Copper,true);
        Action refresh=()=>{
            var rows=Filtered().OrderByDescending(r=>r.Time).Select(r=>new {r.Id,r.Time,r.Item,r.Qty,r.Payment,Discount=r.Promo?"10 %":"—",r.Total}).ToList();
            table.ItemsSource=rows;count.Text=rows.Count.ToString("N0")+" чек.   ·   "+Cash(rows.Sum(r=>r.Total));
        };
        input.TextChanged+=(s,e)=>{search=input.Text.Trim();refresh();};refresh();
        body.Children.Add(Box(Stack(Pair(Text("Журнал продаж",20,Ink,true),count),Gap(0,14),Row(input,Gap(12),ButtonFor("Очистить",()=>input.Clear(),Paper),Gap(16),Text("Поиск по номеру, названию или способу оплаты",14,Sub)),Gap(0,15),table)));
    }
    public static void WriteExport(string file,IEnumerable<Sale> rows){
        using(var writer=new StreamWriter(file,false,new UTF8Encoding(true))){
            writer.WriteLine("Чек;Дата;Позиция;Категория;Количество;Сумма;Скидка;Оплата");
            foreach(var r in rows)writer.WriteLine(string.Join(";",r.Id,r.Time.ToString("dd.MM.yyyy HH:mm"),Cell(r.Item),Cell(r.Category),r.Qty,r.Total.ToString("F2"),r.Promo?"10%":"0%",Cell(r.Payment)));
        }
    }
    static string Cell(string text){
        if("=+-@".Contains(text.TrimStart().FirstOrDefault()))text="'"+text;
        return "\""+text.Replace("\"","\"\"")+"\"";
    }
    void Export(){
        var dialog=new SaveFileDialog{FileName="Продажи_"+current.Start.ToString("yyyy-MM-dd")+"_"+end.ToString("yyyy-MM-dd")+".csv",Filter="CSV (*.csv)|*.csv"};
        if(dialog.ShowDialog(this)!=true)return;
        if(string.Equals(dialog.FileName,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sales.csv"),StringComparison.OrdinalIgnoreCase)){MessageBox.Show("Выберите отдельный файл для отчёта.");return;}
        try{WriteExport(dialog.FileName,page==5?Filtered():current.Rows);MessageBox.Show("Выгрузка сохранена.");}catch(Exception ex){MessageBox.Show(ex.Message);}
    }
    void Chat(){
        var log=Stack();
        var history=new ScrollViewer{Content=log,Height=335,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        for(int i=0;i<messages.Count;i++){
            var message=messages[i];
            var bubble=Box(Text(message.Substring(1),15,Ink),message[0]=='Q'?"#F4C997":Paper,15,12);
            bubble.HorizontalAlignment=message[0]=='Q'?HorizontalAlignment.Right:HorizontalAlignment.Left;
            bubble.MaxWidth=820;log.Children.Add(bubble);log.Children.Add(Gap(0,10));
            if(showReply && i==messages.Count-1)Enter(bubble);
        }
        if(messages.Count==0)log.Children.Add(Box(Stack(Text("Что происходит в кофейне?",24,Ink,true),Gap(0,10),Text("Сравните продажи по дням, узнайте часы пик или найдите слабые позиции меню.",16,Sub)),Paper,28));
        history.Loaded+=(s,e)=>history.ScrollToEnd();
        var entry=new TextBox{Foreground=ColorOf(Ink),Background=ColorOf("#FFFBF4"),BorderBrush=ColorOf("#AE8461"),Text=draft,FontSize=16,Padding=new Thickness(12),MaxLength=1500,VerticalContentAlignment=VerticalAlignment.Center};
        entry.TextChanged+=(s,e)=>draft=entry.Text;
        entry.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;Submit(entry.Text);}};
        var examples=new WrapPanel();
        foreach(var example in new[]{"Почему в четверг ниже выручка?","Что убрать из меню?","Когда нужно больше сотрудников?","Помогают ли акции?"}){
            string q=example;examples.Children.Add(ButtonFor(q,()=>Submit(q),"#F3D9BB",Ink));examples.Children.Add(Gap(8));
        }
        var more=ButtonFor("Ещё 10 вопросов  ▾",()=>{},Paper,Ink);
        var list=new ContextMenu{FontSize=15};
        foreach(string question in Slice.MoreQuestions){
            string selected=question;
            var option=new MenuItem{Header=selected};
            option.Click+=(s,e)=>Submit(selected);
            list.Items.Add(option);
        }
        more.Click+=(s,e)=>{list.PlacementTarget=more;list.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;list.IsOpen=true;};
        examples.Children.Add(more);
        var send=ButtonFor("Отправить  →",()=>Submit(entry.Text),Copper,White,48);
        body.Children.Add(Box(Stack(Pair(Text("Локальный помощник",18,Ink,true),ButtonFor("Очистить диалог",()=>{messages.Clear();Open(3);},Paper)),Gap(0,14),history,Gap(0,12),examples,Gap(0,16),Pair(entry,Row(Gap(12),send)))));
    }
    bool showReply;
    public void Submit(string value){
        string q=value.Trim();
        if(q.Length==0)return;
        string response=current.Answer(q);
        draft="";
        messages.Add("Q"+q);
        messages.Add("A"+response);
        showReply=true;
        Open(3);
        showReply=false;
    }
    void Settings(){
        var field=new TextBox{Foreground=ColorOf(Ink),Background=ColorOf("#FFFBF4"),BorderBrush=ColorOf("#AE8461"),Text=goal.ToString("0"),Width=200,FontSize=17,Padding=new Thickness(9)};
        var note=Text("",14,Mocha,true);
        var preview=Text("",26,Ink,true);
        Action updatePreview=()=>{
            int daily;
            bool valid=int.TryParse(field.Text,out daily) && daily>=1 && daily<=100000000;
            preview.Text=valid?Cash((decimal)daily*days):"—";
            note.Text="";
        };
        field.TextChanged+=(sender,args)=>updatePreview();updatePreview();
        var save=ButtonFor("Сохранить план",()=>{
            int value;if(!int.TryParse(field.Text,out value) || value<1 || value>100000000){note.Text="Введите целое число от 1 до 100 000 000.";return;}
            try{Directory.CreateDirectory(Path.GetDirectoryName(goalPath));File.WriteAllText(goalPath,value.ToString());goal=value;note.Text="План сохранён.";
                if(SystemParameters.ClientAreaAnimation && System.Windows.Input.InputManager.Current.MostRecentInputDevice is MouseDevice){
                    var confirmation=new System.Windows.Media.Animation.DoubleAnimation(0.35,1,MotionTime(150)){
                        FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop};
                    note.BeginAnimation(OpacityProperty,confirmation);
                }}catch(Exception ex){MessageBox.Show(ex.Message);}
        },Copper,White,43);
        var editor=Stack(Text("Дневной план выручки",23,Ink,true),Gap(0,8),
            Text("Введите цель в рублях для всей кофейни.",15,Sub),Gap(0,18),Row(field,Gap(12),save),Gap(0,9),note);
        var summary=Stack(Text("Цель за выбранный период",15,Ink,true),Gap(0,14),preview,Gap(0,8),
            Text(current.Start.ToString("d MMM")+" — "+current.End.ToString("d MMM")+" · "+days+" дн.",14,Sub));
        body.Children.Add(Row(Sized(Box(editor,White,24,10),644),Gap(16),Sized(Box(summary,"#F4D5AE",24,10),380)));
        body.Children.Add(Gap(0,18));

    }
}
}
