using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CoffeeControl {
class Sale {
    public DateTime Time;
    public string Item, Category, Payment;
    public int Id;
    public int Qty;
    public decimal Total;
    public bool Promo;
}
class Sales {
    public const string Header = "datetime,check_id,item,category,qty,price,total,promo,payment";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static void Generate(string path) {
        var rng = new Random(527);
        string[] names = {"Капучино","Латте","Американо","Флэт уайт","Айс-латте","Лимонад","Колд брю","Чизкейк","Брауни","Медовик","Круассан","Сэндвич"};
        string[] categories = {"Кофе","Холодные напитки","Десерты","Еда"};
        int[] group = {0,0,0,0,1,1,1,2,2,2,3,3}, prices = {230,250,160,260,280,210,270,310,190,290,180,340};
        int[] hours = {8,8,8,9,9,9,10,10,11,12,12,12,13,13,13,14,14,15,16,17,18,19};
        using (var file = new StreamWriter(path, false, new UTF8Encoding(true))) {
            file.WriteLine(Header);
            int id = 0;
            for (int d=0; d<180; d++) {
                var day = new DateTime(2026,3,1).AddDays(d);
                int n = (int)((78+rng.Next(21))*(day.DayOfWeek==DayOfWeek.Thursday ? .8 : 1));
                for (int i=0; i<n; i++) {
                    int[] weights = {24,18,13,9,day.Month>=6?14:4,day.Month>=6?9:3,2,6,6,1,9,6};
                    int draw = rng.Next(weights.Sum()), k=0;
                    while(draw>=weights[k]) draw-=weights[k++];
                    var time=day.AddHours(hours[rng.Next(hours.Length)]).AddMinutes(rng.Next(60));
                    int qty=rng.Next(100)<15?2:1, promo=rng.Next(100)<18?1:0;
                    decimal total=prices[k]*qty*(promo==1?.9m:1m);
                    file.WriteLine(string.Join(",",time.ToString("yyyy-MM-dd HH:mm",Inv),++id,names[k],categories[group[k]],qty,prices[k],total.ToString("0.00",Inv),promo,rng.Next(5)==0?"Наличные":"Карта"));
                }
            }
        }
    }
    public static List<Sale> Read(string path) {
        var rows = new List<Sale>();
        var ids = new HashSet<int>();
        using(var reader=new StreamReader(path)) {
            if(reader.ReadLine()!=Header) throw new InvalidDataException("Проверьте заголовок sales.csv.");
            string line;
            while((line=reader.ReadLine())!=null) {
                var p=line.Split(',');
                if(p.Length!=9 || p.Any(string.IsNullOrWhiteSpace) || !ids.Add(int.Parse(p[1],Inv))) throw new InvalidDataException("Некорректная строка или повтор номера чека.");
                var r=new Sale { Time=DateTime.ParseExact(p[0],"yyyy-MM-dd HH:mm",Inv),Item=p[2],Category=p[3],Qty=int.Parse(p[4],Inv),Total=decimal.Parse(p[6],Inv),Promo=p[7]=="1" };
                r.Id=int.Parse(p[1],Inv);
                r.Payment=p[8];
                decimal price=decimal.Parse(p[5],Inv);
                if((p[7]!="0" && p[7]!="1") || r.Qty<1 || price<=0 || r.Total!=decimal.Round(price*r.Qty*(r.Promo?.9m:1m),2)) throw new InvalidDataException("Проверьте количество, цену и скидку в CSV.");
                rows.Add(r);
            }
        }
        if(rows.Count==0) throw new InvalidDataException("В CSV нет чеков.");
        return rows;
    }
}
class Slice {
    public readonly List<Sale> Rows;
    public DateTime Start, End;
    public string Category, Promotion;
    public decimal Revenue { get {return Rows.Sum(r=>r.Total);} }
    public decimal Average { get {return Rows.Count==0?0:Revenue/Rows.Count;} }
    public static string Money(decimal n) {return n.ToString("N2",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";}
    public Slice(List<Sale> data,int days,string category,string promo)
        : this(data,days,category,promo,data.Max(r=>r.Time.Date)) {}
    public Slice(List<Sale> data,int days,string category,string promo,DateTime end) {
        End=end.Date; Start=End.AddDays(1-days); Category=category; Promotion=promo;
        Rows=data.Where(r=>r.Time.Date>=Start && r.Time.Date<=End && (category=="Все категории" || r.Category==category) && (promo=="Все продажи" || r.Promo==(promo=="По акции"))).ToList();
    }
    public IEnumerable<DateTime> Dates {get{return Enumerable.Range(0,(End-Start).Days+1).Select(i=>Start.AddDays(i));}}
    public static readonly string[] MoreQuestions={
        "Сколько выручки за период?", "Сколько было чеков?", "Какой средний чек?",
        "В какой день выручка была максимальной?", "Сколько оплатили картой?",
        "Сколько оплатили наличными?", "Какая категория приносит больше всего выручки?",
        "Сколько товаров продано?", "Какой чек самый крупный?", "Какова доля чеков по акции?"
    };
    public string Answer(string question) {
        string q=question.ToLowerInvariant(), result, evidence, next;
        var items=Rows.GroupBy(r=>r.Item).OrderByDescending(g=>g.Sum(r=>r.Total)).ToList();
        if(Rows.Count==0) {result="В выборке нет продаж."; evidence="По текущим фильтрам найдено 0 чеков."; next="Расширьте период или снимите фильтр.";}
        else if(q.Contains("налог") || q.Contains("режим налого")) {result="Выбор налогового режима выходит за рамки анализа продаж."; evidence="В CSV есть только продажи."; next="Обсудите условия бизнеса с бухгалтером.";}
        else if(q.Contains("прибыл") || q.Contains("заработ") || q.Contains("себестоим")) {result="Данных для расчёта прибыли недостаточно."; evidence="Выручка за период — "+Money(Revenue)+". Расходы и себестоимость неизвестны."; next="Добавьте затраты на продукты, аренду и оплату труда.";}
        else if(q.Contains("акци") && (q.Contains("доля") || q.Contains("долю") || q.Contains("процент"))) {
            int count=Rows.Count(r=>r.Promo);
            result=string.Format("По акции прошло {0:N1} % чеков.",100m*count/Rows.Count);
            evidence=count+" из "+Rows.Count+" чеков в выборке имеют признак акции."; next="Выберите «Все продажи», чтобы узнать долю среди всех чеков.";
        } else if(q.Contains("картой") || q.Contains("картами") || q.Contains("наличн")) {
            string payment=q.Contains("наличн")?"Наличные":"Карта";
            var paid=Rows.Where(r=>r.Payment==payment).ToList();
            result=payment+" — "+Money(paid.Sum(r=>r.Total))+".";
            evidence="Количество чеков с этим способом оплаты — "+paid.Count+" из "+Rows.Count+".";
            next="Откройте журнал чеков и введите способ оплаты в поиск.";
        } else if(q.Contains("категори") && (q.Contains("больше") || q.Contains("лид") || q.Contains("топ"))) {
            var leader=Rows.GroupBy(r=>r.Category).OrderByDescending(g=>g.Sum(r=>r.Total)).ThenBy(g=>g.Key).First();
            decimal amount=leader.Sum(r=>r.Total);
            result="Первое место по выручке занимает категория «"+leader.Key+"».";
            evidence=Money(amount)+" из "+Money(Revenue)+string.Format(" ({0:N1} %).",100*amount/Revenue);
            next="Откройте меню и посмотрите, какие позиции дают этой категории выручку.";
        } else if((q.Contains("день") || q.Contains("дата")) && (q.Contains("максим") || q.Contains("лучш") || q.Contains("рекорд"))) {
            var best=Rows.GroupBy(r=>r.Time.Date).OrderByDescending(g=>g.Sum(r=>r.Total)).ThenBy(g=>g.Key).First();
            result="Дневной максимум — "+Money(best.Sum(r=>r.Total))+".";
            evidence=best.Key.ToString("dd.MM.yyyy")+" в выборку попало "+best.Count()+" чек.";
            next="Сравните этот день с соседними датами на графике выручки.";
        } else if(q.Contains("чек") && (q.Contains("крупн") || q.Contains("самый большой") || q.Contains("максим"))) {
            var max=Rows.OrderByDescending(r=>r.Total).ThenBy(r=>r.Id).First();
            result="Самый крупный чек — "+Money(max.Total)+".";
            evidence="Чек № "+max.Id+" от "+max.Time.ToString("dd.MM.yyyy HH:mm")+". "+max.Item+", "+max.Qty+" шт.";
            next="Введите номер в журнале чеков, чтобы открыть операцию.";
        } else if(q.Contains("средний чек") || q.Contains("среднего чека")) {
            result="Средний чек составляет "+Money(Average)+".";
            evidence="Выручка "+Money(Revenue)+" разделена на число чеков ("+Rows.Count+").";
            next="Переключите график на средний чек, чтобы сравнить дни.";
        } else if((q.Contains("сколько") || q.Contains("количество")) && (q.Contains("товар") || q.Contains("единиц") || q.Contains("штук"))) {
            result="Продано "+Rows.Sum(r=>r.Qty)+" шт.";
            evidence="Количество сложено по "+Rows.Count+" чекам выбранной выборки.";
            next="Откройте меню и отсортируйте позиции по проданному количеству.";
        } else if((q.Contains("сколько") || q.Contains("количество")) && q.Contains("чек") && !q.Contains("акци") && !q.Contains("четвер")) {
            result="В выборке "+Rows.Count+" чек.";
            evidence="Период с "+Start.ToString("dd.MM.yyyy")+" по "+End.ToString("dd.MM.yyyy")+", "+Category+", "+Promotion+".";
            next="Откройте журнал, чтобы увидеть отдельные операции.";
        } else if((q.Contains("сколько выруч") || q.Contains("общая выручка") || q.Contains("выручка за период")) && !q.Contains("четвер")) {
            result="Выручка за период составила "+Money(Revenue)+".";
            evidence="Сумма по "+Rows.Count+" чекам с учётом скидок.";
            next="Сравните выручку с предыдущим периодом на главном графике.";
        } else if(q.Contains("четвер")) {
            Func<DateTime,bool> other=d=>d.DayOfWeek!=DayOfWeek.Thursday && d.DayOfWeek!=DayOfWeek.Saturday && d.DayOfWeek!=DayOfWeek.Sunday;
            decimal thu=Rows.Where(r=>r.Time.DayOfWeek==DayOfWeek.Thursday).Sum(r=>r.Total)/Dates.Count(d=>d.DayOfWeek==DayOfWeek.Thursday);
            decimal rest=Rows.Where(r=>other(r.Time)).Sum(r=>r.Total)/Dates.Count(other);
            result=rest==0?"Для сравнения нет выручки в остальные будни.":string.Format("Средняя дневная выручка по четвергам {0} на {1:N1} %.",thu<rest?"ниже":"выше или равна",Math.Abs(thu-rest)*100/rest);
            evidence="Четверг — "+Money(thu)+", остальные будни — "+Money(rest)+" в день."; next="Сверьте график работы и события по датам. Продажи сами по себе не объясняют причину.";
        } else if(q.Contains("акци") || q.Contains("скидк")) {
            result="По чекам можно сравнить средние суммы покупок.";
            evidence=string.Join(". ",Rows.GroupBy(r=>r.Promo).Select(g=>(g.Key?"По акции":"Без акции")+" — "+Money(g.Average(r=>r.Total))+" ("+g.Count()+" чек.)"));
            next="Снимите фильтр акции для сравнения групп. Для оценки эффекта нужен контрольный период.";
        } else if(q.Contains("заказ") || q.Contains("закуп") || q.Contains("молок") || q.Contains("зерн")) {
            result="Для заказа сырья нужны рецептуры и остатки."; evidence="За выбранный период продано "+Rows.Sum(r=>r.Qty)+" единиц меню. Расход ингредиентов в чеках отсутствует."; next="Сопоставьте продажи с техкартами, текущими остатками и сроками поставки.";
        } else if(q.Contains("час") || q.Contains("нагруз") || q.Contains("сотрудник") || q.Contains("смен")) {
            var peak=Rows.GroupBy(r=>r.Time.Hour).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).Take(2);
            result="Максимальная нагрузка приходится на эти часы."; evidence=string.Join(", ",peak.Select(g=>g.Key+":00 — "+g.Count()+" чек.")); next="Сверьте пики с расписанием бариста и очередями.";
        } else if(q.Contains("убрать") || q.Contains("слаб") || q.Contains("редко") || q.Contains("популяр") || q.Contains("топ") || q.Contains("лидер") || q.Contains("больше всего")) {
            bool low=q.Contains("убрать") || q.Contains("слаб") || q.Contains("редко");
            result=low?"Наименьший вклад в выручку у следующих позиций.":"Наибольший вклад в выручку у следующих позиций.";
            evidence=string.Join(", ",(low?items.AsEnumerable().Reverse():items).Take(low?2:3).Select(g=>g.Key+" — "+Money(g.Sum(r=>r.Total)))); next=low?"Проверьте маржу и роль этих позиций в заказах перед изменением меню.":"Проверьте наличие ингредиентов для лидеров.";
        } else {result="Для этого вопроса данных или сценария недостаточно."; evidence="Доступны чеки, позиции, часы продаж и скидки."; next="Спросите о четвергах, лидерах меню, акциях или часах нагрузки.";}
        return "Вывод\n"+result+"\n\nОснование\n"+evidence+"\n\nЧто сделать\n"+next;
    }
}
}
