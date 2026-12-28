using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Program
{
    [STAThread] static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Game());
    }
}
sealed class RemoteSnake { public string Id="", Name=""; public Color Color=Color.DeepSkyBlue; public int Score; public List<PointF> Body=new List<PointF>(); }
sealed class RemoteFood { public PointF Position; public Color Color; }

sealed class Game : Form
{
    const float WORLD=4200f;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    readonly object stateLock=new object();
    readonly SemaphoreSlim sendGate=new SemaphoreSlim(1,1);
    readonly CancellationTokenSource cancel=new CancellationTokenSource();
    readonly List<RemoteSnake> snakes=new List<RemoteSnake>();
    readonly List<RemoteFood> foods=new List<RemoteFood>();
    ClientWebSocket socket;
    string playerName, serverUrl, playerId="", status="Conectando...";
    Point mouse; bool boosting, eliminated; int onlineCount, tick, playerScore, playerLength=18, playerRank=1;

    public Game()
    {
        Text="NEXUS SLITHER.IO v1.0.1 - ONLINE"; ClientSize=new Size(1100,720); MinimumSize=new Size(760,520);
        BackColor=Color.FromArgb(12,16,25); DoubleBuffered=true; KeyPreview=true;
        if(!AskConnectionDetails()){Shown+=(s,e)=>Close();return;}
        MouseMove+=(s,e)=>mouse=e.Location;
        MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)boosting=true;};
        MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left)boosting=false;};
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Space)boosting=true; if(e.KeyCode>=Keys.D1&&e.KeyCode<=Keys.D7)_=SendJsonAsync(new{type="color",color=(int)e.KeyCode-(int)Keys.D1});};
        KeyUp+=(s,e)=>{if(e.KeyCode==Keys.Space)boosting=false;};
        timer.Interval=33; timer.Tick+=Tick; Shown+=async(s,e)=>await ConnectAndRunAsync();
    }

    bool AskConnectionDetails()
    {
        using(Form d=new Form())
        {
            d.Text="NEXUS SLITHER.IO - Conectar"; d.ClientSize=new Size(440,190);
            d.FormBorderStyle=FormBorderStyle.FixedDialog; d.StartPosition=FormStartPosition.CenterScreen;
            d.MaximizeBox=false; d.MinimizeBox=false;
            Label nl=new Label{Text="Seu nome:",Left=14,Top=14,Width=390};
            TextBox nb=new TextBox{Left=14,Top=38,Width=410,MaxLength=16,Text="JOGADOR"};
            Label ul=new Label{Text="Endereço do servidor (WebSocket):",Left=14,Top=76,Width=390};
            TextBox ub=new TextBox{Left=14,Top=100,Width=410,Text="wss://nexus-slither-server-636d.onrender.com/game"};
            Button ok=new Button{Text="Conectar e jogar",Left=310,Top=145,Width=114,Height=30,DialogResult=DialogResult.OK};
            d.Controls.AddRange(new Control[]{nl,nb,ul,ub,ok}); d.AcceptButton=ok;
            if(d.ShowDialog()!=DialogResult.OK)return false;
            playerName=string.IsNullOrWhiteSpace(nb.Text)?"JOGADOR":nb.Text.Trim();
            serverUrl=ub.Text.Trim();
            return Uri.TryCreate(serverUrl,UriKind.Absolute,out Uri u)&&(u.Scheme=="wss"||u.Scheme=="ws");
        }
    }

    async Task ConnectAndRunAsync()
    {
        try
        {
            socket=new ClientWebSocket(); socket.Options.KeepAliveInterval=TimeSpan.FromSeconds(20);
            lock(stateLock)status="Conectando ao servidor...";
            await socket.ConnectAsync(new Uri(serverUrl),cancel.Token);
            await SendJsonAsync(new{type="join",name=playerName,color=0});
            lock(stateLock)status="Conectado";
            timer.Start(); _=ReceiveLoopAsync();
        }
        catch(Exception ex){lock(stateLock)status="Falha na conexão: "+ex.Message;Invalidate();}
    }

    async Task SendJsonAsync(object value)
    {
        if(socket==null||socket.State!=WebSocketState.Open)return;
        byte[] bytes=Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value));
        if(!await sendGate.WaitAsync(0))return;
        try{if(socket.State==WebSocketState.Open)await socket.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,cancel.Token);}
        catch{}
        finally{sendGate.Release();}
    }

    async Task ReceiveLoopAsync()
    {
        byte[] buffer=new byte[65536];
        try
        {
            while(!cancel.IsCancellationRequested&&socket.State==WebSocketState.Open)
            {
                var result=await socket.ReceiveAsync(new ArraySegment<byte>(buffer),cancel.Token).ConfigureAwait(false);
                if(result.MessageType==WebSocketMessageType.Close)break;
                var data=new List<byte>(); data.AddRange(buffer.Take(result.Count));
                while(!result.EndOfMessage){result=await socket.ReceiveAsync(new ArraySegment<byte>(buffer),cancel.Token).ConfigureAwait(false);data.AddRange(buffer.Take(result.Count));}
                using(JsonDocument doc=JsonDocument.Parse(data.ToArray()))
                {
                    JsonElement root=doc.RootElement;
                    string type=root.TryGetProperty("type",out JsonElement t)?t.GetString():"";
                    if(type=="joined"){lock(stateLock){playerId=root.GetProperty("id").GetString();status="Conectado";}}
                    else if(type=="error"){lock(stateLock)status=root.GetProperty("message").GetString();}
                    else if(type=="eliminated"){lock(stateLock){eliminated=true;status="Você foi eliminado. Feche e abra para jogar novamente.";}}
                    else if(type=="state")ApplyState(root);
                }

            }
        }
        catch(Exception ex){lock(stateLock)status="Conexão interrompida: "+ex.Message;}
        if(!IsDisposed)BeginInvoke((Action)(()=>Invalidate()));
    }

    void ApplyState(JsonElement root)
    {
        var ns=new List<RemoteSnake>();
        foreach(JsonElement item in root.GetProperty("players").EnumerateArray())
        {
            var s=new RemoteSnake{Id=item.GetProperty("id").GetString(),Name=item.GetProperty("name").GetString(),
                Color=ColorTranslator.FromHtml(item.GetProperty("color").GetString()),Score=item.GetProperty("score").GetInt32()};
            foreach(JsonElement p in item.GetProperty("body").EnumerateArray())
            {var a=p.EnumerateArray().ToArray();s.Body.Add(new PointF(a[0].GetSingle(),a[1].GetSingle()));}
            ns.Add(s);
        }
        var nf=new List<RemoteFood>();
        foreach(JsonElement f in root.GetProperty("foods").EnumerateArray())
        {var a=f.EnumerateArray().ToArray();nf.Add(new RemoteFood{Position=new PointF(a[0].GetSingle(),a[1].GetSingle()),Color=ColorTranslator.FromHtml(a[2].GetString())});}
        lock(stateLock)
        {
            snakes.Clear();snakes.AddRange(ns);foods.Clear();foods.AddRange(nf);
            onlineCount=root.GetProperty("online").GetInt32();
            RemoteSnake me=snakes.FirstOrDefault(s=>s.Id==playerId);
            if(me!=null){playerLength=me.Body.Count;playerScore=me.Score;playerRank=snakes.FindIndex(s=>s.Id==playerId)+1;}
            
        }
    }

    void Tick(object sender,EventArgs e)
    {
        tick++;
        if(tick%2==0)
        {
            float angle=(float)Math.Atan2(mouse.Y-ClientSize.Height/2f,mouse.X-ClientSize.Width/2f);
            _=SendJsonAsync(new{type="input",angle=angle,boost=boosting});
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(12,16,25));
        lock(stateLock)
        {
            RemoteSnake me=snakes.FirstOrDefault(s=>s.Id==playerId);
            float cx=me!=null&&me.Body.Count>0?me.Body[0].X:WORLD/2f;
            float cy=me!=null&&me.Body.Count>0?me.Body[0].Y:WORLD/2f;
            g.TranslateTransform(ClientSize.Width/2f-cx,ClientSize.Height/2f-cy);
            using(Pen grid=new Pen(Color.FromArgb(25,75,90,110),1))
            {for(int x=0;x<=WORLD;x+=100)g.DrawLine(grid,x,0,x,WORLD);for(int y=0;y<=WORLD;y+=100)g.DrawLine(grid,0,y,WORLD,y);}
            using(Pen edge=new Pen(Color.FromArgb(80,255,90,90),8))g.DrawRectangle(edge,0,0,WORLD,WORLD);
            foreach(RemoteFood f in foods)using(Brush b=new SolidBrush(f.Color))g.FillEllipse(b,f.Position.X-4,f.Position.Y-4,8,8);
            foreach(RemoteSnake s in snakes)
            {
                using(Brush b=new SolidBrush(s.Color))
                for(int i=s.Body.Count-1;i>=0;i--)
                {
                    PointF p=s.Body[i];float r=i==0?11:9;
                    if(p.X<cx-ClientSize.Width/2f-20||p.X>cx+ClientSize.Width/2f+20||p.Y<cy-ClientSize.Height/2f-30||p.Y>cy+ClientSize.Height/2f+20)continue;
                    g.FillEllipse(b,p.X-r,p.Y-r,r*2,r*2);
                    if(i==0){using(Brush eye= new SolidBrush(Color.White)){g.FillEllipse(eye,p.X-5,p.Y-4,4,4);g.FillEllipse(eye,p.X+2,p.Y-4,4,4);}}
                }
                if(s.Body.Count>0){PointF p=s.Body[0]; if(p.X>=cx-ClientSize.Width/2f-30&&p.X<=cx+ClientSize.Width/2f+30&&p.Y>=cy-ClientSize.Height/2f-30&&p.Y<=cy+ClientSize.Height/2f+30) using(Font nf=new Font("Segoe UI",9,FontStyle.Bold))g.DrawString(s.Name,nf,Brushes.White,p.X-24,p.Y-27);}
            }
            g.ResetTransform();
            using(Font f=new Font("Segoe UI",16,FontStyle.Bold))g.DrawString("NEXUS SLITHER.IO ONLINE",f,Brushes.White,15,12);
            using(Font f=new Font("Segoe UI",11,FontStyle.Bold))g.DrawString("Jogador: "+playerName+" | Tamanho: "+playerLength+" | Comidas: "+playerScore+" | Posição: #"+playerRank+" | Online: "+onlineCount,f,Brushes.LightCyan,17,42);
            using(Font f=new Font("Segoe UI",10))g.DrawString("Mouse: mover | Clique/ESPAÇO: acelerar | Teclas 1-7: cor | Servidor: "+status,f,Brushes.Gainsboro,17,ClientSize.Height-28);
            if(eliminated){using(Brush b=new SolidBrush(Color.FromArgb(205,0,0,0)))g.FillRectangle(b,0,0,ClientSize.Width,ClientSize.Height);
                using(Font f=new Font("Segoe UI",26,FontStyle.Bold))g.DrawString("FIM DE JOGO",f,Brushes.OrangeRed,ClientSize.Width/2-130,ClientSize.Height/2-45);}
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        cancel.Cancel();timer.Stop();
        try{if(socket!=null&&socket.State==WebSocketState.Open)socket.CloseAsync(WebSocketCloseStatus.NormalClosure,"Bye",CancellationToken.None).Wait(500);}catch{}
        base.OnFormClosing(e);
    }
}