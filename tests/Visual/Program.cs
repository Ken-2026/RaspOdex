using Renombra.Core;
using System.IO;
using System.Diagnostics;
var root="artifacts/qa-private/visual/samples";
if(!File.Exists(Path.Combine(AppContext.BaseDirectory,"IA","motor","llama-server.exe")))return 2;
if(args.Contains("desktop")){
 var thread=new Thread(()=>Desktop.Run(args.Contains("scan")?"artifacts/qa-private/visual/scan":root,args.Contains("large"),args.Contains("scan")));
 thread.SetApartmentState(ApartmentState.STA);
 thread.Start();thread.Join();return Environment.ExitCode;
}
var files=new List<FileItem>();
foreach(var p in Directory.GetFiles(root).Order()){
 var path=Path.GetFullPath(p);
 var timer=Stopwatch.StartNew();
 var result=await Task.Run(()=>PhotoVision.AnalyzeAsync(path,false));
 Console.WriteLine($"{Path.GetFileName(p)} {timer.ElapsedMilliseconds}ms [{result.Description}] {result.Error}");
 files.Add(new FileItem(path,File.GetLastWriteTime(path),File.GetCreationTime(path),Vision:result));
}
foreach(var r in RenameEngine.Preview(files,new RenameOptions(Template:"{imagen}",AutoUnique:true)))Console.WriteLine($"{r.Status} {r.NewName} {r.Detail}");
return 0;
