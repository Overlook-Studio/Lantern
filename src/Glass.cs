using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Linq;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;

static class Glass {
 [DllImport("Glass.dll")] public static extern int PreviewStart(string code,byte[] source,int width,int height);
 [DllImport("Glass.dll")] public static extern int PreviewShader(string code);
 [DllImport("Glass.dll")] public static extern int PreviewCube(float[] data,int n);
 [DllImport("Glass.dll")] public static extern int PreviewFrame(float[] settings,[Out]byte[] pixels);
 [DllImport("Glass.dll")] public static extern void PreviewClose();
 [DllImport("Glass.dll")] public static extern int Start(int x,int y,string code);
 [DllImport("Glass.dll")] public static extern void Stop();
 [DllImport("Glass.dll")] public static extern int Render(float[] controls,IntPtr sample);
 [DllImport("Glass.dll")] public static extern int Frames();
 [DllImport("Glass.dll")] public static extern int SetCube(float[] data,int n);
 [DllImport("Glass.dll")] public static extern int SetShader(string code);
 [DllImport("Glass.dll")] static extern IntPtr ErrorText();
 [DllImport("combase.dll")] public static extern int RoInitialize(int type);
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window,int id,uint mod,uint key);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window,int id);
 [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int ht,uint flags);
 public static string root=AppDomain.CurrentDomain.BaseDirectory;
 public static Stream Resource(string name)=>Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
 public static string Code(string effect){
  string fragment="float3 Effect(float3 c,float2 uv,float seconds){return c;}";
  if(!String.IsNullOrEmpty(effect)){
   if(new FileInfo(effect).Length>65536)throw new Exception("Shader exceeds 64 KB.");
   fragment=File.ReadAllText(effect);
  }
  return Combine(fragment);
 }
 public static string Combine(string fragment){
  if(fragment.IndexOf('\0')>=0||Encoding.UTF8.GetByteCount(fragment)>65536)throw new InvalidDataException("Use an HLSL file under 64 KB without null characters.");
  using(var s=new StreamReader(Resource("grade")))return s.ReadToEnd().Replace("// INSERT_EFFECT","#line 1 \"Shader\"\n"+fragment+"\n#line 1 \"Lantern\"");
 }
 public static void Check(int ok){if(ok==0)throw new Exception(Marshal.PtrToStringUni(ErrorText()));}
 public static string First=>Path.Combine(root,"Looks","First Year.cube");
}
class Cube {
 public int N;
 public float[] data;
 static float Number(string s){
  float f;
  if(!float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out f)||float.IsInfinity(f)||float.IsNaN(f)||Math.Abs(f)>65504) throw new InvalidDataException("Invalid LUT value.");
  return f;
 }
 public static Cube Load(string file){
  if(new FileInfo(file).Length>140000000)throw new InvalidDataException("The LUT exceeds 140 MB.");
  return Read(File.ReadLines(file));
 }
 public static Cube Read(IEnumerable<string> lines) {
  Cube lut=new Cube(); int count=0;
  foreach(string row in lines) {
   string line=row.Split('#')[0].Trim();
   if(line==""||line.StartsWith("TITLE",StringComparison.OrdinalIgnoreCase))continue;
   string[] a=line.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
   switch(a[0].ToUpperInvariant()){
    case "LUT_3D_SIZE":
     if(lut.data!=null||a.Length!=2||!int.TryParse(a[1],out lut.N)||lut.N<2||lut.N>129)throw new InvalidDataException("Expected one 3D LUT with size 2–129.");
     lut.data=new float[4*lut.N*lut.N*lut.N];continue;
    case "DOMAIN_MIN":case "DOMAIN_MAX":
     if(a.Length!=4||a.Skip(1).Any(x=>Number(x)!=(a[0].EndsWith("MIN",StringComparison.OrdinalIgnoreCase)?0:1)))throw new InvalidDataException("Use an SDR LUT with a 0–1 input range.");
     continue;
    case "LUT_3D_INPUT_RANGE":
     if(a.Length!=3||Number(a[1])!=0||Number(a[2])!=1)throw new InvalidDataException("Only 0–1 input range supported.");
     continue;
    case "LUT_1D_SIZE":throw new InvalidDataException("Use a 3D .cube without a 1D shaper.");
   }
   if(lut.data==null||a.Length!=3||count>=lut.data.Length)throw new InvalidDataException("Unexpected data in the .cube file.");
   foreach(var s in a)lut.data[count++]=Number(s);
   lut.data[count++]=1;
  }
  if(lut.data==null||count!=lut.data.Length)throw new InvalidDataException("Missing or incomplete 3D LUT.");
  return lut;
 }
 public void Apply(){Glass.Check(Glass.SetCube(data,N));}
}
static class Probe {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h,uint mode);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
 [DllImport("dwmapi.dll")] static extern int DwmFlush();
 public static void Run(string log) {
  Action<string> note=s=>File.AppendAllText(log,s+"\r\n");
  File.WriteAllText(log,"Lantern GPU check\r\n");
  IntPtr sample=Marshal.AllocHGlobal(4);
  try {
   var cube=Cube.Load(Glass.First);
   if(cube.N!=33)throw new Exception("LUT size");
   try{Cube.Read(new[]{"LUT_3D_SIZE 2","0 0 0"});throw new Exception("Bad LUT accepted");}catch(InvalidDataException){}
   note("33 cube parsed, truncated file rejected");
   foreach(var scr in Screen.AllScreens.OrderBy(x=>x.Primary)){
    var r=scr.Bounds;var c=new Point(r.Left+r.Width/2,r.Top+r.Height/2);
    note(scr.DeviceName+" "+r);
    using(var patch=new Form{StartPosition=FormStartPosition.Manual,FormBorderStyle=FormBorderStyle.None,TopMost=true,ShowInTaskbar=false,BackColor=Color.FromArgb(128,128,128),Bounds=new Rectangle(c.X-95,c.Y-95,190,190)}){
     patch.Show();Application.DoEvents();DwmFlush();
     var effect=Glass.Code(null);
     Glass.Check(Glass.Start(c.X,c.Y,effect));
     var p=new float[24];p[0]=p[1]=1;
     Func<Color> draw=()=>{Application.DoEvents();Glass.Check(Glass.Render(p,sample));return Color.FromArgb(Marshal.ReadInt32(sample));};
     var until=DateTime.UtcNow.AddSeconds(4);
     while(Glass.Frames()==0&&DateTime.UtcNow<until){draw();Thread.Sleep(16);}
     var neutral=draw();
     note("Neutral "+neutral);
     if(Math.Abs(neutral.R-128)>3||Math.Abs(neutral.B-128)>3)throw new Exception("No neutral patch");
     cube.Apply();var warm=draw();
     note("First Year "+warm);
     if(warm.R<warm.B+17)throw new Exception("Warm grade missing");
     for(int j=0;j<7;j++){patch.BackColor=Color.FromArgb(128,j%2==0?129:128,128);Thread.Sleep(30);draw();}
     if(Glass.Frames()<3||Math.Abs(draw().R-warm.R)>4)throw new Exception("Capture recursion or no refresh");
     note("Fresh frames "+Glass.Frames());
     var hwnd=FindWindow("LanternGlass",null);
     if(hwnd==IntPtr.Zero||WindowFromPoint(c)!=patch.Handle)throw new Exception("Hit test failed");
     note("Click through OK");
     if(!scr.Primary){
      foreach(string file in Directory.GetFiles(Path.Combine(Glass.root,"Shaders"),"*.hlsl")){
       Glass.Check(Glass.SetShader(Glass.Code(file)));p[21]=1;draw();note(Path.GetFileName(file)+" compiled");
      }
      Glass.Check(Glass.SetShader(effect));p[21]=0;
      p[11]=.55f;p[12]=.29f;var values=new HashSet<int>();
      for(int i=0;i<7;i++){Thread.Sleep(43);values.Add(draw().R);}
      if(values.Count<2)throw new Exception("Static grain");
      note("Animated grain OK");p[11]=0;
     }
     p[0]=0;if(Math.Abs(draw().R-128)>3)throw new Exception("Zero mix");p[0]=1;
     draw();DwmFlush();
     // Stop rendering before making the synthetic patch visible to the test readback.
     if(!SetWindowDisplayAffinity(hwnd,0))throw new Exception("Readback unavailable");
     DwmFlush();Thread.Sleep(70);
     using(var bmp=new Bitmap(1,1))using(var g=Graphics.FromImage(bmp)){
      g.CopyFromScreen(c,Point.Empty,bmp.Size,CopyPixelOperation.SourceCopy);
      Color real=bmp.GetPixel(0,0);note("Composited patch "+real);
      if(Math.Abs(real.R-warm.R)>5||Math.Abs(real.B-warm.B)>5)throw new Exception("Presentation mismatch");
     }
     Glass.Stop();patch.Close();
    }
   }
   note("PASS");
  }catch(Exception ex){note("FAIL "+ex);}
  finally{Glass.Stop();Marshal.FreeHGlobal(sample);}
 }
}


