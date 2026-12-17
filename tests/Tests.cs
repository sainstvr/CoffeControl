using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;

namespace CoffeeControl {
static class Tests {
    static int checks;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;Console.WriteLine("PASS  "+name);}
    [STAThread] static void Main(string[] args){
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
        var rows=Sales.Read(args[0]); string temp=Path.GetTempFileName();
        try {
            Sales.Generate(temp);using(var sha=SHA256.Create())Check(sha.ComputeHash(File.ReadAllBytes(temp)).SequenceEqual(sha.ComputeHash(File.ReadAllBytes(args[0]))),"reproducible CSV");
            File.WriteAllText(temp,Sales.Header+"\n2026-03-01 09:00,1,A,B,1,100,90,1,card\n2026-03-02 09:00,2,A,B,2,100,200,0,card\n");
            var fixture=Sales.Read(temp);var known=new Slice(fixture,7,"Все категории","Все продажи");
            Check(known.Revenue==290 && known.Average==145 && fixture.Sum(r=>r.Qty)==3,"known totals, discount and mean");
            File.AppendAllText(temp,"2026-03-02 09:00,2,A,B,2,100,200,0,card\n");
            bool rejected=false;try{Sales.Read(temp);}catch(InvalidDataException){rejected=true;}Check(rejected,"duplicate receipt rejected");
        }finally{File.Delete(temp);}
        Check(rows.Count>=8000 && rows.Select(r=>r.Time.Date).Distinct().Count()==180 && rows.Select(r=>r.Item).Distinct().Count()==12,"dataset coverage");
        var timer=Stopwatch.StartNew();
        DateTime lastDate=rows.Max(r=>r.Time.Date);
        foreach(int days in new[]{7,30,90,180}){
            var slice=new Slice(rows,days,"Кофе","По акции");
            var refRows=rows.Where(r=>r.Time.Date>lastDate.AddDays(-days) && r.Category=="Кофе" && r.Promo);
            Check(slice.Rows.Count==refRows.Count() && slice.Revenue==refRows.Sum(r=>r.Total),"filters "+days);
        }
        var a=new Slice(rows,30,"Все категории","Все продажи");
        foreach(var pair in new[]{new[]{"Почему в четверг меньше выручки?","остальные будни"},new[]{"Какие позиции приносят больше всего денег?","Наибольший"},new[]{"Когда нужно больше сотрудников?","час"},new[]{"Что убрать из меню?","Наименьший"},new[]{"Помогают ли акции?","По акции"},new[]{"Что заказать на следующую неделю?","рецептуры"},new[]{"Сколько я заработаю?","себестоимость"},new[]{"Какой налоговый режим выбрать?","бухгалтером"},new[]{"Кто выиграет матч?","недостаточно"}}){
            var ans=a.Answer(pair[0]);Check(ans.StartsWith("Вывод") && ans.Contains("Основание") && ans.Contains("Что сделать") && ans.Contains(pair[1]),pair[0]);
        }
        var expected=new[]{Slice.Money(a.Revenue),a.Rows.Count+" чек",Slice.Money(a.Average),
            Slice.Money(a.Rows.GroupBy(r=>r.Time.Date).Max(g=>g.Sum(r=>r.Total))),
            Slice.Money(a.Rows.Where(r=>r.Payment=="Карта").Sum(r=>r.Total)),
            Slice.Money(a.Rows.Where(r=>r.Payment=="Наличные").Sum(r=>r.Total)),
            Slice.Money(a.Rows.GroupBy(r=>r.Category).Max(g=>g.Sum(r=>r.Total))),
            a.Rows.Sum(r=>r.Qty)+" шт.",Slice.Money(a.Rows.Max(r=>r.Total)),
            (100m*a.Rows.Count(r=>r.Promo)/a.Rows.Count).ToString("N1")+" %"};
        for(int i=0;i<expected.Length;i++)Check(a.Answer(Slice.MoreQuestions[i]).Contains(expected[i]),Slice.MoreQuestions[i]);
        Check(new Slice(rows,7,"Нет","Все продажи").Answer("Что убрать?").Contains("0 чеков"),"empty result");
        var prev=new Slice(rows,30,"Все категории","Все продажи",a.Start.AddDays(-1));
        Check(prev.Rows.All(r=>r.Time<a.Start) && prev.Dates.Count()==30,"prior window");
        string export=Path.GetTempFileName();
        try{
            Dashboard.WriteExport(export,a.Rows);
            Check(File.ReadAllLines(export).Length==a.Rows.Count+1,"CSV export");
        }finally{File.Delete(export);}
        var form=new Dashboard(rows){ShowInTaskbar=false,Opacity=0,Width=1340,Height=920};
        form.Show();
        for(int page=0;page<6;page++){
            form.Open(page);
            if(page==3)form.Submit("Почему в четверг ниже выручка?");
            form.UpdateLayout();
            form.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var view=(System.Windows.FrameworkElement)form.Content;
            var bitmap=new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(view);
            if(args.Length>1 && !string.IsNullOrEmpty(args[1])){
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using(var output=File.Create(Path.Combine(args[1],"screen"+page+".png")))encoder.Save(output);
            }
        }
        form.Close();
        Check(true,"six desktop views render");
        Console.WriteLine("Checks: "+checks+"; rows: "+rows.Count+"; 30d revenue: "+a.Revenue+"; checks: "+a.Rows.Count+"; average: "+a.Average+"; seconds: "+timer.Elapsed.TotalSeconds);
    }
}
}
