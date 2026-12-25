using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Renombra.Core;

static class BatchTest
{
    static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
    public static void Run(string root, string mode)
    {
        const int count=3000;
        var path=Path.Combine(root,"batch-"+Guid.NewGuid().ToString("N"));
        typeof(RenameRecovery).GetProperty("Folder", System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.NonPublic)!.SetValue(null, path + ".journal");
        var latest=Path.Combine(root,"last-"+mode+".txt");
        Directory.CreateDirectory(path);
        File.WriteAllText(latest,path);
        Console.WriteLine(path);
        var expected=new Dictionary<string,string>();
        for(int i=0;i<count;i++){
            var p=Path.Combine(path,$"sample-{i:D5}.txt");
            var bytes=Encoding.UTF8.GetBytes($"synthetic only {i:D5}");
            using var f=new FileStream(p,FileMode.CreateNew);
            f.Write(bytes);
            expected.Add(p,Digest(bytes));
        }
        File.WriteAllText(path+".json",JsonSerializer.Serialize(expected));
        var items=expected.Keys.Select(p=>new FileItem(p,File.GetLastWriteTime(p),File.GetCreationTime(p))).ToArray();
        var sw=Stopwatch.StartNew();
        var rows=RenameEngine.Preview(items,new RenameOptions(Template:"new_{nombre}"));
        if(rows.Any(r=>r.Status!=RenameStatus.Ready))throw new Exception("preview");
        void Check(string label,bool moved=false){
            var invalid=rows.Count(r=>Digest(File.ReadAllBytes(moved?r.Destination:r.File.FullPath))!=expected[r.File.FullPath]);
            var actual=Directory.GetFiles(path).Length;
            Console.WriteLine($"{label} count={actual} invalid={invalid} elapsed_ms={sw.ElapsedMilliseconds}");
            if(invalid!=0||actual!=count)throw new Exception(label);
        }
        if(mode=="crash"){
            using var monitor=new FileSystemWatcher(path,".renombra-*.tmp");
            monitor.Renamed+=(_,e)=>Environment.Exit(73);
            monitor.EnableRaisingEvents=true;
            RenameEngine.Apply(rows);
            throw new Exception("Interruption missed");
        }
        Check("preview");
        var moves=RenameEngine.Apply(rows);
        Check("apply",true);
        var saved=JsonSerializer.Serialize(moves);
        RenameEngine.Undo(JsonSerializer.Deserialize<RenameMove[]>(saved)!);
        Check("undo after JSON roundtrip");
        using(var locked=File.Open(items[count/2].FullPath,FileMode.Open,FileAccess.Read,FileShare.Read)){
            try{RenameEngine.Apply(rows);throw new Exception("Lock ignored");}
            catch(IOException e){Console.WriteLine(e.Message);if(!e.Message.Contains("Se restauraron"))throw;}
        }
        Check("rollback");
        File.WriteAllText(rows[5].Destination,"sentinel");
        try{RenameEngine.Apply(rows);throw new Exception("Collision ignored");}
        catch(IOException e){Console.WriteLine(e.Message);}
        if(File.ReadAllText(rows[5].Destination)!="sentinel")throw new Exception("Overwrite");
        File.Delete(rows[5].Destination);
        Check("collision");
        File.AppendAllText(items[7].FullPath,"changed");
        expected[items[7].FullPath]=Digest(File.ReadAllBytes(items[7].FullPath));
        try{RenameEngine.Apply(rows);throw new Exception("Stale preview accepted");}
        catch(IOException e){Console.WriteLine(e.Message);}
        Check("stale preview");
    }
}
