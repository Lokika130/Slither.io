using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main() { Application.EnableVisualStyles(); Application.Run(new Game()); }
}

class Segment { public float X, Y; public Segment(float x,float y){X=x;Y=y;} }
class Snake
{
    public List<Segment> Body = new List<Segment>();
    public Color Color; public float Angle; public bool Alive=true; public bool Player; public string Name; public int FoodEaten=0;
    public Snake(float x,float y,Color c,bool player,string name)
    { Color=c; Player=player; Name=name; Angle=0; for(int i=0;i<18;i++) Body.Add(new Segment(x-i*8,y)); }
}
class Food { public float X,Y; public Color C; public Food(float x,float y,Color c){X=x;Y=y;C=c;} }

class Game : Form
{
    const int WORLD=4200;
    readonly Timer timer=new Timer(); readonly Random rng=new Random();
    readonly List<Snake> snakes=new List<Snake>(); readonly List<Food> foods=new List<Food>();
    Snake player; string playerName = ""; Point mouse; bool gameOver=false; bool boosting=false; float camX,camY; int score=0;
    readonly Color[] palette={Color.DeepSkyBlue,Color.HotPink,Color.LimeGreen,Color.Gold,Color.MediumPurple,Color.OrangeRed,Color.Cyan};
    public Game()
    {
        Text="NEXUS SLITHER.IO"; ClientSize=new Size(1000,700); MinimumSize=new Size(700,500); BackColor=Color.FromArgb(12,16,25); DoubleBuffered=true; KeyPreview=true;
        playerName=AskPlayerName(); StartGame(); timer.Interval=16; timer.Tick+=Tick; timer.Start(); MouseMove+=(s,e)=>mouse=e.Location; MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)boosting=true; if(gameOver)StartGame();}; MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left)boosting=false;}; KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Space)boosting=true; if(e.KeyCode==Keys.R&&gameOver)StartGame(); if(e.KeyCode>=Keys.D1&&e.KeyCode<=Keys.D7)player.Color=palette[(int)e.KeyCode-(int)Keys.D1];}; KeyUp+=(s,e)=>{if(e.KeyCode==Keys.Space)boosting=false;};
    }
    string AskPlayerName()
    {
        using(Form dialog=new Form())
        {
            dialog.Text="NEXUS SLITHER - Nome do jogador";
            dialog.ClientSize=new Size(340,120);
            dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
            dialog.StartPosition=FormStartPosition.CenterScreen;
            dialog.MaximizeBox=false; dialog.MinimizeBox=false;
            Label label=new Label(); label.Text="Digite seu nome:"; label.SetBounds(12,12,300,20);
            TextBox box=new TextBox(); box.SetBounds(12,38,310,24); box.MaxLength=16; box.Text="JOGADOR";
            Button ok=new Button(); ok.Text="Jogar"; ok.SetBounds(235,72,87,28); ok.DialogResult=DialogResult.OK;
            dialog.Controls.Add(label); dialog.Controls.Add(box); dialog.Controls.Add(ok); dialog.AcceptButton=ok;
            return dialog.ShowDialog()==DialogResult.OK && !String.IsNullOrWhiteSpace(box.Text) ? box.Text.Trim() : "JOGADOR";
        }
    }
    void StartGame()
    {
        snakes.Clear(); foods.Clear(); score=0; gameOver=false;
        player=new Snake(WORLD/2,WORLD/2,Color.FromArgb(40,190,255),true,playerName); snakes.Add(player);
        for(int i=0;i<9;i++) snakes.Add(new Snake(rng.Next(300,WORLD-300),rng.Next(300,WORLD-300),palette[i%palette.Length],false,"BOT "+(i+1)));
        for(int i=0;i<650;i++) AddFood();
    }
    void AddFood(){foods.Add(new Food(rng.Next(80,WORLD-80),rng.Next(80,WORLD-80),palette[rng.Next(palette.Length)]));}
    void Tick(object sender,EventArgs e)
    {
        if(gameOver){Invalidate();return;}
        foreach(Snake s in snakes)
        {
            if(!s.Alive)continue;
            Segment h=s.Body[0];
            if(s.Player){float wx=mouse.X-ClientSize.Width/2f+camX, wy=mouse.Y-ClientSize.Height/2f+camY; s.Angle=(float)Math.Atan2(wy-h.Y,wx-h.X);}
            else { if(rng.NextDouble()<0.035) s.Angle+=(float)(rng.NextDouble()-0.5)*1.4f; Food target=NearestFood(h.X,h.Y); if(target!=null){float a=(float)Math.Atan2(target.Y-h.Y,target.X-h.X); float d=Wrap(a-s.Angle); s.Angle+=Math.Max(-0.07f,Math.Min(0.07f,d));} }
            float speed=boosting&&s.Player&&s.Body.Count>18?3.8f:2.65f;
            float nx=h.X+(float)Math.Cos(s.Angle)*speed, ny=h.Y+(float)Math.Sin(s.Angle)*speed;
            if(nx<25||ny<25||nx>WORLD-25||ny>WORLD-25){if(s.Player){Die(s);}else{s.Angle+=2.4f;nx=h.X+(float)Math.Cos(s.Angle)*speed;ny=h.Y+(float)Math.Sin(s.Angle)*speed;}}
            s.Body.Insert(0,new Segment(nx,ny));
            int targetLength=18+s.FoodEaten/3; // precisa comer 3 comidas para crescer 1 segmento
            if(s.Body.Count>targetLength)s.Body.RemoveAt(s.Body.Count-1);
            if(s.Player&&boosting&&s.Body.Count>18){s.Body.RemoveAt(s.Body.Count-1);if(rng.NextDouble()<0.12)foods.Add(new Food(h.X,h.Y,s.Color));}
            for(int i=foods.Count-1;i>=0;i--){Food f=foods[i];float dx=nx-f.X,dy=ny-f.Y;if(dx*dx+dy*dy<150){foods.RemoveAt(i);s.FoodEaten++;if(s.Player)score++;if(foods.Count<800)AddFood();}}
        }
        // Colisao: a cobra que bate no corpo de outra e eliminada. A propria cobra nao colide consigo mesma.
        foreach(Snake s in snakes){if(!s.Alive)continue;Segment h=s.Body[0];foreach(Snake other in snakes){if(!other.Alive||other==s)continue;for(int j=3;j<other.Body.Count;j++){float dx=h.X-other.Body[j].X,dy=h.Y-other.Body[j].Y;if(dx*dx+dy*dy<100){Die(s);break;}}if(!s.Alive)break;}}
        foreach(Snake s in snakes) if(!s.Player&&s.Alive&&s.Body.Count>2){Segment h=s.Body[0];if(h.X<30||h.Y<30||h.X>WORLD-30||h.Y>WORLD-30)Die(s);}
        if(!player.Alive)gameOver=true;
        snakes.RemoveAll(s=>!s.Player&&!s.Alive);
        while(snakes.Count<10)snakes.Add(new Snake(rng.Next(300,WORLD-300),rng.Next(300,WORLD-300),palette[rng.Next(palette.Length)],false,"BOT"));
        camX=player.Body[0].X;camY=player.Body[0].Y;Invalidate();
    }
    void Die(Snake s){if(!s.Alive)return;s.Alive=false;for(int i=0;i<s.Body.Count;i+=2){Segment p=s.Body[i];foods.Add(new Food(p.X,p.Y,s.Color));}}
    Food NearestFood(float x,float y){Food best=null;float bd=10000000;foreach(Food f in foods){float dx=f.X-x,dy=f.Y-y,d=dx*dx+dy*dy;if(d<bd){bd=d;best=f;}}return best;}
    float Wrap(float a){while(a>(float)Math.PI)a-=6.283185f;while(a<-(float)Math.PI)a+=6.283185f;return a;}
    int PlayerRank()
    {
        int rank=1;
        foreach(Snake s in snakes) if(s.Alive && s!=player && s.Body.Count>player.Body.Count) rank++;
        return rank;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(12,16,25));
        g.TranslateTransform(ClientSize.Width/2f-camX,ClientSize.Height/2f-camY);
        using(Pen grid=new Pen(Color.FromArgb(25,75,90,110),1)){for(int x=0;x<=WORLD;x+=100)g.DrawLine(grid,x,0,x,WORLD);for(int y=0;y<=WORLD;y+=100)g.DrawLine(grid,0,y,WORLD,y);}
        using(Pen edge=new Pen(Color.FromArgb(80,255,90,90),8))g.DrawRectangle(edge,0,0,WORLD,WORLD);
        foreach(Food f in foods){using(Brush b=new SolidBrush(f.C))g.FillEllipse(b,f.X-4,f.Y-4,8,8);}
        foreach(Snake s in snakes){if(!s.Alive)continue;for(int i=s.Body.Count-1;i>=0;i--){Segment p=s.Body[i];float r=i==0?11:9;using(Brush b=new SolidBrush(s.Color))g.FillEllipse(b,p.X-r,p.Y-r,r*2,r*2);if(i==0){using(Brush eye= new SolidBrush(Color.White)){g.FillEllipse(eye,p.X-5,p.Y-4,4,4);g.FillEllipse(eye,p.X+2,p.Y-4,4,4);}}}}
        g.ResetTransform();
        using(Font f=new Font("Segoe UI",16,FontStyle.Bold))g.DrawString("NEXUS SLITHER.IO",f,Brushes.White,15,12);
        using(Font f=new Font("Segoe UI",12,FontStyle.Bold))g.DrawString("Jogador: "+player.Name+"   |   Tamanho: "+player.Body.Count+"   |   Comidas: "+score+"   |   Posição: #"+PlayerRank(),f,Brushes.LightCyan,17,42);
        using(Font f=new Font("Segoe UI",10))g.DrawString("Mouse: mover   |   Clique/ESPAÇO: acelerar   |   Teclas 1-7: trocar skin",f,Brushes.Gainsboro,17,ClientSize.Height-28);
        if(gameOver){using(Brush b=new SolidBrush(Color.FromArgb(205,0,0,0)))g.FillRectangle(b,0,0,ClientSize.Width,ClientSize.Height);using(Font f=new Font("Segoe UI",34,FontStyle.Bold))g.DrawString("FIM DE JOGO",f,Brushes.OrangeRed,ClientSize.Width/2-150,ClientSize.Height/2-65);using(Font f=new Font("Segoe UI",16))g.DrawString("Comidas: "+score+"   |   Clique para jogar novamente",f,Brushes.White,ClientSize.Width/2-190,ClientSize.Height/2+5);}
    }
}
