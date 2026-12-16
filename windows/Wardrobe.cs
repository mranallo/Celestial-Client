using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

partial class Launcher {
    int cape;
    bool capePending;
    string CapeFile=>Path.Combine(folder,"cape.txt");
    void Wardrobe(){
        Page("cosmetics",472,552);
        var panel=Ui.Panel(gameMenu,0,0,472,552);
        Ui.Text(panel,"Cosmetics",0,10,472,36,23,true);
        Ui.Text(panel,"CAPES    /    LOCAL THIRD PERSON",0,42,472,24,11,true).ForeColor=Ui.Muted;
        var info=Ui.Text(panel,"",12,458,448,30,12,true);
        info.ForeColor=Color.LightSkyBlue;
        var names=new[]{"Remove cape","Celestial Logo","Launcher Banner","Happy Cat","Solar","Pop Cat","Button"};
        var buttons=new Button[names.Length];
        void RefreshChoice(){
            for(int i=0;i<buttons.Length;i++){
                buttons[i].BackColor=i==cape?Color.FromArgb(23,45,74):Color.FromArgb(23,30,42);
                buttons[i].FlatAppearance.BorderColor=i==cape?Ui.Blue:Color.FromArgb(48,67,95);
                buttons[i].Text=i==0?(cape==0?"✓  No cape":names[i]):names[i]+Environment.NewLine+(cape==i?"✓  SELECTED":"SELECT");
            }
            info.Text=capePending?"Saved for the next game.":"Cape selection applies on world entry.";
        }
        void Choose(int i){
            try{
                Directory.CreateDirectory(folder);File.WriteAllText(CapeFile,i.ToString());
                cape=i;capePending=true;RefreshChoice();
            }catch(Exception){info.Text="Could not save cape selection.";return;}
            try{
                if(!BedrockPacks.Running())return;
                var packs=BedrockPacks.Locate();
                if(packs!=null && packs.RefreshVisuals(Capes.Build(folder,cape,visuals))){
                    capePending=false;RefreshChoice();
                }else info.Text="Saved for the next game launch.";
            }catch(Exception){info.Text="Saved. Could not refresh the active pack.";}
        }
        for(int i=1;i<buttons.Length;i++){
            int design=i;
            int x=18+148*((i-1)%3);
            var card=buttons[i]=Ui.Button(panel,"",x,i<=3?76:260,140,176,()=>Choose(design));
            card.TextAlign=ContentAlignment.BottomCenter;card.Padding=new Padding(0,0,0,4);
            var preview=new PictureBox{SizeMode=PictureBoxSizeMode.StretchImage,BackColor=Color.Transparent};
            var crop=new Panel{BackColor=Color.Transparent};
            crop.SetBounds(34,10,72,115);
            preview.Size=crop.Size;
            string animation=Capes.Animation(i);
            if(animation!=null){
                var stream=typeof(Launcher).Assembly.GetManifestResourceStream(animation);
                preview.Image=Image.FromStream(stream);
                preview.Width=(int)Math.Round((double)crop.Height*preview.Image.Width/preview.Image.Height);
                preview.Left=(crop.Width-preview.Width)/2;
                preview.Disposed+=(s,e)=>{preview.Image?.Dispose();stream.Dispose();};
            }else{
                using(var atlas=Ui.Art("cape"+i))preview.Image=atlas.Clone(new Rectangle(16,16,160,256),atlas.PixelFormat);
                preview.Disposed+=(s,e)=>preview.Image?.Dispose();
            }
            preview.Click+=(s,e)=>Choose(design);
            crop.Controls.Add(preview);
            card.Controls.Add(crop);
        }
        Ui.Text(panel,"Unequip official capes and elytra to see your selection.",0,437,472,24,12,true).ForeColor=Ui.Muted;
        buttons[0]=Ui.Button(panel,"",55,492,174,40,()=>Choose(0));
        Ui.Button(panel,"Done",243,492,174,40,Home);
        RefreshChoice();Present();
    }
}
