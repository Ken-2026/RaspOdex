using Renombra.Core;
using System.Security.Cryptography;
if(args is ["--pdf-ocr",var page]){
 var input=Console.ReadLine()!;
 if(Environment.GetEnvironmentVariable("QA_NO_OCR")=="1"){Console.Error.Write("OCR simulado no disponible");return 1;}
 try{Console.OutputEncoding=System.Text.Encoding.UTF8;Console.Write(await PhotoOcr.RenderAndReadAsync(input,int.Parse(page)));return 0;}
 catch(Exception e){Console.Error.Write(e.Message);return 1;}
}
int failures=0;
foreach(var mode in new[]{"unavailable","blank","scan"}){
 Environment.SetEnvironmentVariable("QA_NO_OCR",mode=="unavailable"?"1":null);
 var path=Path.GetFullPath("artifacts/qa-private/pdf-local/"+(mode=="blank"?"blank":"scan")+".pdf");
 var before=FileStamp.Capture(path);
 var r=await DocumentAnalyzer.AnalyzeAsync(path,new(true,true,true,false,false,false,false,false));
 bool ok=mode=="scan"?r.SuggestedName.Contains("Factura",StringComparison.OrdinalIgnoreCase)&&r.Method.Contains("PDF con OCR")&&r.Error=="":r.SuggestedName==""&&r.Error.Contains(mode=="blank"?"suficiente texto":"OCR simulado");
 ok &= before==FileStamp.Capture(path)&&LocalDocumentAi.Calls==0;
 Console.WriteLine($"{mode} ok={ok} name=[{r.SuggestedName}] method={r.Method} error={r.Error} AI={LocalDocumentAi.Calls}");
 if(!ok)failures++;
}
return failures;
namespace Renombra.Core {
 internal record FileStamp(string Hash){
 public static FileStamp Capture(string p)=>new(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))));}
 static class PhotoVision {public static bool Supports(string p)=>false;}
 static class LocalDocumentAi {
 public static int Calls;
 public static Task<Dictionary<string,string>> ExtractAsync(string text,string model,CancellationToken token){Calls++;throw new Exception("Unexpected AI");}}
 static class GeminiAi {
 public static Task<Dictionary<string,string>> ExtractDocumentAsync(string text,string key,CancellationToken token)=>LocalDocumentAi.ExtractAsync(text,key,token);}
}
