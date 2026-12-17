using System;
using System.IO;
using System.Globalization;
using System.Threading;
using System.Windows;

namespace CoffeeControl {
class Program {
    [STAThread] static int Main(string[] args){
        Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
        try{
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sales.csv");
            if(args.Length==2 && args[0]=="--generate"){if(File.Exists(args[1]))throw new IOException("Файл уже существует.");Sales.Generate(args[1]);return 0;}
            var rows=Sales.Read(path);
            new Application().Run(new Dashboard(rows));
            return 0;
        }catch(Exception ex){MessageBox.Show(ex.Message,"Coffee Control",MessageBoxButton.OK,MessageBoxImage.Error);return 1;}
    }
}
}
