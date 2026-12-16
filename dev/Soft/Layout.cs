using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shell;
using Vreel.Core;

public static partial class Soft {
 const string ns=" xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' ";
 static ControlTemplate template;
 static TabControl pages;
 static StackPanel launchList,results;
 static Border panel;
 static TextBox find;
 static TextBlock total;
 static Image art;
 static readonly Dictionary<string,Button> links=new();
 static readonly string[] paths={
 "M3 3H10V10H3Z M14 3H21V10H14Z M3 14H10V21H3Z M14 14H21V21H14Z",
 "M7 6H17Q21 6 22 17Q22 22 17 18L15 16H9L7 18Q2 22 2 17Q3 6 7 6Z M6 11H10 M8 9V13 M15 12H15.2 M18 10H18.2",
 "M3 19V5H10L12 8H21V19Z M3 10H21",
 "M12 2 A10 10 0 1 1 11.99 2 M2 12H22 M12 2Q3 12 12 22Q21 12 12 2",
 "M3 10A9 9 0 1 1 4 17 M3 5V10H8 M12 7V12L16 14",
 "M9 17V5L21 3V15 M9 17A3.5 3 0 1 1 8.99 17 M21 15A3.5 3 0 1 1 20.99 15 M9 9L21 7",
 "M12 4A8.5 8.5 0 1 1 11.99 4 M10 1H14 M12 9V13L15 15 M19 6L21 4",
 "M3 8H21V20H3Z M8 8V5H16V8 M3 12H21 M11 12V14H13V12",
 "M5 5H20 M5 12H20 M5 19H20 M9 3V7 M16 10V14 M11 17V21",
 "M8 2H16Q18 2 18 4V20Q18 22 16 22H8Q6 22 6 20V4Q6 2 8 2 M11 19H13",
 "M10 3A7 7 0 1 1 9.99 3 M15 15L21 21",
 "M5 12H19 M13 6L19 12L13 18",
 "M3 5H21V17H3Z M12 17V21 M8 21H16",
 "M4 6H20 M9 6V3H15V6 M6 6L7 21H17L18 6 M10 10V17 M14 10V17",
 "M3 17L15 5L19 9L7 21Z M11 9L15 13 M5 4V8 M3 6H7 M19 15V21 M16 18H22",
 "M3 12A9 9 0 1 1 3 12.01 M12 6V12L16 14","M5 12H19","M5 5H19V19H5Z","M6 6L18 18 M6 18L18 6",
 "M9 6L15 12L9 18","M5 10V5H10 M14 5H19V10 M5 14V19H10 M14 19H19V14"
 };
 static SolidColorBrush Hex(string s)=>new((Color)ColorConverter.ConvertFromString("#"+s));
 static TextBlock Txt(string s,double size=14,bool bold=false,string key="TextBrush"){
  var t=new TextBlock{Text=s,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap};
  t.SetResourceReference(TextBlock.ForegroundProperty,key);return t;
 }
 static FrameworkElement Icon(int n,int size=20,string brush="AccentBrush"){
  var p=new System.Windows.Shapes.Path{Data=Geometry.Parse(paths[n]),StrokeThickness=1.75,StrokeLineJoin=PenLineJoin.Round,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round};
  p.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,brush);
  var c=new Canvas{Width=24,Height=24};c.Children.Add(p);
  return new Viewbox{Child=c,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
 }
 static Grid GridOf(params double[] sizes){
  var grid=new Grid();
  foreach(double n in sizes)grid.ColumnDefinitions.Add(new ColumnDefinition{Width=n<0?new GridLength(-n,GridUnitType.Star):n==0?GridLength.Auto:new GridLength(n)});
  return grid;
 }
 static void Put(Grid grid,UIElement item,int col=0,int row=0){Grid.SetColumn(item,col);Grid.SetRow(item,row);grid.Children.Add(item);}
 static Border CardBox(UIElement ui,int pad=18,int radius=18){
  var b=new Border{Child=ui,CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad),BorderThickness=new Thickness(1)};
  b.SetResourceReference(Border.BackgroundProperty,"TileBrush");b.SetResourceReference(Border.BorderBrushProperty,"RimBrush");return b;
 }
 static Button Tap(object content,Action click,string brush=null){
  var b=new Button{Content=content,Template=template,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0),Padding=new Thickness(0),MinWidth=0,MinHeight=0,BorderThickness=new Thickness(0),Background=Brushes.Transparent};
  if(brush!=null)b.SetResourceReference(Control.BackgroundProperty,brush);
  b.FocusVisualStyle=null;b.Click+=(_,_)=>click();return b;
 }
 static void Clip(FrameworkElement e,int r){
  void Resize(){e.Clip=new RectangleGeometry(new Rect(0,0,e.ActualWidth,e.ActualHeight),r,r);}
  e.SizeChanged+=(_,_)=>Resize();Resize();
 }
 static void Detach(FrameworkElement e){
  switch(e.Parent){case Panel p:p.Children.Remove(e);break;case Decorator d:d.Child=null;break;case ContentControl c:c.Content=null;break;}
 }
 static void Shell(Window w){
  template=(ControlTemplate)XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='Button'>
   <Grid><Border Background='{TemplateBinding Background}' CornerRadius='11'/>
   <Border x:Name='glow' CornerRadius='11' Background='Transparent'/>
   <ContentPresenter Margin='{TemplateBinding Padding}' VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/>
   </Grid><ControlTemplate.Triggers>
   <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='glow' Property='Background' Value='#18BFCBFF'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='glow' Property='Background' Value='#35BFCBFF'/></Trigger>
   <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='glow' Property='BorderBrush' Value='{DynamicResource AccentBrush}'/><Setter TargetName='glow' Property='BorderThickness' Value='1'/></Trigger>
   </ControlTemplate.Triggers></ControlTemplate>");
  pages=Field<TabControl>(w,"Pages");var caption=Field<StackPanel>(w,"CaptionActions");var status=Field<TextBlock>(w,"Status");
  var home=Field<int>(w,"overviewIndex");var tools=Field<int>(w,"toolsHubIndex");
  var frame=(Border)w.Content;
  Detach(caption);Detach(pages);Detach(status);
  var root=GridOf(194,-1);root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(70)});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  frame.Child=root;frame.SnapsToDevicePixels=true;frame.Padding=new Thickness(0);frame.BorderThickness=new Thickness(0);
  w.Background=Brushes.Transparent;
  frame.SetResourceReference(Border.BackgroundProperty,"PageBrush");
  void Corners(){bool max=w.WindowState==WindowState.Maximized;
   int r=max?0:Environment.OSVersion.Version.Build>=22000?8:16;
   root.Margin=max?new Thickness(8):new Thickness(0);frame.CornerRadius=new CornerRadius(r);frame.Clip=new RectangleGeometry(new Rect(frame.RenderSize),r,r);}
  frame.SizeChanged+=(_,_)=>Corners();w.StateChanged+=(_,_)=>Corners();
  var stripe=new Border{Background=Hex("19000000"),BorderThickness=new Thickness(0,0,1,0),BorderBrush=Hex("15ADB6F2")};Put(root,stripe);Grid.SetRowSpan(stripe,3);
  var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(24,0,0,0),VerticalAlignment=VerticalAlignment.Center};
  var logo=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0 1H9L15 14L21 1H30L18 27H12Z"),Fill=Blend("8C98FF","DD8AF7","FFAB93"),Width=32,Height=28};
  brand.Children.Add(logo);brand.Children.Add(Txt("  VREEL",21,true));Put(root,brand);
  var nav=new StackPanel{Margin=new Thickness(13,2,13,12)};
  var scroll=new ScrollViewer{Content=nav,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};Put(root,scroll,0,1);
  void Label(string s){var t=Txt(s,11,true,"MutedBrush");t.Margin=new Thickness(14,21,0,9);nav.Children.Add(t);}
  void Link(int icon,string title,string key,Action action=null){
   var line=GridOf(42,-1);Put(line,Icon(icon,19,"TextBrush"));Put(line,Txt(title,14),1);
   var b=Tap(line,()=>{if(action==null)Go(w,key);else action();Select(w);});
   b.Height=41;b.Margin=new Thickness(0,2,0,2);b.ToolTip=title;nav.Children.Add(b);links[key]=b;
  }
  Link(0,"Обзор",home.ToString());Label("БИБЛИОТЕКА");
  Link(1,"Игры","Games");Link(2,"Разное","Other");Link(3,"Сайты","Sites");Link(4,"Недавние","Recent");
  Label("ПРОСТРАНСТВО");
  Link(5,"Музыка","8");Link(6,"Фокус","focus");Link(7,"Инструменты","tools",()=>Call(w,"ToolsClick",w,new RoutedEventArgs()));
  Link(9,"Пульт Android","phone",()=>Call(w,"OpenRemote"));Link(8,"Настройки","5");
  var header=GridOf(-1,0);header.Margin=new Thickness(24,0,16,0);Put(root,header,1);
  caption.Margin=new Thickness(10,0,0,0);caption.VerticalAlignment=VerticalAlignment.Center;Put(header,caption,1);
  WindowChrome.SetIsHitTestVisibleInChrome(caption,true);
  int glyph=15;
  foreach(var b in caption.Children.OfType<Button>()){
   b.Content=Icon(glyph++,17,"TextBrush");b.FocusVisualStyle=null;b.Template=template;b.Width=34;b.Height=34;b.MinHeight=0;b.Padding=new Thickness(0);b.Margin=new Thickness(1);b.Background=Brushes.Transparent;
  }
  Field<TextBlock>(w,"profileLabel").MaxWidth=106;
  var statusHost=new Border{Padding=new Thickness(23,5,21,9),Child=status};
  status.Margin=new Thickness(0);status.FontSize=12;status.TextTrimming=TextTrimming.CharacterEllipsis;
  if(status.Text=="VREEL готов")status.Text="";
  Put(root,statusHost,1,2);
  pages.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='TabControl'><ContentPresenter x:Name='PART_SelectedContentHost' ContentSource='SelectedContent' HorizontalAlignment='Stretch' VerticalAlignment='Stretch'/></ControlTemplate>");
  pages.Background=Brushes.Transparent;pages.BorderThickness=new Thickness(0);pages.Padding=new Thickness(0);pages.MaxWidth=1400;pages.Margin=new Thickness(24,5,20,0);
  Put(root,pages,1,1);
  Search(w,header,root);Overview(w,home);Tools(tools);Library(w);
  pages.SelectionChanged+=(_,e)=>{if(e.Source==pages){panel.Visibility=Visibility.Collapsed;Select(w);}};
  void Width(){
   bool tight=w.ActualWidth<970;
   bool low=w.ActualHeight<690;
   foreach(var link in links.Values)link.Height=low?34:41;
   foreach(var label in nav.Children.OfType<TextBlock>())label.Margin=new Thickness(14,low?10:21,0,low?4:9);
   root.ColumnDefinitions[0].Width=new GridLength(tight?188:194);
   Field<TextBlock>(w,"profileLabel").MaxWidth=tight?58:106;
   pages.Margin=new Thickness(tight?14:24,5,tight?10:20,0);
   var gap=Math.Max(0,(root.ActualWidth-root.ColumnDefinitions[0].Width.Value-1444)/2);
   header.Margin=new Thickness(tight?14:24+gap,0,14,0);
   panel.Visibility=Visibility.Collapsed;
  }
  root.SizeChanged+=(_,_)=>Width();w.Loaded+=(_,_)=>{Width();Select(w);Home(w);};
 }
 static void Select(Window w){
  var n=pages.SelectedIndex;
  string k=n==0?Field<string>(w,"category"):n.ToString();
  if(!links.ContainsKey(k))k="tools";
  foreach(var item in links){
   if(item.Key==k)item.Value.SetResourceReference(Control.BackgroundProperty,"PrimaryBrush");
   else item.Value.Background=Brushes.Transparent;
   item.Value.Opacity=item.Key==k?1:.84;
  }
 }
 static void Search(Window w,Grid head,Grid root){
  var bar=GridOf(37,-1,62);bar.MaxWidth=520;bar.HorizontalAlignment=HorizontalAlignment.Stretch;
  find=new TextBox{Height=38,MinWidth=0,Padding=new Thickness(0),Margin=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,BorderThickness=new Thickness(0),Background=Brushes.Transparent};
  find.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate "+ns+" TargetType='TextBox'><Border Background='Transparent'><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/></Border></ControlTemplate>");
  var ghost=Txt("Поиск во всех разделах",14,false,"MutedBrush");ghost.IsHitTestVisible=false;
  Put(bar,Icon(10,18,"MutedBrush"));Put(bar,ghost,1);Put(bar,find,1);
  var hint=Txt("Ctrl + K",12,false,"MutedBrush");hint.HorizontalAlignment=HorizontalAlignment.Center;Put(bar,hint,2);
  var wrap=CardBox(bar,0,13);wrap.Height=40;wrap.MaxWidth=520;
  wrap.HorizontalAlignment=HorizontalAlignment.Left;
  void Fit(){wrap.Width=Math.Min(520,Math.Max(100,head.ActualWidth-head.ColumnDefinitions[1].ActualWidth-12));}
  head.SizeChanged+=(_,_)=>Fit();head.Loaded+=(_,_)=>Fit();Put(head,wrap);WindowChrome.SetIsHitTestVisibleInChrome(wrap,true);
  results=new StackPanel();panel=CardBox(results,10);panel.MaxWidth=520;panel.VerticalAlignment=VerticalAlignment.Top;panel.Visibility=Visibility.Collapsed;
  panel.SetResourceReference(Border.BackgroundProperty,"RaisedBrush");Put(root,panel,1,1);Panel.SetZIndex(panel,20);
  void Place(){
   if(wrap.ActualWidth<=1)return;
   var pos=wrap.TranslatePoint(new Point(),root);
   panel.Width=wrap.ActualWidth;panel.Margin=new Thickness(Math.Max(0,pos.X-root.ColumnDefinitions[0].ActualWidth),0,0,0);
   panel.HorizontalAlignment=HorizontalAlignment.Left;
  }
  wrap.SizeChanged+=(_,_)=>Place();
  void Show(){
   var query=find.Text.Trim();ghost.Visibility=find.Text==""?Visibility.Visible:Visibility.Collapsed;
   results.Children.Clear();Place();
   var matches=Config(w).Entries.Where(e=>query==""||e.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase)||e.Target.Contains(query,StringComparison.OrdinalIgnoreCase)).OrderByDescending(e=>e.Favorite).ThenByDescending(e=>e.LastLaunch).Take(6).ToArray();
   if(matches.Length==0)results.Children.Add(Txt("Ничего не найдено",14));
   foreach(var e in matches)results.Children.Add(Row(w,e,()=>{panel.Visibility=Visibility.Collapsed;Keyboard.ClearFocus();}));
   panel.Visibility=Visibility.Visible;
  }
  find.GotKeyboardFocus+=(_,_)=>Show();find.TextChanged+=(_,_)=>Show();
  find.PreviewMouseDown+=(_,_)=>{if(panel.Visibility!=Visibility.Visible)Show();};
  w.PreviewMouseDown+=(_,_)=>{if(!wrap.IsMouseOver&&!panel.IsMouseOver)panel.Visibility=Visibility.Collapsed;};
  w.Deactivated+=(_,_)=>panel.Visibility=Visibility.Collapsed;
  w.PreviewKeyDown+=(_,e)=>{
   if(e.Key==Key.K&&Keyboard.Modifiers==ModifierKeys.Control){find.Focus();find.SelectAll();Show();e.Handled=true;}
   if(e.Key==Key.Escape&&panel.IsVisible){find.Clear();panel.Visibility=Visibility.Collapsed;Keyboard.ClearFocus();e.Handled=true;}
   if(e.Key==Key.Enter&&find.IsKeyboardFocused&&panel.IsVisible&&results.Children.Count==1&&results.Children[0] is Button match){
    match.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,match));e.Handled=true;
   }
   if(e.Key==Key.Down&&find.IsKeyboardFocused&&panel.IsVisible&&results.Children[0] is Button first){first.Focus();e.Handled=true;}
  };
 }
 static LinearGradientBrush Blend(string a,string b,string c)=>new(new GradientStopCollection{new(Hex(a).Color,0),new(Hex(b).Color,.51),new(Hex(c).Color,1)},new Point(0,.15),new Point(1,.85));
 static void Tint(AppSettings s){
  if(art!=null)art.Opacity=SystemParameters.HighContrast?0:s.Gradient?.78+.22*Math.Clamp(s.GradientStrength/22d,0,1):.16;
 }
 static Grid Banner(Window w){
  var hero=new Grid{Height=168,Background=Blend("292E65","6B4EBA","ED8DBB"),Margin=new Thickness(0,0,0,20)};Clip(hero,20);
  var paint=new DrawingGroup();
  using(var dc=paint.Open()){
   dc.PushClip(new RectangleGeometry(new Rect(0,0,1000,190)));
   dc.DrawRectangle(Blend("282957","574693","C881E1"),null,new Rect(0,0,1000,190));
   void Ribbon(string path,string a,string b,string c){
    dc.DrawGeometry(Blend(a,b,c),null,Geometry.Parse(path));
   }
   Ribbon("M295 225C520 205 543 -142 884 4S992 35 1040 12V224Z","4333A6","849BFF","FF9ECA");
   Ribbon("M274 194C510 148 556 -71 764 13S850 194 1080 38V226Z","33286D","6E4ED9","FC6CDD");
   Ribbon("M392 220C675 190 651 8 843 -20S961 78 1020 15V222Z","7263FD","FA80D2","FFCE88");
   Ribbon("M454 212C617 150 656 103 797 97S942 -10 1020 -25V208Z","3E389F","A742BD","FF9077");
   Ribbon("M398 227C592 196 620 119 807 128S958 111 1030 19V218Z","32337C","6950C3","FF93D5");
   for(int i=0;i<38;i++){
    var geo=new StreamGeometry();using(var ctx=geo.Open()){
     ctx.BeginFigure(new Point(315,201+i*1.35),false,false);
     ctx.BezierTo(new Point(570,156+i),new Point(611,10-i*3.1),new Point(790,61+i*2.7),true,true);
     ctx.BezierTo(new Point(912,97+i*1.2),new Point(944,113-i*3),new Point(1040,-34+i*2),true,true);
    }
    dc.DrawGeometry(null,new Pen(Hex("42FFE7FF"),.85),geo);
   }
   var shade=new LinearGradientBrush(Hex("9120264F").Color,Colors.Transparent,0){EndPoint=new Point(.55,0)};
   dc.DrawRectangle(shade,null,new Rect(0,0,1000,190));dc.Pop();
  }
  paint.Freeze();
  hero.Background=Hex("252C50");art=new Image{Source=new DrawingImage(paint),Stretch=Stretch.Fill,IsHitTestVisible=false};
  hero.Children.Add(art);Tint(Config(w));
  var time=Field<TextBlock>(w,"overviewTime");Detach(time);time.FontSize=49;time.FontWeight=FontWeights.SemiBold;time.Foreground=Brushes.White;time.Margin=new Thickness(0);
  var date=Txt("",15);date.Foreground=Hex("EAE8FF");
  void Date(){var s=DateTime.Now.ToString("dddd, d MMMM",CultureInfo.GetCultureInfo("ru-RU"));date.Text=char.ToUpper(s[0])+s.Substring(1);}
  Date();
  System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock)).AddValueChanged(time,(_,_)=>Date());
  var copy=new StackPanel{Margin=new Thickness(28,0,0,0),VerticalAlignment=VerticalAlignment.Center};
  copy.Children.Add(time);copy.Children.Add(date);
  total=Txt("",13);total.Foreground=Hex("DAD8FF");total.Margin=new Thickness(0,15,0,0);copy.Children.Add(total);hero.Children.Add(copy);return hero;
 }
 static void Overview(Window w,int idx){
  var scroll=(ScrollViewer)((TabItem)pages.Items[idx]).Content;
  var root=(StackPanel)scroll.Content;var focus=(Border)root.Children[root.Children.Count-1];
  root.Children.Clear();root.Margin=new Thickness(0,0,4,0);var banner=Banner(w);root.Children.Add(banner);
  void Adjust(){banner.Height=Math.Clamp(w.ActualHeight*.24,120,240);
   if(w.ActualHeight<690)banner.Height=126;
   banner.Margin=new Thickness(0,0,0,w.ActualHeight<690?12:20);}
  w.SizeChanged+=(_,_)=>Adjust();Adjust();
  var main=GridOf(-1.45,16,-1);root.Children.Add(main);
  var left=new StackPanel();var h=GridOf(-1,0);Put(h,Txt("Быстрый запуск",19,true));
  var all=Tap(Txt("Все игры",13,true,"AccentBrush"),()=>Go(w,"Games"));all.Padding=new Thickness(8,5,8,5);Put(h,all,1);h.Margin=new Thickness(0,0,0,10);left.Children.Add(h);
  launchList=new StackPanel();left.Children.Add(launchList);
  var library=CardBox(left,17);Put(main,library);
  var right=new StackPanel();Put(main,right,2);
  var old=(StackPanel)focus.Child;var row=(WrapPanel)old.Children[2];
  var timer=Field<TextBlock>(w,"focusLabel");var start=Field<Button>(w,"focusToggle");
  var duration=row.Children.OfType<ComboBox>().First();var reset=row.Children.OfType<Button>().Last();
  row.Children.Clear();var fc=new StackPanel();
  var top=GridOf(30,-1,0);Put(top,Icon(6));Put(top,Txt("Фокус",17,true),1);
  duration.MinWidth=64;duration.Width=72;duration.Margin=new Thickness(0);duration.Height=34;Put(top,duration,2);fc.Children.Add(top);
  timer.Width=double.NaN;timer.HorizontalAlignment=HorizontalAlignment.Center;timer.FontSize=40;timer.FontWeight=FontWeights.SemiBold;timer.Margin=new Thickness(0,10,0,15);fc.Children.Add(timer);
  var actions=GridOf(-1,8,-.65);
  foreach(var b in new[]{start,reset}){
   b.MinWidth=0;b.FocusVisualStyle=null;b.Template=template;b.Height=37;b.Margin=new Thickness(0);b.Padding=new Thickness(9,0,9,0);b.HorizontalContentAlignment=HorizontalAlignment.Center;
  }
  start.Background=Blend("6054BF","735DD1","915DC5");start.Foreground=Brushes.White;
  reset.SetResourceReference(Control.BackgroundProperty,"RaisedBrush");Put(actions,start);Put(actions,reset,2);fc.Children.Add(actions);
  right.Children.Add(CardBox(fc,17));
  var quick=new StackPanel();
  foreach(var (i,s,fn) in new (int,string,Action)[]{(5,"Музыка",()=>Go(w,"8")),(9,"Подключить телефон",()=>Call(w,"OpenRemote")),(8,"Оформление",()=>{Go(w,"5");Call(w,"SelectSettingsSection","Оформление");})}){
   var line=GridOf(35,-1,26);Put(line,Icon(i,18));Put(line,Txt(s,14),1);Put(line,Icon(19,15,"MutedBrush"),2);
   var action=Tap(line,fn);action.Height=43;quick.Children.Add(action);
  }
  var shortcuts=CardBox(quick,10);shortcuts.Margin=new Thickness(0,14,0,0);right.Children.Add(shortcuts);
  void Arrange(){
   bool stack=scroll.ActualWidth<660;
   if(stack&&main.Children.Contains(right)){main.Children.Remove(right);main.ColumnDefinitions[1].Width=main.ColumnDefinitions[2].Width=new GridLength(0);right.Margin=new Thickness(0,14,0,0);root.Children.Add(right);}
   if(!stack&&root.Children.Contains(right)){root.Children.Remove(right);main.ColumnDefinitions[1].Width=new GridLength(16);main.ColumnDefinitions[2].Width=new GridLength(1,GridUnitType.Star);right.Margin=new Thickness(0);Put(main,right,2);}
  }
  scroll.SizeChanged+=(_,_)=>Arrange();
 }
 static Button Row(Window w,LaunchEntry e,Action before=null){
  var line=GridOf(46,-1,0,27);
  var (i,s,c)=e.Category switch{"Games"=>(1,"Игра","42A88AFF"),"Sites"=>(3,"Сайт","365DC7D9"),_=>(2,"Разное","40F694A0")};
  var icon=new Border{Child=Icon(i,18,"TextBrush"),Background=Hex(c),CornerRadius=new CornerRadius(10),Width=33,Height=33,HorizontalAlignment=HorizontalAlignment.Left};
  if(e.Favorite){
   var star=new System.Windows.Shapes.Path{Data=Geometry.Parse("M6 0L8 4L12 5L9 8L10 12L6 10L2 12L3 8L0 5L4 4Z"),Width=12,Height=12,Fill=Hex("FFDC91"),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,0,8,0)};
   Put(line,icon);Put(line,star);
  }else Put(line,icon);
  Put(line,Txt(e.Name,14,true),1);var kind=Txt(s,12,false,"MutedBrush");kind.Margin=new Thickness(8,0,8,0);Put(line,kind,2);Put(line,Icon(11,17,"AccentBrush"),3);
  var b=Tap(line,()=>{before?.Invoke();Run(w,e);});b.Height=54;b.Padding=new Thickness(7,0,4,0);b.ToolTip=e.Target;
  System.Windows.Automation.AutomationProperties.SetName(b,"Открыть "+e.Name);return b;
 }
 public static void Home(Window w){
  if(launchList==null)return;
  var entries=Config(w).Entries;total.Text=$"В библиотеке   {entries.Count}       /       В избранном   {entries.Count(e=>e.Favorite)}";
  launchList.Children.Clear();int n=0;
  foreach(var e in entries.OrderByDescending(x=>x.Favorite).ThenByDescending(x=>x.LastLaunch).Take(6)){
   if(n++>0)launchList.Children.Add(new Border{Height=1,Background=Hex("18BAC2FF"),Margin=new Thickness(52,0,7,0)});
   launchList.Children.Add(Row(w,e));
  }
  if(n==0){var b=Tap(Txt("Добавить первую карточку",14,true,"AccentBrush"),()=>{Go(w,"Games");Call(w,"AddClick",w,new RoutedEventArgs());});b.Height=55;launchList.Children.Add(b);}
 }
 static void Tools(int idx){
  var scroll=(ScrollViewer)((TabItem)pages.Items[idx]).Content;
  var host=(StackPanel)scroll.Content;var grid=(UniformGrid)host.Children[2];var buttons=grid.Children.OfType<Button>().ToArray();
  host.Children.Clear();host.Margin=new Thickness(0,6,6,0);
  host.Children.Add(Txt("Инструменты",28,true));
  var list=new StackPanel();var box=CardBox(list,12);box.Margin=new Thickness(0,20,0,0);host.Children.Add(box);
  int j=0;
  foreach(var b in buttons){
   var copy=((StackPanel)b.Content).Children.OfType<TextBlock>().Select(t=>t.Text).ToArray();
   if(j>0)list.Children.Add(new Border{Height=1,Background=Hex("18BAC2FF"),Margin=new Thickness(70,0,16,0)});
   var row=GridOf(57,-1,35);
   var icon=new Border{Child=Icon(new[]{2,10,14,13,12}[j++],21),Background=Hex("20888BFF"),CornerRadius=new CornerRadius(14),Width=42,Height=42,HorizontalAlignment=HorizontalAlignment.Left};
   Put(row,icon);var info=new StackPanel();info.Children.Add(Txt(copy[0],16,true));var sub=Txt(copy[1],13,false,"MutedBrush");sub.Margin=new Thickness(0,4,0,0);sub.TextWrapping=TextWrapping.Wrap;info.Children.Add(sub);Put(row,info,1);Put(row,Icon(19,18),2);
   var go=Tap(row,()=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b)));go.Padding=new Thickness(14,15,12,15);list.Children.Add(go);
  }
 }
 static void Library(Window w){
  var lib=Field<Grid>(w,"LibraryPanel");var title=Field<TextBlock>(w,"LibraryTitle");
  title.FontSize=26;title.FontWeight=FontWeights.SemiBold;
  var empty=Field<TextBlock>(w,"EmptyLibrary");
  var pane=(StackPanel)empty.Parent;
  var note=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,34,0,28)};
  var symbol=Icon(15,35);note.Children.Add(symbol);Detach(empty);empty.FontSize=16;empty.TextAlignment=TextAlignment.Center;
  note.Children.Add(empty);note.SetBinding(UIElement.VisibilityProperty,new System.Windows.Data.Binding("Visibility"){Source=empty});pane.Children.Insert(0,note);
  var bar=(Grid)lib.Children[2];var field=(Grid)bar.Children[0];
  var glass=field.Children.OfType<TextBlock>().First();glass.Text="";var search=Icon(10,17,"MutedBrush");search.Margin=new Thickness(10,0,0,0);search.HorizontalAlignment=HorizontalAlignment.Left;search.IsHitTestVisible=false;field.Children.Add(search);
  var local=field.Children.OfType<TextBlock>().Last();
  local.Text="Фильтр раздела   ·   Ctrl + F";
  var add=bar.Children.OfType<Button>().First();add.FocusVisualStyle=null;add.Template=template;add.Padding=new Thickness(17,0,17,0);add.SetResourceReference(Control.BackgroundProperty,"PrimaryBrush");
  var scroll=lib.Children.OfType<ScrollViewer>().First();scroll.Padding=new Thickness(4);
  var groupBar=lib.Children.OfType<WrapPanel>().First();

  var clear=Field<Button>(w,"ClearHistory");
  Detach(title);Detach(groupBar);
  var titleBar=GridOf(-1,0);Put(titleBar,title);Put(titleBar,groupBar,1);Put(lib,titleBar);
  groupBar.Margin=new Thickness(0);clear.Margin=new Thickness(0);
  titleBar.Margin=new Thickness(0,0,6,16);titleBar.MinHeight=40;
  lib.RowDefinitions[1].Height=new GridLength(0);
  clear.FocusVisualStyle=null;clear.Template=template;clear.Padding=new Thickness(15,8,15,8);

  var cards=pane.Children.OfType<ItemsControl>().First();
  cards.ItemContainerGenerator.StatusChanged+=(_,_)=>{
   if(cards.ItemContainerGenerator.Status==GeneratorStatus.ContainersGenerated)
    cards.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>Decorate(cards)));
  };
  cards.Loaded+=(_,_)=>Decorate(cards);
  var tabs=Field<Dictionary<string,Button>>(w,"settingButtons");
  foreach(var b in tabs.Values){b.FocusVisualStyle=null;b.Template=template;b.MinHeight=36;}
 }
 static IEnumerable<T> Visuals<T>(DependencyObject root) where T:DependencyObject{
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){
   var child=VisualTreeHelper.GetChild(root,i);
   if(child is T value)yield return value;
   foreach(var node in Visuals<T>(child))yield return node;
  }
 }
 static void Decorate(ItemsControl cards){
  foreach(var b in Visuals<Button>(cards)){
   if(b.Template==template||b.Tag==null||b.Content is not string s)continue;
   if(s.StartsWith("Запустить")||s.StartsWith("Открыть")){
    b.FocusVisualStyle=null;b.Template=template;b.SetResourceReference(Control.BackgroundProperty,"PrimaryBrush");b.HorizontalContentAlignment=HorizontalAlignment.Center;
    b.Content=s.StartsWith("Запустить")?"Запустить":"Открыть";
   }else if(s=="☆"||s=="★"){
    var star=new System.Windows.Shapes.Path{Data=Geometry.Parse("M10 1L12.9 6.7L19 7.6L14.5 12L15.6 18.5L10 15.4L4.4 18.5L5.5 12L1 7.6L7.1 6.7Z"),StrokeThickness=1.5,StrokeLineJoin=PenLineJoin.Round,Width=20,Height=20};
    star.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"TextBrush");
    var style=new Style(typeof(System.Windows.Shapes.Path));
    var trigger=new DataTrigger{Binding=new System.Windows.Data.Binding("Star"),Value="★"};
    trigger.Setters.Add(new Setter(System.Windows.Shapes.Shape.FillProperty,Hex("FFCC7A")));style.Triggers.Add(trigger);star.Style=style;
    b.Content=star;b.FocusVisualStyle=null;b.Template=template;b.Padding=new Thickness(0);b.HorizontalContentAlignment=HorizontalAlignment.Center;
   }
  }
 }
 public static void Filtered(Window w){
  if(pages==null)return;
  var title=Field<TextBlock>(w,"LibraryTitle");
  title.Text=title.Text.Replace(" / ","   ·   ");
  var recent=Field<string>(w,"category")=="Recent";var empty=Field<TextBlock>(w,"EmptyLibrary");
  bool filtered=Field<TextBox>(w,"LibraryQuery").Text.Length>0||Field<CheckBox>(w,"Favorites").IsChecked==true;
  empty.Text=filtered?"Нет совпадений. Проверь поиск и фильтры.":recent?"Здесь появятся последние запуски":"Пока пусто. Добавь первую карточку.";
  var lib=Field<Grid>(w,"LibraryPanel");
  var add=lib.Children.OfType<Grid>().First(g=>Grid.GetRow(g)==2).Children.OfType<Button>().First();
  add.Visibility=recent?Visibility.Collapsed:Visibility.Visible;
  if(recent&&!Config(w).Entries.Any(e=>e.LastLaunch.HasValue))Field<Button>(w,"ClearHistory").Visibility=Visibility.Collapsed;
  Select(w);
 }
}
