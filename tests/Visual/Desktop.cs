using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Reflection;
using System.Diagnostics;
using Renombra.Core;
static class Desktop {
 public static void Run(string root,bool large,bool scans=false){
  var app=new Renombra.App();app.InitializeComponent();
  var window=new Renombra.MainWindow();
  FieldInfo Field(string key)=>window.GetType().GetField(key,BindingFlags.NonPublic|BindingFlags.Instance)!;
  var files=(List<FileItem>)Field("_files").GetValue(window)!;
  foreach(var p in Directory.GetFiles(root).Order())files.Add(new FileItem(Path.GetFullPath(p),File.GetLastWriteTime(p),File.GetCreationTime(p)));
  Field("_ready").SetValue(window,true);
  ((CheckBox)window.FindName("PhotoLarge")).IsChecked=large;
  if(((CheckBox)window.FindName("PhotoGemini")).IsChecked==true)throw new Exception();
  ((CheckBox)window.FindName("DetectScans")).IsChecked=scans;
  var button=((StackPanel)window.FindName("VisionControls")).Children.OfType<Button>().Single(b=>b.Content.ToString()=="Analizar imágenes");
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
  var clock=Stopwatch.StartNew();
  var frame=new DispatcherFrame();
  int n=0;
  timer.Tick+=(_,_)=>{
   while(n<files.Count && files[n].Vision is {} v){Console.WriteLine($"{n+1} {clock.ElapsedMilliseconds}ms [{v.Description}] {v.Error}");n++;}
   if(clock.Elapsed.TotalMinutes>3){Environment.ExitCode=3;frame.Continue=false;}
   if(!(bool)Field("_busy").GetValue(window)! && (bool)Field("_previewReady").GetValue(window)!){
    foreach(var row in (IReadOnlyList<RenameRow>)Field("_preview").GetValue(window)!)Console.WriteLine($"{row.Status} {row.NewName} {row.Detail}");
    if(scans){
     if(files.Count!=1 || files[0].Vision?.Description!="Factura")Environment.ExitCode=5;
     frame.Continue=false;return;
    }
    var pair=files.Where(f=>f.Vision?.Error=="" && f.FullPath.EndsWith(".jpg")).ToArray();
    var collision=RenameEngine.Preview(pair,new RenameOptions(Template:"{imagen}",AutoUnique:true));
    if(collision.Count!=2 || collision.Any(r=>r.Status!=RenameStatus.Ready)||collision[0].NewName==collision[1].NewName)Environment.ExitCode=4;
    Console.WriteLine($"collision check exit={Environment.ExitCode}");
    frame.Continue=false;
   }
  };
  timer.Start();window.Dispatcher.InvokeAsync(()=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));Dispatcher.PushFrame(frame);timer.Stop();
  app.Shutdown();
 }
}
