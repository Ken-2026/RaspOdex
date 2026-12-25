using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Text;
class Selection {
 static void Main(string[] paths) {
  if(paths.Length==0) return;
  try {
   string dir=AppDomain.CurrentDomain.BaseDirectory;
   string queue=Path.Combine(dir,"selection-"+Process.GetCurrentProcess().SessionId+".tmp");
   int owner=Process.GetCurrentProcess().Id;
   string args="";
   using(var gate=new Mutex(false,@"Local\RaspOdexMenu-EEBCD898")) {
    bool first=true;
    for(;;) {
     try {gate.WaitOne();} catch(AbandonedMutexException){}
     try {
      if(first) {
       first=false;
       bool join=false;
       if(File.Exists(queue) && File.GetLastWriteTimeUtc(queue)>DateTime.UtcNow.AddSeconds(-10)) {
        int pid;
        if(int.TryParse(File.ReadAllLines(queue)[0],out pid) && pid!=owner)
         try {using(var other=Process.GetProcessById(pid)) join=other.ProcessName=="RaspOdexMenu";} catch(ArgumentException){}
       }
       if(!join) File.WriteAllText(queue,owner+Environment.NewLine);
       File.AppendAllLines(queue,paths);
       if(join) return;
      } else if((DateTime.UtcNow-File.GetLastWriteTimeUtc(queue)).TotalMilliseconds>=650) {
       var lines=File.ReadAllLines(queue);
       if(lines[0]!=owner.ToString()) return;
       File.Delete(queue);
       var result=new StringBuilder();
       for(int i=1;i<lines.Length;i++){
        string path=lines[i];
        if(path.Contains("\"") || !Path.IsPathRooted(path) || path.EndsWith("\\")) throw new Exception("Ruta incorrecta.");
        result.Append('"').Append(path).Append("\" ");
       }
       args=result.ToString();
       break;
      }
     } finally {gate.ReleaseMutex();}
     Thread.Sleep(180);
    }
   }
   string exe=@"C:\Program Files\RaspOdex\RaspOdex.exe";
   if(args.Length+exe.Length+4>=32767) throw new Exception("La selección supera el límite de Windows. Divide los archivos en lotes más pequeños.");
   Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});
  } catch(Exception ex){MessageBox.Show(ex.Message,"Renombrar con RaspOdex");}
 }
}
