using System;
using System.Net;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading.Tasks;

static class Updates {
    static readonly string cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CelestialClient","Updates");
    static readonly string current=Path.Combine(cache,"current.release");
    internal static string[] Verify(byte[] data){
        var parts=Encoding.ASCII.GetString(data).Split('\n');
        if(parts.Length!=3 || !Version.TryParse(parts[0],out _) || parts[1].Length!=64)throw new InvalidDataException();
        using(var rsa=RSA.Create()){
            rsa.ImportParameters(new RSAParameters{Modulus=Convert.FromBase64String(Release.Modulus),Exponent=new byte[]{1,0,1}});
            if(!rsa.VerifyData(Encoding.ASCII.GetBytes(parts[0]+"\n"+parts[1]),Convert.FromBase64String(parts[2]),
                HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))throw new InvalidDataException();
        }
        return parts;
    }
    internal static bool Matches(byte[] exe,string hash){
        using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(exe)).Replace("-","").ToLowerInvariant()==hash;
    }
    public static bool LaunchCached(){
        try{
            if(!File.Exists(current))return false;
            var parts=Verify(File.ReadAllBytes(current));
            if(new Version(parts[0])<=new Version(Release.Number))return false;
            var file=Path.Combine(cache,parts[0]+".exe");
            if(!Matches(File.ReadAllBytes(file),parts[1]))return false;
            return Process.Start(new ProcessStartInfo(file){UseShellExecute=false})!=null;
        }catch(Exception){return false;}
    }
    internal static byte[] Download(string feed,string name,int limit){
        var req=(HttpWebRequest)WebRequest.Create(feed+"/"+name);
        req.Timeout=15000;req.ReadWriteTimeout=15000;req.UserAgent="Celestial/"+Release.Number;
        using(var response=req.GetResponse())
        using(var input=response.GetResponseStream())
        using(var data=new MemoryStream()){
            if(response.ResponseUri.Scheme!="https")throw new InvalidDataException();
            byte[] buffer=new byte[65536];int read;
            while((read=input.Read(buffer,0,buffer.Length))>0){
                if(data.Length+read>limit)throw new InvalidDataException();
                data.Write(buffer,0,read);
            }
            return data.ToArray();
        }
    }
    static readonly string settings=Path.Combine(cache,"source.txt");
    internal static string Normalize(string value){
        string text=value.Trim().TrimEnd('/');
        if(text=="")return "";
        if(!Uri.TryCreate(text,UriKind.Absolute,out var url) || url.Scheme!="https" ||
            url.UserInfo!="" || url.Query!="" || url.Fragment!="" || text.IndexOfAny(new[]{'\r','\n','\\'})>=0)
            throw new InvalidDataException("Enter an HTTPS address without credentials or query parameters.");
        if(url.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase)){
            var segments=url.AbsolutePath.Trim('/').Split('/');
            if(segments.Length<2 || segments[0]=="" || segments[1]=="" ||
                (segments.Length!=2 && segments[2]!="releases"))
                throw new InvalidDataException("Enter the public GitHub repository address.");
            return "https://github.com/"+segments[0]+"/"+segments[1]+"/releases/latest/download";
        }
        return url.AbsoluteUri.TrimEnd('/');
    }
    public static string Feed{
        get{
            try{return Normalize(File.Exists(settings)?File.ReadAllText(settings):Release.Feed);}
            catch(Exception){return "";}
        }
    }
    static void Replace(string path,byte[] data){
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllBytes(temp,data);
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static void Configure(string value){
        string feed=Normalize(value);
        Directory.CreateDirectory(cache);
        Replace(settings,Encoding.UTF8.GetBytes(feed));
    }
    internal static string Stage(string directory,Version installed,byte[] manifest,Func<byte[]> download){
        var parts=Verify(manifest);
        var version=new Version(parts[0]);
        var marker=Path.Combine(directory,"current.release");
        const string ready="Update ready • reopen Celestial";
        if(File.Exists(marker)){
            try{
                var saved=Verify(File.ReadAllBytes(marker));
                var staged=new Version(saved[0]);
                if(staged>installed && staged>=version &&
                   Matches(File.ReadAllBytes(Path.Combine(directory,saved[0]+".exe")),saved[1]))return ready;
            }catch(Exception){/* A damaged cache can be replaced by a verified release. */}
        }
        if(version<=installed)return "Up to date";
        var exe=download();
        if(!Matches(exe,parts[1]))return "Update rejected";
        Directory.CreateDirectory(directory);
        Replace(Path.Combine(directory,parts[0]+".exe"),exe);
        Replace(marker,manifest);
        return ready;
    }
    public static Task<string> Check()=>Task.Run(()=>{
        string feed=Feed;
        if(feed=="")return "Set up automatic updates";
        try{
            return Stage(cache,new Version(Release.Number),Download(feed,"Celestial.release",4096),
                ()=>Download(feed,"Celestial.exe",32*1024*1024));
        }catch(InvalidDataException){return "Update signature rejected";}
        catch(WebException){return "Release unavailable • retry later";}
        catch(Exception){return "Update check failed";}
    });
}
