using Vreel.Core;
static void Check(bool ok,string name){
 if(!ok)throw new Exception(name);
 Console.WriteLine("OK "+name);
}
var root=Directory.CreateTempSubdirectory("VreelCheck");
try{
 var store=new LibraryStore(root.FullName);
 var settings=new AppSettings();
 for(int n=0;n<9999;n++)settings.Entries.Add(new LaunchEntry{Name="Item "+n,Target="steam://rungameid/"+(n+1)});
 settings.Entries[1].Id=settings.Entries[0].Id;
 LibraryExtras.SeedSites(settings);store.Save(settings);
 var loaded=store.Load();
 Check(loaded.Entries.Count==10000,"seed limit");
 Check(loaded.Entries.Select(e=>e.Id).Distinct().Count()==10000,"unique IDs");
 Check(!LibraryExtras.SameTarget("https://example.org/#/a","https://example.org/#/b"),"hash routes");
 Check(LibraryExtras.SameTarget("steam://run/570","steam://rungameid/570"),"Steam alias");
 store.Save(loaded);File.WriteAllText(store.SettingsPath,"{");
 Check(store.Load().Entries.Count==10000&&store.ReadOnly,"fallback");
 Check(store.RestoreBackup().Entries.Count==10000&&!store.ReadOnly,"restore");
 var steam=Path.Combine(root.FullName,"steamapps");
 foreach(var id in new[]{228980,570,1905180,431960}){
  Directory.CreateDirectory(Path.Combine(steam,"common",id.ToString()));
  File.WriteAllText(Path.Combine(steam,$"appmanifest_{id}.acf"),$"\"AppState\" {{ \"appid\" \"{id}\" \"name\" \"test{id}\" \"installdir\" \"{id}\" }}");
 }
 var scanned=LibraryExtras.ScanSteam(new[]{root.FullName},Console.WriteLine);
 Check(scanned.Count==3&&scanned.All(e=>!e.Target.EndsWith("/228980")),"Steam redistributables");
 Check(scanned.Count(e=>e.Category=="Other")==2&&scanned.Single(e=>e.Category=="Games").Target.EndsWith("/570"),"Steam categories");
 var library=new AppSettings();
 Check(LibraryExtras.MergeSteam(library,scanned)==3&&LibraryExtras.MergeSteam(library,scanned)==0,"Steam deduplication");
}finally{root.Delete(true);}
