using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;

partial class Music {
    readonly string[] names={"My playlist","Playlist 2","Playlist 3"};
    readonly Button[] tabs=new Button[3];
    readonly TextBox renameField=new TextBox{MaxLength=32,Visible=false};
    Button rename;
    int slot;
    string Playlist=>Path.Combine(folder,slot==0?"playlist.txt":"playlist"+(slot+1)+".txt");
    string PlaylistNames=>Path.Combine(folder,"playlist-names.txt");
    string Imports=>Path.Combine(folder,"Imported Music");
    static readonly string[] formats={".ogg",".mp3",".wav",".flac"};
    static bool Supported(string file)=>formats.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase);
    void ShowTabs(){
        for(int i=0;i<tabs.Length;i++){
            tabs[i].Text=names[i];
            tabs[i].BackColor=i==slot?Color.FromArgb(36,94,176):Color.FromArgb(28,38,55);
            tabs[i].FlatAppearance.BorderColor=i==slot?Color.LightSkyBlue:Color.FromArgb(50,72,100);
        }
    }
    void SaveTabs(){
        ShowTabs();
        try{
            Directory.CreateDirectory(folder);
            File.WriteAllLines(PlaylistNames,names.Concat(new[]{slot.ToString()}));
        }catch(IOException){now.Text="Could not save playlist names.";}
        catch(UnauthorizedAccessException){now.Text="Could not save playlist names.";}
    }
    void SelectPlaylist(int index){
        if(index<0 || index>=names.Length || index==slot)return;
        FinishRename(false);
        Stop();
        slot=index;
        SaveTabs();
        LoadQueue();
    }
    void LoadQueue(){
        queue.Clear();
        try{if(File.Exists(Playlist))queue.AddRange(File.ReadAllLines(Playlist).Where(s=>s.Length>0));}
        catch(IOException){now.Text="Could not read playlist.";}
        catch(UnauthorizedAccessException){now.Text="Could not read playlist.";}
        RefreshList(-1);
    }
    void FinishRename(bool save){
        if(save && !string.IsNullOrWhiteSpace(renameField.Text)){
            names[slot]=renameField.Text.Trim();
            SaveTabs();RefreshList(list.SelectedIndex);
        }
        renameField.Hide();playlistLabel.Show();rename.Text="Rename";list.Focus();
    }
    void InitPlaylists(){
        try{
            if(File.Exists(PlaylistNames)){
                var data=File.ReadAllLines(PlaylistNames);
                for(int i=0;i<names.Length && i<data.Length;i++)
                    if(!string.IsNullOrWhiteSpace(data[i]))names[i]=data[i];
                if(data.Length>3 && int.TryParse(data[3],out int n) && n>=0 && n<names.Length)slot=n;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        for(int i=0;i<tabs.Length;i++){
            int index=i;
            tabs[i]=Btn("",423+132*i,16,125,()=>SelectPlaylist(index));
            tabs[i].AutoEllipsis=true;tabs[i].UseMnemonic=false;
        }
        ShowTabs();
        renameField.SetBounds(425,73,190,28);
        renameField.BackColor=search.BackColor;renameField.ForeColor=Color.White;
        Controls.Add(renameField);
        rename=Btn("Rename",622,66,78,()=>{
            if(renameField.Visible){FinishRename(true);return;}
            playlistLabel.Hide();rename.Text="Save";
            renameField.Text=names[slot];renameField.Show();renameField.Focus();renameField.SelectAll();
        });
        VisibleChanged+=(s,e)=>{if(!Visible)FinishRename(false);};
        Btn("+ Import music",261,16,146,()=>{
            FinishRename(false);
            using(var picker=new OpenFileDialog{Multiselect=true,Title="Import songs into "+names[slot],
                Filter="Audio files|*.ogg;*.mp3;*.wav;*.flac"}){
                if(picker.ShowDialog(this)==DialogResult.OK)ImportFiles(picker.FileNames);
            }
        });
    }
    void ReloadLibrary(){
        try{
            if(Directory.Exists(Imports))
                foreach(var path in Directory.GetFiles(Imports).Where(Supported))
                    paths["@local/"+Path.GetFileName(path)]=path;
        }catch(IOException){now.Text="Could not read imported music.";}
        catch(UnauthorizedAccessException){now.Text="Could not read imported music.";}
        library.Clear();library.AddRange(paths.Keys.OrderBy(Title));ShowTracks();
    }
    static bool SameFile(string a,string b){
        if(new FileInfo(a).Length!=new FileInfo(b).Length)return false;
        using(var hash=SHA256.Create())
        using(var left=File.OpenRead(a))
        using(var right=File.OpenRead(b))
            return hash.ComputeHash(left).SequenceEqual(hash.ComputeHash(right));
    }
    void ImportFiles(string[] files){
        int added=0,failed=0;
        foreach(var file in files){
            try{
                if(!Supported(file) || !File.Exists(file) || new FileInfo(file).Length==0){failed++;continue;}
                Directory.CreateDirectory(Imports);
                string dest=Path.Combine(Imports,Path.GetFileName(file));
                for(int i=2;File.Exists(dest) && !SameFile(file,dest);i++)
                    dest=Path.Combine(Imports,Path.GetFileNameWithoutExtension(file)+" ("+i+")"+Path.GetExtension(file));
                if(!File.Exists(dest))File.Copy(file,dest);
                string id="@local/"+Path.GetFileName(dest);
                if(!queue.Contains(id,StringComparer.OrdinalIgnoreCase)){queue.Add(id);added++;}
            }catch(IOException){failed++;}
            catch(UnauthorizedAccessException){failed++;}
        }
        search.Clear();
        ReloadLibrary();
        now.Text=(added>0?"Added "+added+" to "+names[slot]+".":failed==files.Length?"No audio imported.":"Already in this playlist.")+
            (failed>0?" Skipped "+failed+" files.":"");
        Save(queue.Count-1);
    }
}
