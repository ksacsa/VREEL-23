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

public static partial class Soft {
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
  Tint(Config(w));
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
  if(s.Theme=="Aurora Blue"||s.Theme=="Violet Night"){
   bg=Color.FromRgb(18,22,39);surface=Color.FromRgb(37,43,65);accent=Color.FromRgb(160,161,255);
  }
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

  LinearGradientBrush Fade(Color c1,Color c2,Color c3)=>new(new GradientStopCollection{new(c1,0),new(c2,.54),new(c3,1)},new Point(.03,0),new Point(.94,1));
  Set("Tile",Fade(Mix(surface,accent,s.GlassEnabled?.095:.03,acrylic?(byte)188:(byte)255),Mix(surface,accent,.024,acrylic?(byte)203:(byte)255),Mix(surface,bg,.09,acrylic?(byte)212:(byte)255)));
  Set("Rim",Fade(Mix(surface,edge,.24,184),Mix(surface,edge,.09,134),Mix(surface,accent,.17,160)));
  Set("Page",Fade(Mix(bg,accent,strength*.85,alpha),Mix(bg,surface,strength,alpha),Mix(bg,Color.FromRgb(228,105,182),strength*.48,alpha)));
  Set("Cover",Fade(Mix(surface,accent,.29),Mix(surface,accent,.13),Mix(surface,bg,.32)));
 }
 public static void Hover(Window w,Border card){
  var s=Config(w);bool animate=!s.ReduceMotion&&SystemParameters.ClientAreaAnimation;
  card.RenderTransformOrigin=new Point(.5,.5);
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
 static void Run(Window w,LaunchEntry entry){
  if(!Config(w).Entries.Contains(entry))return;
  var t=w.GetType().Assembly.GetType("Vreel.App.Card");
  Call(w,"Launch",Activator.CreateInstance(t,entry),true);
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
  Shell(w);
 }
}
