using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Pawstep {
internal static class About {
    static Form open;
    internal static void Show() {
        if(open!=null){open.Activate();return;}
        using(var stream=typeof(About).Assembly.GetManifestResourceStream("Pawstep.LICENSE"))
        using(var reader=new StreamReader(stream))
        using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
        using(var mono=new Font("Consolas",10))
        using(var dialog=new Form()) {
            dialog.Text="Pawstep 小爪步   "+typeof(About).Assembly.GetName().Version.ToString(3)+"   ·   MIT License";
            dialog.Icon=icon;
            dialog.AutoScaleMode=AutoScaleMode.Dpi;
            dialog.StartPosition=FormStartPosition.CenterScreen;
            dialog.MinimizeBox=false;
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            dialog.ClientSize=new Size(Math.Min(area.Width-50,mono.Height*41),Math.Min(area.Height-90,mono.Height*30));
            dialog.BackColor=Color.FromArgb(255,249,237);
            dialog.Padding=new Padding(18);
            var text=new TextBox{
                Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,
                BorderStyle=BorderStyle.None,BackColor=dialog.BackColor,ForeColor=Color.FromArgb(68,39,44),
                Font=mono,
                Text="狐狸娘為非官方同人二創，原作者為 @naga_U_。"+Environment.NewLine+
                     "https://x.com/naga_U_   若原作者要求，將立即下架。"+Environment.NewLine+Environment.NewLine+
                     reader.ReadToEnd().Replace("\r\n","\n").Replace("\n",Environment.NewLine)
            };
            dialog.Controls.Add(text);
            dialog.Shown+=delegate{text.Select(0,0);};
            open=dialog;
            try {dialog.ShowDialog();} finally {open=null;}
        }
    }
}
}
