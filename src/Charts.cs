using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CoffeeControl {
partial class Dashboard {
    static readonly string[] palette={Copper,Mocha,"#C48937","#B55D42","#805941"};
    static string Cash(decimal amount){return amount.ToString(amount%1==0?"N0":"N2")+" ₽";}
    static FrameworkElement Bar(double fraction,double width,string color,string track="#E6D2BB"){
        var fill=Box(null,color,0,4);fill.HorizontalAlignment=HorizontalAlignment.Left;
        fill.Width=Math.Max(0,Math.Min(1,fraction))*width;
        if(MotionEnabled){
            var growth=new ScaleTransform();
            fill.RenderTransform=growth;
            growth.BeginAnimation(ScaleTransform.ScaleXProperty,Ease(.08,1,270));
        }
        var bar=Box(fill,track,0,4);bar.Width=width;bar.Height=7;return bar;
    }
    static string Delta(decimal now,decimal before){
        if(before==0)return "Нет базы сравнения";
        decimal percent=(now-before)*100/before;
        return (percent>0?"↑ ":percent<0?"↓ ":"")+Math.Abs(percent).ToString("N1")+" %";
    }
    FrameworkElement Kpi(string name,string glyph,decimal now,decimal before,bool money){
        var label=Row(Symbol(glyph,Ink,25),Gap(8),Text(name,14,Sub,true));
        var delta=Text(previous==null?"Сравнение недоступно":Delta(now,before),13,Sub,true);
        return Stack(label,Gap(0,5),Row(Text(money?Cash(now):now.ToString("N0"),25,Ink,true),Gap(10),delta));
    }
    void Overview(){
        var a=current;var b=previous;
        var best=a.Rows.GroupBy(r=>r.Time.Date).OrderByDescending(g=>g.Sum(r=>r.Total)).First();
        var difference=b==null?"Нет полного периода для сравнения":Delta(a.Revenue,b.Revenue)+"  к предыдущему периоду";
        var revenue=Stack(Text("Выручка за период",16,"#F5E6CF",true),Display(Cash(a.Revenue),51,White),
            Text(difference,14,"#FFE0A3",true));
        var banner=Box(revenue,Ink,22,10);
        banner.Background=new ImageBrush(photo){Stretch=Stretch.UniformToFill};
        banner.Width=732;
        AddSteam(banner);
        var goalSales=category=="Все категории" && promo=="Все продажи"?a.Revenue:new Slice(data,days,"Все категории","Все продажи",end).Revenue;
        double progress=(double)(goalSales/(goal*days));
        var edit=ButtonFor(Glyph("\uE70F",Ink,14),()=>Open(4),"#EACFA5",Ink,27);
        edit.ToolTip="Изменить дневной план";
        var plan=Stack(Pair(Text("План кофейни",16,Ink,true),edit),Gap(0,6),
            Display(progress.ToString("P1"),34,Ink),Gap(0,6),Bar(progress,252,Copper),Gap(0,7),
            Text(Cash(goalSales)+" из "+Cash(goal*days),13,Ink));
        body.Children.Add(Row(banner,Gap(14),Sized(Box(plan,"#F4D5AE",20,10),294)));
        body.Children.Add(Gap(0,13));
        var bestDay=Stack(Row(Symbol("levels",Copper,23),Gap(8),Text("Лучший день",14,Sub,true)),
            Gap(0,5),Row(Text(Cash(best.Sum(r=>r.Total)),23,Ink,true),Gap(9),Text(best.Key.ToString("d MMM"),14,Sub)));
        var stats=Row(Sized(Box(Kpi("Чеки","receipt",a.Rows.Count,b==null?0:b.Rows.Count,false),White,14),225),Gap(2),
            Sized(Box(Kpi("Средний чек","cup",decimal.Round(a.Average,2),b==null?0:decimal.Round(b.Average,2),true),White,14),280),Gap(2),
            Sized(Box(Kpi("Продано, шт.","beans",a.Rows.Sum(r=>r.Qty),b==null?0:b.Rows.Sum(r=>r.Qty),false),White,14),245),Gap(2),
            Sized(Box(bestDay,White,14),284));
        body.Children.Add(stats);body.Children.Add(Gap(0,15));
        var top=Stack(Pair(Display("Лидеры продаж",22,White),ButtonFor("В меню  →",()=>Open(2),"#784932",White,30)),Gap(0,14));
        var leaders=a.Rows.GroupBy(r=>r.Item).OrderByDescending(g=>g.Sum(r=>r.Total)).Take(5).ToList();
        int i=0;
        foreach(var group in leaders){
            var total=group.Sum(r=>r.Total);
            top.Children.Add(Pair(Row(Text((i+1).ToString("00"),12,"#D6BE93",true),Gap(12),Text(group.Key,15,White,true)),Text(Cash(total),14,White,true)));
            top.Children.Add(Gap(0,6));top.Children.Add(Bar((double)(total/leaders[0].Sum(r=>r.Total)),324,i++==0?"#F4BF78":"#E6B68B","#885D45"));
            top.Children.Add(Gap(0,13));
        }
        body.Children.Add(Row(Sized(Box(Chart()),664),Gap(16),Sized(Box(top,"#512F20"),360)));
        body.Children.Add(Gap(0,15));
        var insight=Row(Symbol("chat","#F6CB8A",30),Gap(14),Stack(Text("Помощник владельца",16,White,true),
            Text("Ответы по данным выбранного периода",13,"#DDD0C6")));
        body.Children.Add(Box(Pair(insight,ButtonFor("Задать вопрос   →",()=>Open(3),"#F6CB8A")),Ink,16));
    }
    decimal[] Series(Slice selection){
        var groups=selection.Rows.ToLookup(r=>r.Time.Date);
        return selection.Dates.Select(d=>metric==0?groups[d].Sum(r=>r.Total):metric==1?groups[d].Count():groups[d].Select(r=>r.Total).DefaultIfEmpty().Average()).ToArray();
    }
    FrameworkElement Chart(){
        var choices=Row();int index=0;
        foreach(var title in new[]{"Выручка","Чеки","Средний чек"}){
            int id=index++;
            choices.Children.Add(ButtonFor(title,()=>{metric=id;Open(page);},metric==id?"#F5DABA":White,metric==id?Copper:Sub,32));
        }
        var chart=Stack(Pair(Display("Динамика по дням",22,Ink),choices),Gap(0,12));
        var canvas=new Canvas{Width=628,Height=188};
        var values=Series(current);var old=previous==null?new decimal[0]:Series(previous);
        double maximum=Math.Max(1,(double)values.Concat(old).Max()*1.08);
        for(int i=0;i<5;i++){
            int y=8+38*i;
            canvas.Children.Add(new Line{X1=65,X2=614,Y1=y,Y2=y,Stroke=ColorOf("#EBDBCA")});
            var label=Text((maximum*(4-i)/4).ToString("N0"),12,Sub);Canvas.SetTop(label,y-8);canvas.Children.Add(label);
            int k=(int)Math.Round((days-1)*i/4.0);
            var date=Text(current.Start.AddDays(k).ToString("dd.MM"),12,Sub);Canvas.SetTop(date,168);Canvas.SetLeft(date,46+549.0*k/(days-1));canvas.Children.Add(date);
        }
        var seriesLayer=new Canvas{Width=628,Height=166,IsHitTestVisible=false};
        canvas.Children.Add(seriesLayer);
        for(int pass=0;pass<2;pass++){
            var series=pass==0?old:values;
            if(series.Length==0)continue;
            var line=new Polyline{Stroke=ColorOf(pass==0?"#B99779":Copper),StrokeThickness=pass==0?1.8:2.8,StrokeLineJoin=PenLineJoin.Round};
            if(pass==0)line.StrokeDashArray=new DoubleCollection{4,3};
            for(int j=0;j<days;j++)line.Points.Add(new Point(65+549.0*j/(days-1),160-152*(double)series[j]/maximum));
            if(pass==1){
                var area=new Polygon{Points=line.Points.Clone(),Fill=new LinearGradientBrush(Color.FromArgb(66,166,77,29),Color.FromArgb(0,166,77,29),90)};
                area.Points.Add(new Point(614,160));area.Points.Add(new Point(65,160));seriesLayer.Children.Add(area);
            }
            seriesLayer.Children.Add(line);
        }
        RevealChart(seriesLayer);
        var cursor=new Line{Y1=8,Y2=160,Stroke=ColorOf(Sub),StrokeDashArray=new DoubleCollection{2,3},IsHitTestVisible=false,Visibility=Visibility.Hidden};
        var dot=new Ellipse{Width=9,Height=9,Stroke=ColorOf(White),StrokeThickness=2,Fill=ColorOf(Copper),IsHitTestVisible=false,Visibility=Visibility.Hidden};
        canvas.Children.Add(cursor);canvas.Children.Add(dot);
        canvas.MouseLeave+=(s,e)=>{cursor.Visibility=Visibility.Hidden;dot.Visibility=Visibility.Hidden;};
        for(int j=0;j<days;j++){
            var hit=new Rectangle{Height=161,Width=549.0/(days-1),Fill=Brushes.Transparent};
            int dayIndex=j;
            hit.MouseEnter+=(s,e)=>{
                double x=65+549.0*dayIndex/(days-1);
                cursor.X1=cursor.X2=x;cursor.Visibility=Visibility.Visible;
                Canvas.SetLeft(dot,x-4.5);Canvas.SetTop(dot,155.5-152*(double)values[dayIndex]/maximum);
                dot.Visibility=Visibility.Visible;
            };
            hit.ToolTip=current.Start.AddDays(j).ToString("d MMMM")+"   "+(metric==1?values[j].ToString():Cash(decimal.Round(values[j],2)));
            if(previous!=null)hit.ToolTip+="\n"+previous.Start.AddDays(j).ToString("d MMMM")+"   "+(metric==1?old[j].ToString():Cash(decimal.Round(old[j],2)));
            ToolTipService.SetInitialShowDelay(hit,60);Canvas.SetLeft(hit,65+549.0*j/(days-1)-hit.Width/2);canvas.Children.Add(hit);
        }
        chart.Children.Add(canvas);chart.Children.Add(Gap(0,10));
        chart.Children.Add(Row(Text("━━   Выбранный период",13,Copper,true),Gap(24),Text(previous==null?"Сравнение недоступно":"┄┄   "+previous.Start.ToString("dd.MM")+" — "+previous.End.ToString("dd.MM")+"  ·  предыдущий период",13,Sub)));
        return chart;
    }
    void Analytics(){
        var cells=Stack(Text("Нагрузка по часам",20,Ink,true),Gap(0,4),Text("Число чеков за период. Чем насыщеннее цвет, тем выше нагрузка.",14,Sub),Gap(0,16));
        var counts=current.Rows.ToLookup(r=>new {r.Time.DayOfWeek,r.Time.Hour});
        int peak=counts.Max(g=>g.Count());
        for(int day=-1;day<7;day++){
            var row=Row(Sized(Text(day<0?"":new[]{"Пн","Вт","Ср","Чт","Пт","Сб","Вс"}[day],14,Sub,true),44));
            for(int hour=8;hour<20;hour++){
                var group=counts[new {DayOfWeek=(DayOfWeek)((day+1)%7),Hour=hour}];
                double t=(double)group.Count()/peak;
                var text=Text(day<0?hour+":00":group.Count().ToString(),14,day<0?Sub:(int)(t*6)>=4?White:Ink,true);text.TextAlignment=TextAlignment.Center;
                var tile=Sized(Box(text,day<0?White:new[]{"#F6F1EB","#F5E1C9","#EEC396","#DB925B","#A65127","#853D25","#602C20"}[(int)(t*6)],9,7),75);
                if(day>=0)tile.ToolTip=Cash(group.Sum(r=>r.Total));
                row.Children.Add(tile);row.Children.Add(Gap(5));
            }
            cells.Children.Add(row);cells.Children.Add(Gap(0,5));
        }
        body.Children.Add(Box(cells));body.Children.Add(Gap(0,16));
        var cats=Stack(Text("Выручка по категориям",18,Ink,true));
        int i=0;
        foreach(var g in current.Rows.GroupBy(r=>r.Category).OrderByDescending(g=>g.Sum(r=>r.Total))){
            double part=(double)(g.Sum(r=>r.Total)/current.Revenue);
            cats.Children.Add(Gap(0,13));cats.Children.Add(Pair(Text(g.Key),Text(part.ToString("P1"),14,Ink,true)));cats.Children.Add(Gap(0,5));cats.Children.Add(Bar(part,476,palette[i++%palette.Length]));
        }
        var comparison=Stack(Text("Средний чек по акциям",18,Ink,true));
        foreach(var g in current.Rows.GroupBy(r=>r.Promo)){
            comparison.Children.Add(Gap(0,12));comparison.Children.Add(Pair(Text((g.Key?"По акции":"Без акции")+"  ·  "+g.Count()+" чек."),Text(Cash(decimal.Round(g.Average(r=>r.Total),2)),15,Copper,true)));
        }
        comparison.Children.Add(Gap(0,17));comparison.Children.Add(Text("Способы оплаты",18,Ink,true));
        foreach(var g in current.Rows.GroupBy(r=>r.Payment)){
            comparison.Children.Add(Gap(0,10));comparison.Children.Add(Pair(Text(g.Key),Text(Cash(g.Sum(r=>r.Total)),15,Mocha,true)));
        }
        body.Children.Add(Row(Sized(Box(cats),512),Gap(16),Sized(Box(comparison),512)));
    }
}
}
