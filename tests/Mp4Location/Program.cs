using Renombra.Core;
using System.Buffers.Binary;
using System.Text.Json;
var root="artifacts/qa-private";
using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"reference.json")));
var reference=doc.RootElement.EnumerateArray().Single(x=>x.GetProperty("SourceFile").GetString()!.EndsWith("/video.mp4"));
var bytes=File.ReadAllBytes(Path.Combine(root,"media/video.mp4"));
if(bytes.Length!=2365 || !bytes.AsSpan(1162,4).SequenceEqual("loci"u8))throw new Exception("Unexpected fixture");
var dir=Directory.CreateDirectory(Path.Combine(root,"gps-"+Guid.NewGuid().ToString("N")));
void Check(string name, Action<byte[]> change, (double,double)? expected=null){
 var copy=bytes.ToArray();
 change(copy);
 var path=Path.Combine(dir.FullName,name+".mp4");
 File.WriteAllBytes(path,copy);
 var actual=Mp4Location.Read(path);
 if(actual!=expected || !File.ReadAllBytes(path).SequenceEqual(copy))throw new Exception(name);
 Console.WriteLine($"PASS {name} {actual}");
}
Check("valid",_=>{},(reference.GetProperty("GPSLatitude").GetDouble(),reference.GetProperty("GPSLongitude").GetDouble()));
Check("absent",x=>"free"u8.CopyTo(x.AsSpan(1162)));
Check("invalid-lat",x=>BinaryPrimitives.WriteInt32BigEndian(x.AsSpan(1178),91<<16));
Check("invalid-lon",x=>BinaryPrimitives.WriteInt32BigEndian(x.AsSpan(1174),-181<<16));
Check("oversize",x=>x[1158]=255);
Check("wrong-role",x=>x[1173]=1);
