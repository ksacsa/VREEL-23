using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Collections.Generic;
using Microsoft.Win32;
using Vreel.Core;

class Inset:System.Windows.Data.IValueConverter{
 public object Convert(object v,Type t,object p,System.Globalization.CultureInfo c)=>Math.Max(0,(double)v-38);
 public object ConvertBack(object v,Type t,object p,System.Globalization.CultureInfo c)=>throw new NotSupportedException();
}
public static class Soft {
 const BindingFlags Flags=BindingFlags.Public|BindingFlags.Instance|BindingFlags.NonPublic;
 static T Field<T>(Window w,string n)=>(T)w.GetType().GetField(n,Flags).GetValue(w);
 static AppSettings Config(Window w)=>Field<AppSettings>(w,"settings");
 static void Call(Window w,string n,params object[] args)=>w.GetType().GetMethod(n,Flags).Invoke(w,args);
 static Color Mix(Color a,Color b,double t,byte alpha=255)=>Color.FromArgb(alpha,(byte)Math.Round(a.R+(b.R-a.R)*t),(byte)Math.Round(a.G+(b.G-a.G)*t),(byte)Math.Round(a.B+(b.B-a.B)*t));
 static bool acrylic;
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int val,int len);
 public static void Glass(Window w){
  var s=Config(w);acrylic=false;
  try{
   var h=new WindowInteropHelper(w).Handle;
   if(h!=IntPtr.Zero&&Environment.OSVersion.Version.Build>=22000){
    int corner=2;
    DwmSetWindowAttribute(h,33,ref corner,4);
    if(Environment.OSVersion.Version.Build>=22621){
     bool enabled=s.GlassEnabled&&!SystemParameters.HighContrast&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","EnableTransparency",1))!=0;
     int kind=enabled?3:1;
     var chrome=WindowChrome.GetWindowChrome(w);
     if(DwmSetWindowAttribute(h,38,ref kind,4)>=0&&chrome!=null){
      var copy=(WindowChrome)chrome.Clone();copy.GlassFrameThickness=new Thickness(enabled?-1:0);
      WindowChrome.SetWindowChrome(w,copy);acrylic=enabled;
     }
    }
   }
  }catch(Exception e){Field<LibraryStore>(w,"store").Log(e.ToString());}
  Call(w,"ApplyAppearance");
 }
 public static void Paint(Window w){
  if(SystemParameters.HighContrast){
   Application.Current.Resources["TileBrush"]=SystemColors.WindowBrush;
   Application.Current.Resources["RimBrush"]=SystemColors.WindowTextBrush;
   return;
  }
  var s=Config(w);var r=Application.Current.Resources;
  Color C(string key)=>((SolidColorBrush)r[key+"Brush"]).Color;
  void Set(string key,Brush b){b.Freeze();r[key+"Brush"]=b;}
  var light=s.Theme=="Aurora Light";
  var accent=C("Accent");var bg=C("Background");var surface=C("Surface");
  if(s.Theme=="Aurora Blue"){bg=Color.FromRgb(14,20,33);surface=Color.FromRgb(33,43,61);accent=Color.FromRgb(143,202,255);}
  var edge=light?Colors.Black:Colors.White;
  byte alpha=acrylic?(byte)Math.Clamp(s.GlassOpacity*255/100,140,255):(byte)255;
  bool tint=s.GlassEnabled&&!acrylic;
  bg=Mix(bg,accent,tint?.018+(100-s.GlassOpacity)*.0009:0);
  Set("Background",new SolidColorBrush(Mix(bg,bg,0,alpha)));
  Set("Accent",new SolidColorBrush(accent));
  Set("Surface",new SolidColorBrush(Mix(surface,accent,.022,acrylic?(byte)205:(byte)255)));
  Set("Raised",new SolidColorBrush(Mix(surface,edge,.055)));
  Set("Border",new SolidColorBrush(Mix(surface,edge,.125)));
  Set("Primary",new SolidColorBrush(Mix(surface,accent,light?.24:.27)));
  double strength=s.Gradient?Math.Clamp(s.GradientStrength/25d,0,1)*.19:0;
  byte layer=acrylic?(byte)68:(byte)255;
  LinearGradientBrush Fade(Color c1,Color c2,Color c3)=>new(new GradientStopCollection{new(c1,0),new(c2,.54),new(c3,1)},new Point(.03,0),new Point(.94,1));
  Set("Tile",Fade(Mix(surface,accent,s.GlassEnabled?.095:.03,acrylic?(byte)188:(byte)255),Mix(surface,accent,.024,acrylic?(byte)203:(byte)255),Mix(surface,bg,.09,acrylic?(byte)212:(byte)255)));
  Set("Rim",Fade(Mix(surface,edge,.24,184),Mix(surface,edge,.09,134),Mix(surface,accent,.17,160)));
  Set("Page",Fade(Mix(bg,accent,strength,layer),Mix(bg,surface,strength*1.1,layer),Mix(bg,accent,strength*.34,layer)));
  Set("Cover",Fade(Mix(surface,accent,.29),Mix(surface,accent,.13),Mix(surface,bg,.32)));
 }
 public static void Hover(Window w,Border card){
  var s=Config(w);bool animate=!s.ReduceMotion&&SystemParameters.ClientAreaAnimation;
  card.RenderTransformOrigin=new Point(0,0);
  if(card.RenderTransform is not ScaleTransform z||z.IsFrozen)card.RenderTransform=z=new ScaleTransform();
  foreach(var dp in new[]{ScaleTransform.ScaleXProperty,ScaleTransform.ScaleYProperty}){
   z.BeginAnimation(dp,animate?new DoubleAnimation(card.IsMouseOver?1.009:1,TimeSpan.FromMilliseconds(165)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}}:null);
  }
 }
 static IEnumerable<DependencyObject> Tree(DependencyObject d){
  foreach(var c in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>()){
   yield return c;foreach(var o in Tree(c))yield return o;
  }
 }
 static TextBox finder;
 static Action refresh;
 static void Run(Window w,LaunchEntry entry){
  if(!Config(w).Entries.Contains(entry))return;
  var t=w.GetType().Assembly.GetType("Vreel.App.Card");
  Call(w,"Launch",Activator.CreateInstance(t,entry),true);
 }
 static void Dashboard(Window w){
  var date=Field<TextBlock>(w,"overviewDate");
  var root=(StackPanel)date.Parent;
  var grid=root.Children.OfType<Grid>().First();
  grid.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);
  grid.ColumnDefinitions[1].Width=new GridLength(1,GridUnitType.Star);
  var tiles=grid.Children.OfType<Border>().Concat(root.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().First().Children.OfType<Border>()).ToArray();
  string[] shapes={"M3,4 H9 V20 H3 Z M12,4 L17,3 L21,19 L16,20 Z","M10,10 m-7,0 a7,7 0 1 1 14,0 a7,7 0 1 1 -14,0 M15,15 L21,21","M7,2 H17 Q19,2 19,4 V20 Q19,22 17,22 H7 Q5,22 5,20 V4 Q5,2 7,2 Z M11,19 H13","M2,4 H22 V17 H2 Z M12,17 V21 M7,21 H17","M3,6 H9 M13,6 H21 M3,18 H13 M17,18 H21 M9,3 V9 H13 V3 Z M13,15 V21 H17 V15 Z"};
  for(int i=0;i<tiles.Length;i++){
   var tile=tiles[i];var group=(StackPanel)tile.Child;
   tile.SetResourceReference(Border.BorderBrushProperty,"RimBrush");
   tile.SetResourceReference(Border.BackgroundProperty,"TileBrush");tile.BorderThickness=new Thickness(1);
   tile.CornerRadius=new CornerRadius(18);tile.Padding=new Thickness(19);
   var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(shapes[i]),StrokeThickness=1.6,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Width=25,Height=25,Margin=new Thickness(0,0,9,0)};
   icon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"AccentBrush");
   var title=(TextBlock)group.Children[1];title.VerticalAlignment=VerticalAlignment.Center;title.Margin=new Thickness(0);
   group.Children.RemoveAt(0);group.Children.RemoveAt(0);
   var header=new DockPanel{Margin=new Thickness(0,0,0,13)};
   header.Children.Add(icon);header.Children.Add(title);group.Children.Insert(0,header);
  }
  var panel=(StackPanel)tiles[1].Child;
  var music=panel.Children[1];var head=(DockPanel)panel.Children[0];
  var text=(TextBlock)head.Children[1];
  var swap=new Button{Content="Плеер",Padding=new Thickness(11,3,11,3),MinHeight=28,FontSize=12};
  DockPanel.SetDock(swap,Dock.Right);head.Children.Insert(1,swap);
  var search=new StackPanel();
  panel.Children.Add(search);
  finder=new TextBox{MinHeight=39,Padding=new Thickness(11,6,11,6),VerticalContentAlignment=VerticalAlignment.Center,ToolTip="Название или путь   ·   Esc очистить"};
  var results=new StackPanel();
  var hint=new TextBlock{FontSize=12,Margin=new Thickness(1,12,0,9)};
  hint.SetResourceReference(TextBlock.ForegroundProperty,"MutedBrush");
  search.Children.Add(finder);search.Children.Add(hint);search.Children.Add(results);
  refresh=()=>{
   results.Children.Clear();
   var query=finder.Text.Trim();
   var found=Config(w).Entries.Where(e=>query.Length>0?(e.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase)||e.Target.Contains(query,StringComparison.OrdinalIgnoreCase)):e.LastLaunch.HasValue).OrderByDescending(e=>e.LastLaunch).Take(4).ToList();
   hint.Text=query.Length==0?"Недавние":found.Count==0?"Ничего не найдено":"Результаты";
   if(query.Length==0&&found.Count==0){
    hint.Text="Ищи по названию или пути во всех разделах";
    var shortcuts=new WrapPanel();
    foreach(var pair in new[]{("Игры","Games"),("Сайты","Sites"),("Разное","Other")}){
     var b=new Button{Content=pair.Item1,Margin=new Thickness(0,3,6,3)};
     b.Click+=(_,_)=>Go(w,pair.Item2);shortcuts.Children.Add(b);
    }
    results.Children.Add(shortcuts);
   }
   foreach(var e in found){
    var b=new Button{Content=new TextBlock{Text=e.Name,TextTrimming=TextTrimming.CharacterEllipsis},ToolTip=e.Target,Margin=new Thickness(0,0,0,5),Padding=new Thickness(10,6,10,6)};
    b.Click+=(_,_)=>Run(w,e);results.Children.Add(b);
   }
  };
  finder.TextChanged+=(_,_)=>refresh();
  finder.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){finder.Clear();e.Handled=true;}};
  void Mode(bool find){
   music.Visibility=find?Visibility.Collapsed:Visibility.Visible;
   search.Visibility=find?Visibility.Visible:Visibility.Collapsed;
   text.Text=find?"Поиск по библиотеке":"Сейчас играет";swap.Content=find?"Плеер":"Поиск";
   if(find)refresh();
  }
  Mode(true);swap.Click+=(_,_)=>Mode(!search.IsVisible);
  w.PreviewKeyDown+=(_,e)=>{
   if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.K){
    Go(w,Field<int>(w,"overviewIndex").ToString());Mode(true);
    w.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,new Action(()=>{finder.Focus();finder.SelectAll();}));e.Handled=true;
   }
  };
  var status=Field<TextBlock>(w,"Status");
  if(status.Text=="VREEL готов")status.Text="Ctrl + K   Поиск везде       Ctrl + F   Фильтр библиотеки       Ctrl + ,   Настройки";
 }
 static void Go(Window w,string tag){
  var b=Field<StackPanel>(w,"NavRail").Children.OfType<Button>().FirstOrDefault(b=>b.Tag as string==tag);
  b?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
 }
 public static void Attach(Window w){
  var q=Field<TextBox>(w,"LibraryQuery");
  var store=Field<LibraryStore>(w,"store");
  if(!System.IO.File.Exists(store.SettingsPath)&&!store.ReadOnly)Config(w).ClockStart=false;
  var sections=Field<Dictionary<string,StackPanel>>(w,"settingSections");
  var look=sections["Оформление"];
  var g=Tree(sections["Островок"]).OfType<CheckBox>().FirstOrDefault(c=>c.Content is string title&&title.StartsWith("Aero Glass"));
  if(g?.Parent is Panel host){
   int i=host.Children.IndexOf(g);
   if(i+2<host.Children.Count&&host.Children[i+2] is ComboBox){
    var row=new WrapPanel{Margin=new Thickness(0,8,0,16)};
    for(int k=0;k<3;k++){
     var child=(FrameworkElement)host.Children[i];host.Children.RemoveAt(i);
     child.Margin=new Thickness(0,4,16,4);child.VerticalAlignment=VerticalAlignment.Center;
     row.Children.Add(child);
    }
    look.Children.Insert(Math.Min(2,look.Children.Count),row);
   }
  }
  var head=look.Children.OfType<TextBlock>().FirstOrDefault();if(head!=null)head.Text="Внешний вид";
  if(look.Children[1] is TextBlock desc)desc.Text="Для системного размытия нужна Windows 11 22H2 или новее с включённой прозрачностью.";
  var rail=Field<StackPanel>(w,"NavRail");
  foreach(var b in rail.Children.OfType<Button>()){
   b.Padding=new Thickness(13,7,13,7);b.MinHeight=36;
   if(b.Tag as string=="Recent")b.Content="Недавние";
   if(b.Tag as string=="focus")b.Content="Фокус";
   if(b.Tag as string=="5")b.ToolTip="Настройки   Ctrl + ,";
  }
  var slider=Field<Slider>(w,"GradientSlider");slider.IsSnapToTickEnabled=true;slider.TickFrequency=1;
  slider.AutoToolTipPlacement=System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft;
  var toggle=Field<CheckBox>(w,"GradientCheck");
  if(toggle.Parent==look&&slider.Parent==look){
   var row=new WrapPanel{Margin=new Thickness(0,0,0,12)};
   var label=look.Children[look.Children.IndexOf(slider)-1] as TextBlock;
   if(label!=null){
    foreach(FrameworkElement child in new FrameworkElement[]{toggle,label,slider}){
     look.Children.Remove(child);child.Margin=new Thickness(0,4,22,4);child.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(child);
    }
    slider.Width=260;look.Children.Insert(Math.Min(3,look.Children.Count),row);
   }
  }
  void Sync()=>slider.IsEnabled=toggle.IsChecked==true;
  toggle.Checked+=(_,_)=>Sync();toggle.Unchecked+=(_,_)=>Sync();Sync();
  w.PreviewKeyDown+=(_,e)=>{
   if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.OemComma){Go(w,"5");e.Handled=true;}
   if(e.Key==Key.Escape&&q.IsKeyboardFocusWithin&&q.Text.Length>0){q.Clear();e.Handled=true;}
   if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.F&&Field<TabControl>(w,"Pages").SelectedIndex!=0&&Keyboard.FocusedElement is not TextBox){
    Go(w,"Games");w.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,new Action(()=>{q.Focus();q.SelectAll();}));e.Handled=true;
   }
  };
  Dashboard(w); w.Loaded+=(_,_)=>{Home(w);};
 }
 public static void Home(Window w){
  refresh?.Invoke();var list=Field<StackPanel>(w,"overviewFavorites");if(list==null)return;
  var s=Config(w);var items=s.Entries.OrderByDescending(x=>x.Favorite).ThenByDescending(x=>x.LastLaunch).Take(4).ToList();
  list.Children.Clear();
  Field<TextBlock>(w,"overviewCount").Text=$"Всего  {s.Entries.Count}     /     В избранном  {s.Entries.Count(e=>e.Favorite)}";
  if(items.Count==0)return;
  var label=new TextBlock{Text="БЫСТРЫЙ ЗАПУСК",FontSize=11,Margin=new Thickness(0,3,0,9)};
  label.SetResourceReference(TextBlock.ForegroundProperty,"MutedBrush");list.Children.Add(label);
  foreach(var entry in items){
   var line=new DockPanel();line.SetBinding(FrameworkElement.WidthProperty,new System.Windows.Data.Binding("ActualWidth"){Source=list,Converter=new Inset()});
   var cat=new TextBlock{Text=entry.Category=="Games"?"Игра":entry.Category=="Sites"?"Сайт":"Разное",FontSize=12,VerticalAlignment=VerticalAlignment.Center};
   cat.SetResourceReference(TextBlock.ForegroundProperty,"MutedBrush");DockPanel.SetDock(cat,Dock.Right);line.Children.Add(cat);
   line.Children.Add(new TextBlock{Text=(entry.Favorite?"★  ":"")+entry.Name,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(0,0,10,0)});
   var b=new Button{Content=line,HorizontalContentAlignment=HorizontalAlignment.Stretch,ToolTip=entry.Target,Padding=new Thickness(12,6,12,6),Margin=new Thickness(0,0,0,5)};
   b.Click+=(_,_)=>{Run(w,entry);};
   list.Children.Add(b);
  }
 }
}
