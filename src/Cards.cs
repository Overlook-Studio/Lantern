using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class Cards {
 // Small illustrated palette studies for the look picker.
 static readonly string[] palettes={
  "262032 ba6044 ffd580 784431 371f20 130f18",
  "553852 f88464 ffdf95 a74748 52243b 241431",
  "211b54 6852bb fa74ad 522a70 152252 080d29",
  "4e332b bc925e ffe6ab 9e714b 503229 201717",
  "303139 949395 ece9de 707076 343639 161719",
  "28485c 5da7af fbcf96 6c928b 264751 0e202a",
  "805071 f8a596 ffedba b07185 644460 362941",
  "271c4b b74d80 fec783 63395d 252445 0b182c"
 };
 static double S(double x)=>Math.Max(0,Math.Min(1,x));
 static Color Mix(Color a,Color b,double v){
  v=S(v);return Color.FromRgb((byte)(a.R+(b.R-a.R)*v),(byte)(a.G+(b.G-a.G)*v),(byte)(a.B+(b.B-a.B)*v));
 }
 public static BitmapSource Paint(int id) {
  int W=300,H=200;
  var p=Array.ConvertAll(palettes[id].Split(' '),s=>(Color)ColorConverter.ConvertFromString("#"+s));
  var buf=new byte[W*H*4];var rng=new Random(id+32);
  double sx=new[]{.31,.66,.69,.44,.65,.33,.51,.32}[id],sy=.34+.04*Math.Cos(id);
  double[] peak=new double[W];
  for(int i=0;i<150;i++){
   int x=rng.Next(W);double top=(rng.NextDouble()*.23+.05)*(.23+Math.Pow(Math.Abs(2.0*x/W-1),2));
   for(int a=-6;a<=6;a++)if(x+a>=0&&x+a<W)peak[x+a]=Math.Max(peak[x+a],top*(1-Math.Abs(a)/7.0));
  }
  for(int X=0;X<W;X++)for(int Y=0;Y<H;Y++){
   double x=(double)X/W,y=(double)Y/H,dx=x-sx,dy=y-sy;
   double dist=Math.Sqrt(dx*dx*2.25+dy*dy);
   double mist=.035*Math.Sin(x*7+y*35)+.013*Math.Cos(x*22+y*64);
   Color c=Mix(p[0],p[1],(y+mist)*2.35);
   c=Mix(c,p[2],Math.Exp(-dist*3.4)+.26*y);
   if(dist<.098)c=Mix(p[2],Colors.White,.56);
   if(id==2&&dist>.11&&rng.NextDouble()<.006)c=p[2];
   for(int layer=0;layer<3;layer++){
    double u=x*6+id*2+layer*7;
    double edge=.46+layer*.121-.15*Math.Abs(dx)+.066*Math.Sin(u)+.04*Math.Sin(u*2.1)+.02*Math.Sin(u*6.4)+.01*Math.Cos(75*u);
    if(y>edge)c=Mix(p[3],p[4],layer*.38-.18*Math.Exp(-Math.Abs(dx)*7));
   }
   if(id==0||id==2){
    double tower=(id==0?.68:.28);
    for(int j=-2;j<=2;j++){
     double delta=Math.Abs(x-tower-j*.036),height=.30+Math.Abs(j)*.062+(j==1?.06:0);
     if(delta<.015&&y>height+delta*6&&y<.61)c=(delta<.003&&Math.Abs(y-height-.136)<.013)?p[2]:p[4];
    }
   }
   if(y>.635){
    double ripple=rng.NextDouble()*.22+.13*Math.Sin(y*342+.9*Math.Cos(45*x));
    c=Mix(p[4],p[1],.67-(y-.63)*1.6+ripple);
    c=Mix(c,p[2],Math.Exp(-Math.Abs(dx)*16)*(.72+ripple*2));
   }
   if(y>.80-.30*Math.Abs(x-.5)+.07*Math.Sin(x*7+id)-peak[X])c=p[5];
   double grain=rng.NextDouble()*15-7.5;
   if(id==7&&Y%5<2)grain-=24;
   double opacity=1-.68*S((y-.56)*2.5);
   int k=(Y*W+X)*4;
   foreach(byte b in new[]{c.B,c.G,c.R})buf[k++]=(byte)(S((b*opacity+grain)/255)*255);
   buf[k]=255;
  }
  var img=BitmapSource.Create(W,H,96,96,PixelFormats.Bgra32,null,buf,W*4);img.Freeze();return img;
 }
}
