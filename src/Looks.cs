using System;
using System.IO;
using System.Xml.Serialization;
using System.Linq;
public class Look {
 public string Name;
 public float[] P;
 public string Lut,Shader;
 public static readonly string[] Names={"First Year","Golden Hour","Tokyo Night","Sepia","Silver","Coast","Pastel","VHS"};
 public static readonly string[] Controls={"Strength","LUT mix","Exposure","Contrast","Saturation","Warmth","Tint","Shadows","Midtones","Highlights","Vignette","Grain","Grain size","Bloom","Halation","Soft focus","Sepia","Color fringe","CRT lines","Tape wobble","Pixel size","Shader mix","Monochrome","Reserved"};
 public static Look Preset(int i) {
  var p=new float[24];p[0]=p[1]=p[21]=1;p[12]=.25f;
  switch(i){
   case 0:p[11]=.34f;p[12]=.28f;p[13]=.16f;p[14]=.24f;p[15]=.095f;p[10]=.23f;break;
   case 1:p[5]=.43f;p[8]=.11f;p[4]=.13f;p[13]=.26f;p[14]=.38f;p[11]=.16f;p[10]=.24f;break;
   case 2:p[5]=-.48f;p[6]=.45f;p[3]=.3f;p[4]=.34f;p[13]=.42f;p[17]=.11f;p[10]=.32f;break;
   case 3:p[16]=.95f;p[11]=.46f;p[7]=.14f;p[10]=.46f;p[15]=.16f;break;
   case 4:p[22]=1;p[3]=.29f;p[11]=.45f;p[10]=.28f;p[14]=.07f;break;
   case 5:p[4]=-.13f;p[5]=-.24f;p[6]=-.28f;p[7]=.19f;p[3]=.16f;p[10]=.15f;p[11]=.12f;break;
   case 6:p[3]=-.28f;p[5]=.16f;p[6]=.23f;p[7]=.17f;p[13]=.26f;p[15]=.22f;p[11]=.12f;break;
   case 7:p[4]=.24f;p[6]=.19f;p[18]=.48f;p[19]=.43f;p[17]=.28f;p[10]=.45f;p[11]=.38f;p[12]=.38f;p[15]=.28f;break;
  }
  return new Look{Name=i<0?"Original":Names[i],Lut=i==0?Glass.First:null,P=p};
 }
 internal static string TestRoot;
 public static string Folder=>Path.Combine(TestRoot??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lantern"),"Looks");
 public static string PathFor(string name) {
  if(string.IsNullOrWhiteSpace(name)||name.Length>40||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.Trim('.',' ').Length==0)throw new Exception("Enter a valid look name, up to 40 characters.");
  return Path.Combine(Folder,name+".xml");
 }
 public void Save(string name) {
  var file=PathFor(name);Directory.CreateDirectory(Folder);
  string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  var copy=(Look)MemberwiseClone();copy.Name=name;
  if(copy.Lut==Glass.First)copy.Lut="@First Year";
  using(var stream=File.Create(tmp))new XmlSerializer(typeof(Look)).Serialize(stream,copy);
  if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
  Name=name;
 }
 public static Look Load(string path){
  using(var stream=File.OpenRead(path)){
   var v=(Look)new XmlSerializer(typeof(Look)).Deserialize(stream);
   if(v.P==null||v.P.Length!=24||v.P.Where((a,i)=>float.IsNaN(a)||a>1||a<((i>=2&&i<=9)?-1:0)).Any())throw new Exception("Invalid look settings.");
   if(v.Lut=="@First Year")v.Lut=Glass.First;
   return v;
  }
 }
}
