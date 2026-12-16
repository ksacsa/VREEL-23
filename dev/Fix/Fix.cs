using System.Runtime.Versioning; 
using System;
using System.Collections.Generic;
using System.IO;
using Vreel.Core;

[SupportedOSPlatform("windows7.0")]
public static class Fix {
 public static void Unique(AppSettings s){
  var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var e in s.Entries){
   if(string.IsNullOrWhiteSpace(e.Id)||!ids.Add(e.Id)){
    do e.Id=Guid.NewGuid().ToString("N"); while(!ids.Add(e.Id));
   }
  }
 }
 public static AppSettings Read(AppSettings s){Unique(s);return s;}
 public static string Key(string t){
  if(t==null)return "";
  if(t.StartsWith("steam://run/",StringComparison.OrdinalIgnoreCase))t="steam://rungameid/"+t.Substring(12);
  return t.StartsWith("steam://",StringComparison.OrdinalIgnoreCase)?t.TrimEnd('/'):t;
 }
 public static bool Same(string a,string b){
  if(LibraryExtras.Web(a)&&LibraryExtras.Web(b)){
   var u=new Uri(a);var v=new Uri(b);
   return u.Equals(v)&&u.Fragment==v.Fragment;
  }
  if(Path.IsPathFullyQualified(a)&&Path.IsPathFullyQualified(b)){
   a=Path.TrimEndingDirectorySeparator(Path.GetFullPath(a));b=Path.TrimEndingDirectorySeparator(Path.GetFullPath(b));
  }
  return string.Equals(Key(a),Key(b),StringComparison.OrdinalIgnoreCase);
 }
 public static List<LaunchEntry> Filter(List<LaunchEntry> list){
  list.RemoveAll(e=>Key(e.Target)=="steam://rungameid/228980");
  foreach(var e in list)if(Key(e.Target) is "steam://rungameid/1905180" or "steam://rungameid/431960")e.Category="Other";
  return list;
 }
 public static bool Seed(AppSettings s){
  if(s.SitesSeeded)return false;
  foreach(var item in new[]{("GitHub","https://github.com"),("YouTube","https://www.youtube.com"),("VK","https://vk.com")}){
   if(s.Entries.Count>=10000)break;
   if(!s.Entries.Exists(e=>Same(e.Target,item.Item2)))s.Entries.Add(new LaunchEntry{Name=item.Item1,Target=item.Item2,Category="Sites"});
  }
  s.SitesSeeded=true;return true;
 }
}
