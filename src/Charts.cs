using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CoffeeControl {
partial class Dashboard {
    static readonly string[] palette={Copper,Mint,"#B2842A","#7D659A","#407787"};
    static string Cash(decimal amount){return amount.ToString(amount%1==0?"N0":"N2")+" ₽";}
    static FrameworkElement Bar(double fraction,double width,string color){
        var fill=Box(null,color,0,4);fill.HorizontalAlignment=HorizontalAlignment.Left;
        fill.Width=Math.Max(0,Math.Min(1,fraction))*width;
        var bar=Box(fill,"#EEE8E2",0,4);bar.Width=width;bar.Height=7;return bar;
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
        var turnover=Box(Stack(Text("ВЫРУЧКА ЗА ПЕРИОД",13,"#D6E4FF",true),
            Display(Cash(a.Revenue),53,White),Text(difference,15,"#E8FF78",true)),Copper,20,0);
        turnover.Width=560;
        var hero=Box(Stack(Text("ЛУЧШИЙ ДЕНЬ",12,"#FCE4C1",true),Gap(0,10),
            Display(best.Key.ToString("d MMMM"),30,White),
            Text(Cash(best.Sum(r=>r.Total))+"   /   "+best.Count()+" чеков",15,White,true)),Ink,20,0);
        hero.Background=new ImageBrush(photo){Stretch=Stretch.UniformToFill};hero.Width=480;
        body.Children.Add(Row(turnover,hero));
        var goalSales=category=="Все категории" && promo=="Все продажи"?a.Revenue:new Slice(data,days,"Все категории","Все продажи",end).Revenue;
        double progress=(double)(goalSales/(goal*days));
        var plan=Stack(Pair(Text("План кофейни",14,Ink,true),ButtonFor(Glyph("\uE70F",Ink,13),()=>Open(4),"#E8FF78",Ink,24)),
            Row(Text(progress.ToString("P1"),24,Ink,true),Gap(8),Text("из "+Cash(goal*days),13,Sub)),Gap(0,6),Bar(progress,233,Ink));
        var stats=Row(Sized(Box(Kpi("Чеки","receipt",a.Rows.Count,b==null?0:b.Rows.Count,false),White,12,0),250),
            Sized(Box(Kpi("Средний чек","cup",decimal.Round(a.Average,2),b==null?0:decimal.Round(b.Average,2),true),White,12,0),280),
            Sized(Box(Kpi("Продано, шт.","beans",a.Rows.Sum(r=>r.Qty),b==null?0:b.Rows.Sum(r=>r.Qty),false),White,12,0),245),
            Sized(Box(plan,"#E8FF78",12,0),265));
        body.Children.Add(stats);body.Children.Add(Gap(0,17));
        var top=Stack(Pair(Display("Лидеры продаж",22,Ink),ButtonFor("Все  →",()=>Open(2),Paper,Ink,30)),Gap(0,11));
        var leaders=a.Rows.GroupBy(r=>r.Item).OrderByDescending(g=>g.Sum(r=>r.Total)).Take(5).ToList();
        int i=0;
        foreach(var group in leaders){
            var total=group.Sum(r=>r.Total);
            top.Children.Add(Pair(Text((i+1).ToString("00")+"    "+group.Key,15,Ink,true),Text(Cash(total),14,Ink,true)));
            top.Children.Add(Gap(0,6));top.Children.Add(Bar((double)(total/leaders[0].Sum(r=>r.Total)),324,palette[i++]));
            top.Children.Add(Gap(0,13));
        }
        body.Children.Add(Row(Sized(Box(Chart()),664),Gap(16),Sized(Box(top),360)));
        body.Children.Add(Gap(0,15));
        var insight=Row(Symbol("chat","#E8FF78",30),Gap(14),Stack(Text("Помощник владельца",16,White,true),
            Text("Ответы по данным выбранного периода",13,"#DDD0C6")));
        body.Children.Add(Box(Pair(insight,ButtonFor("Задать вопрос   →",()=>Open(3),"#E8FF78")),Ink,16));
    }
    decimal[] Series(Slice selection){
        var groups=selection.Rows.ToLookup(r=>r.Time.Date);
        return selection.Dates.Select(d=>metric==0?groups[d].Sum(r=>r.Total):metric==1?groups[d].Count():groups[d].Select(r=>r.Total).DefaultIfEmpty().Average()).ToArray();
    }
    FrameworkElement Chart(){
        var choices=Row();int index=0;
        foreach(var title in new[]{"Выручка","Чеки","Средний чек"}){
            int id=index++;
            choices.Children.Add(ButtonFor(title,()=>{metric=id;Open(page);},metric==id?"#DBE4FC":White,metric==id?Copper:Sub,32));
        }
        var chart=Stack(Pair(Display("Динамика по дням",22,Ink),choices),Gap(0,12));
        var canvas=new Canvas{Width=628,Height=188};
        var values=Series(current);var old=previous==null?new decimal[0]:Series(previous);
        double maximum=Math.Max(1,(double)values.Concat(old).Max()*1.08);
        for(int i=0;i<5;i++){
            int y=8+38*i;
            canvas.Children.Add(new Line{X1=65,X2=614,Y1=y,Y2=y,Stroke=ColorOf("#EDE7E1")});
            var label=Text((maximum*(4-i)/4).ToString("N0"),12,Sub);Canvas.SetTop(label,y-8);canvas.Children.Add(label);
            int k=(int)Math.Round((days-1)*i/4.0);
            var date=Text(current.Start.AddDays(k).ToString("dd.MM"),12,Sub);Canvas.SetTop(date,168);Canvas.SetLeft(date,46+549.0*k/(days-1));canvas.Children.Add(date);
        }
        for(int pass=0;pass<2;pass++){
            var series=pass==0?old:values;
            if(series.Length==0)continue;
            var line=new Polyline{Stroke=ColorOf(pass==0?"#9BADA6":Copper),StrokeThickness=pass==0?1.8:2.8,StrokeLineJoin=PenLineJoin.Round};
            if(pass==0)line.StrokeDashArray=new DoubleCollection{4,3};
            for(int j=0;j<days;j++)line.Points.Add(new Point(65+549.0*j/(days-1),160-152*(double)series[j]/maximum));
            if(pass==1){
                var area=new Polygon{Points=line.Points.Clone(),Fill=new LinearGradientBrush(Color.FromArgb(95,54,94,219),Color.FromArgb(3,54,94,219),90)};
                area.Points.Add(new Point(614,160));area.Points.Add(new Point(65,160));canvas.Children.Add(area);
            }
            canvas.Children.Add(line);
        }
        for(int j=0;j<days;j++){
            var hit=new Rectangle{Height=161,Width=549.0/(days-1),Fill=Brushes.Transparent};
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
                var text=Text(day<0?hour+":00":group.Count().ToString(),14,day<0?Sub:t>.56?White:Ink,true);text.TextAlignment=TextAlignment.Center;
                var tile=Sized(Box(text,day<0?White:new[]{"#F6F1EB","#F5E1C9","#EEC396","#DB925B","#B76034","#853D25","#602C20"}[(int)(t*6)],9,7),75);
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
            comparison.Children.Add(Gap(0,10));comparison.Children.Add(Pair(Text(g.Key),Text(Cash(g.Sum(r=>r.Total)),15,Mint,true)));
        }
        body.Children.Add(Row(Sized(Box(cats),512),Gap(16),Sized(Box(comparison),512)));
    }
}
}