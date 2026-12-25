using System.IO;
using System.Security.Cryptography;
using Renombra.Core;
using Windows.Storage;
using Windows.Graphics.Imaging;
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)));
var lib=typeof(RenameEngine).Assembly.Location;
Console.WriteLine(System.Diagnostics.FileVersionInfo.GetVersionInfo(lib).ProductVersion+" "+Hash(lib));
var root=Path.GetFullPath("artifacts/qa-private");
if(args is ["recovery", ..]){RecoveryTest.Run(root,args);return;}
if(args is ["batch"] or ["crash"]){BatchTest.Run(root,args[0]);return;}
var files=Directory.GetFiles(Path.Combine(root,"media")).Where(p=>args.Length==0||args.Contains(Path.GetFileName(p))).ToArray();
if(files.Length!=(args.Length==0?5:args.Length))throw new Exception("Faltan muestras");
var hashes=files.ToDictionary(p=>p,Hash);
var data=await ExifMetadataReader.ReadAsync(files);
foreach(var p in files){
 var name=Path.GetFileName(p);
 var m=data.GetValueOrDefault(p);
 bool video=name=="video.mp4",gps=video||name.StartsWith("gps");
 var expected=video||name=="blank.jpg"?(DateTime?)null:new DateTime(2021,7,8,14,15,16);
 var item=new FileItem(p,File.GetLastWriteTime(p),File.GetCreationTime(p),m);
 var row=RenameEngine.Preview([item],new RenameOptions(Template:"{fecha:yyyyMMdd_HHmmss}_{nombre}"))[0];
 bool ok=m!=null&&m.DateTaken==expected&&m.Width==(video?352:320)&&m.Height==(video?288:240)
 &&(gps?Math.Abs((m.Latitude??999)-40.5)<.00001&&Math.Abs((m.Longitude??999)+3.25)<.00001:m.Latitude==null&&m.Longitude==null)
 &&(expected==null?row.Status==RenameStatus.Error:row.NewName.StartsWith("20210708_141516_"))&&Hash(p)==hashes[p];
 Console.WriteLine($"{name} {ok} {m?.DateTaken:O} GPS {m?.Latitude},{m?.Longitude} {m?.Width}x{m?.Height} {row.Status} {row.NewName} unchanged={Hash(p)==hashes[p]}");
 var automatic=RenameEngine.Preview([item],new RenameOptions(Template:"{fecha_segura}_{nombre}"))[0];
 Console.WriteLine($"automatic={automatic.Status} {automatic.NewName}");
 ok &= automatic.Status==row.Status && automatic.NewName==row.NewName;
 if(!ok)Environment.ExitCode=1;
 var file=await StorageFile.GetFileFromPathAsync(p);
 if(video){
 var enc=RenameEngine.Preview([item],new RenameOptions(Template:"{codificado_utc:yyyyMMdd_HHmmss}_{nombre}"))[0];
 Console.WriteLine($"encoded={enc.NewName} {enc.Detail} {m?.EncodedUtc:O}");
 if(enc.NewName!="20200304_050607_video.mp4")Environment.ExitCode=1;
 var props=await file.Properties.RetrievePropertiesAsync(["System.Media.DateEncoded","System.Photo.DateTaken","System.GPS.Latitude","System.GPS.Longitude"]);
 foreach(var pair in props)Console.WriteLine($"{pair.Key}={pair.Value} {pair.Value?.GetType()}");
 }else if(name.EndsWith(".heic")){
 try{using var stream=await file.OpenReadAsync();var dec=await BitmapDecoder.CreateAsync(stream);var pixels=(await dec.GetPixelDataAsync()).DetachPixelData();Console.WriteLine($"HEIC pixels {dec.PixelWidth}x{dec.PixelHeight} bytes={pixels.Length}");}
 catch(Exception ex){Console.WriteLine("HEIC decode unavailable "+ex.Message);}
 }
}
