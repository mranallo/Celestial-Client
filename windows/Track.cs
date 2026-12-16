using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;

sealed class Track {
    static readonly Dictionary<string,Track> catalog=new Dictionary<string,Track>(StringComparer.OrdinalIgnoreCase);
    public readonly string Title, Artist;
    readonly Bitmap cover;
    Track(string title,string artist,Bitmap art){Title=title;Artist=artist;cover=art;}
    static Track(){
        var assembly=Assembly.GetExecutingAssembly();
        var covers=new Dictionary<string,Bitmap>();
        using(var reader=new StreamReader(assembly.GetManifestResourceStream("tracks.tsv"))){
            string line;
            while((line=reader.ReadLine())!=null){
                var fields=line.Split('\t');
                var key=fields[3];
                if(!covers.ContainsKey(key)){
                    using(var input=assembly.GetManifestResourceStream(key+".jpg"))
                    using(var image=Image.FromStream(input))covers[key]=new Bitmap(image);
                }
                catalog[fields[0]]=new Track(fields[1],fields[2],covers[key]);
            }
        }
    }
    public static Bitmap LocalCover(string audioFile){
        foreach(var extension in new[]{".jpg",".jpeg",".png"}){
            var path=Path.ChangeExtension(audioFile,extension);
            if(!File.Exists(path))continue;
            try{
                using(var image=Image.FromFile(path))return new Bitmap(image,180,180);
            }catch(IOException){}catch(UnauthorizedAccessException){}
            catch(ArgumentException){}catch(OutOfMemoryException){ /* GDI+ reports invalid images this way. */ }
        }
        return null;
    }
    public static Track For(string path,Bitmap localCover=null){
        string key=Path.GetFileNameWithoutExtension(path);
        if(path.StartsWith("@local/")){
            key=key.Replace('_',' ');
            int split=key.IndexOf(" - ",StringComparison.Ordinal);
            return split>0?new Track(key.Substring(split+3),key.Substring(0,split),localCover):new Track(key,"Local music",localCover);
        }
        if(catalog.TryGetValue(key,out var track))return track;
        return new Track(key.Replace('_',' '),"Unknown artist",null);
    }
    public void Draw(Graphics g,Rectangle box,MenuTheme theme,float progress){
        if(box.Width<40||box.Height<20)return;
        float s=Math.Min(box.Width/278f,box.Height/80f);
        var state=g.Save();
        g.TranslateTransform(box.X,box.Y);g.ScaleTransform(s,s);
        using(var fill=new SolidBrush(theme.Surface))
        using(var accent=new SolidBrush(theme.Accent))
        using(var pen=new Pen(accent))
        using(var light=new SolidBrush(theme.Light))
        using(var muted=new SolidBrush(theme.Muted))
        using(var header=new Font("Segoe UI",10,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var title=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var artist=new Font("Segoe UI",13,GraphicsUnit.Pixel))
        using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap}){
            g.FillRectangle(fill,0,0,278,80);g.DrawRectangle(pen,0,0,277,79);
            if(cover!=null)g.DrawImage(cover,10,10,60,60);
            else g.DrawString("♫",title,light,30,28);
            g.DrawString("♫  NOW PLAYING",header,light,82,9);
            g.DrawString(Title,title,Brushes.White,new RectangleF(82,26,185,23),format);
            g.DrawString(Artist,artist,muted,new RectangleF(82,47,185,21),format);
            using(var rail=new SolidBrush(theme.Line))g.FillRectangle(rail,82,69,184,3);
            g.FillRectangle(accent,82,69,184*progress,3);
        }
        g.Restore(state);
    }
}
