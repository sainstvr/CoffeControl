using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CoffeeControl {
partial class Dashboard {
    // All symbols share a 32-unit drawing surface with square terminals.
    static readonly Dictionary<string,string> engravings=new Dictionary<string,string>{
        {"machine","M3,4 H27 V10 H3 Z M6,10 V26 H28 M4,28 H29 M12,13 H20 M16,10 V13 M20,13 L26,15 M12,18 H21 L19,23 H14 Z M21,18 H24 Q26,21 21,21 M7,7 H10 M22,7 H24"},
        {"levels","M3,26 H29 M6,23 V16 H10 V23 M14,23 V9 H18 V23 M22,23 V4 H26 V23"},
        {"menu","M5,7 L12,4 H27 V25 L20,28 H5 Z M5,8 H20 V28 M21,8 L26,5 M8,14 H16 M8,19 H14"},
        {"receipt","M7,4 L10,6 L13,4 L16,6 L19,4 L22,6 L25,4 V28 L22,26 L19,28 L16,26 L13,28 L10,26 L7,28 Z M11,12 H21 M11,17 H18 M18,22 H21"},
        {"chat","M4,5 H27 V20 H15 L8,26 V20 H4 Z M9,11 H22 M9,15 H17"},
        {"controls","M4,9 H12 M17,9 H28 M12,5 H17 V13 H12 Z M4,22 H19 M24,22 H28 M19,18 H24 V26 H19 Z"},
        {"cup","M4,10 H23 V15 Q22,24 14,24 Q5,24 4,15 Z M23,11 H26 Q31,17 23,18 M3,28 H26 M10,6 L12,3 M16,6 L18,3"},
        {"beans","M5,23 Q0,16 11,9 Q18,6 20,11 Q24,18 14,24 Q8,28 5,23 Z M6,23 Q15,22 17,11 M20,5 Q27,2 28,11 Q29,18 24,23"}
    };
    static FrameworkElement Symbol(string name,string color,double size){
        var panel=new Canvas{Width=32,Height=32};
        panel.Children.Add(new Path{Data=Geometry.Parse(engravings[name]),Stroke=ColorOf(color),StrokeThickness=1.85,
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Square,StrokeEndLineCap=PenLineCap.Square});
        return new Viewbox{Child=panel,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
    }
    static TextBlock Display(string value,double size,string color){
        return Text(value,size,color,true);
    }
}
}
