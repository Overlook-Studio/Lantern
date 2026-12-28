using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class Program {
 static string Library=>Path.Combine(Path.GetDirectoryName(Look.Folder),"Shaders");
 static string ShaderPath(string name){
  Look.PathFor(name);
  return Path.Combine(Library,name+".hlsl");
 }
 static string[] Shaders(string dir)=>Directory.Exists(dir)?Directory.GetFiles(dir,"*.hlsl").OrderBy(Path.GetFileName).ToArray():new string[0];
 void ShaderMenu(){
  var menu=new ContextMenu();
  foreach(var f in Shaders(Library).Concat(Shaders(Path.Combine(Glass.root,"Shaders")))){
   var item=new MenuItem{Header=Path.GetFileNameWithoutExtension(f),ToolTip=f};
   item.Click+=(o,e)=>Safe(()=>SetFile(f,true));menu.Items.Add(item);
  }
  if(menu.Items.Count>0)menu.Items.Add(new Separator());
  var browse=new MenuItem{Header="Browse files…"};
  browse.Click+=(o,e)=>Safe(()=>Browse(true));menu.Items.Add(browse);
  menu.IsOpen=true;
 }
 static void StoreShader(string path,string source){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(tmp,source,new UTF8Encoding(false));
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 const string Starter=@"float3 Effect(float3 c, float2 uv, float seconds)
{
    // Tint highlights and cool the shadows.
    float light = smoothstep(0.1, 0.9, lum(c));
    float3 low = float3(0.81, 0.97, 1.08);
    float3 high = float3(1.12, 1.02, 0.87);
    return c * lerp(low, high, light);
}";
 static Look Copy(Look x)=>new Look{Name=x.Name,Shader=x.Shader,Lut=x.Lut,P=(float[])x.P.Clone()};
 void Studio(bool shader,string test=null){
  var draft=shader?Copy(look):Look.Preset(-1);
  var isEdit=shader&&!string.IsNullOrEmpty(look.Shader);
  string source=isEdit?File.ReadAllText(look.Shader):Starter;
  string candidate=shader?Glass.Combine(source):Glass.Code(null);
  var photo=new BitmapImage();
  using(var image=Glass.Resource("scene")){
   photo.BeginInit();photo.CacheOption=BitmapCacheOption.OnLoad;photo.StreamSource=image;photo.EndInit();
  }
  var initial=new FormatConvertedBitmap(photo,PixelFormats.Bgra32,null,0);
  int width=initial.PixelWidth,height=initial.PixelHeight;
  var pixels=new byte[width*height*4];
  initial.CopyPixels(pixels,width*4,0);
  var view=new WriteableBitmap(width,height,96,96,PixelFormats.Bgra32,null);
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(65)};
  var dialog=new Window{Owner=win,Icon=win.Icon,Title=shader?"Shader editor":"Filter studio",
   Width=830,Height=596,MaxHeight=SystemParameters.WorkArea.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   ResizeMode=ResizeMode.CanMinimize,Foreground=pale,Background=B("#19191C"),FontFamily=win.FontFamily,FontSize=14,
   UseLayoutRounding=true,Resources=win.Resources};
  dialog.SourceInitialized+=(o,e)=>{int yes=1;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(dialog).Handle,20,ref yes,4);};
  var body=new Grid{Margin=new Thickness(22,18,22,18)};
  dialog.Content=new ScrollViewer{Content=body,Background=dialog.Background,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(300)});
  body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(24)});
  body.ColumnDefinitions.Add(new ColumnDefinition());
  var left=new StackPanel();var right=new StackPanel();Grid.SetColumn(right,2);
  body.Children.Add(left);body.Children.Add(right);
  TextBlock Text(string value,int size=14)=>new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap};
  var heading=Text(shader?(isEdit?"Edit shader":"New shader"):"New filter",24);
  heading.FontWeight=FontWeights.SemiBold;left.Children.Add(heading);
  var preview=new Image{Source=view,Height=169,Width=300,Margin=new Thickness(0,16,0,10)};
  left.Children.Add(preview);
  var compare=Btn("Hold to compare",()=>{});compare.Height=34;
  compare.PreviewMouseLeftButtonDown+=(o,e)=>preview.Source=initial;
  compare.LostMouseCapture+=(o,e)=>preview.Source=view;
  compare.PreviewMouseLeftButtonUp+=(o,e)=>preview.Source=view;
  left.Children.Add(compare);
  var caption=Text(shader?"Shader name":"Filter name");caption.Margin=new Thickness(0,15,0,6);
  left.Children.Add(caption);
  var name=new TextBox{Text=isEdit?Path.GetFileNameWithoutExtension(look.Shader):shader?"Warm split":"My filter",MaxLength=40,Padding=new Thickness(9,6,9,6),
   Background=dim,Foreground=pale,BorderBrush=B("#55545B"),CaretBrush=pale};
  left.Children.Add(name);
  var info=Text(shader?"Preview uses a neutral image. Your shader runs after the color grade.":"Preview changes stay here until you save. Your current overlay keeps running.",13);
  info.Foreground=B("#C2BFC6");info.Margin=new Thickness(0,12,0,12);left.Children.Add(info);
  var buttons=new DockPanel();
  var cancel=Btn("Cancel",()=>dialog.Close());cancel.Margin=new Thickness(0,0,8,0);
  buttons.Children.Add(cancel);left.Children.Add(buttons);
  var status=Text("",13);status.Foreground=gold;
  var error=new ScrollViewer{Content=status,MaxHeight=77,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,8,0,0)};
  var editor=new TextBox{Text=source,AcceptsReturn=true,AcceptsTab=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
   HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new FontFamily("Consolas"),FontSize=14,
   Height=273,Background=B("#101013"),Foreground=B("#F2E6D9"),BorderBrush=B("#47464C"),CaretBrush=pale,Padding=new Thickness(10),Margin=new Thickness(0,12,0,10)};
  float[] neutral=Look.Preset(-1).P;
  void RenderPreview(){
   Glass.Check(Glass.PreviewFrame(shader?neutral:draft.P,pixels));
   view.WritePixels(new Int32Rect(0,0,width,height),pixels,width*4,0);
  }
  bool Compile(){
   try{
    var combined=Glass.Combine(editor.Text);
    Glass.Check(Glass.PreviewShader(combined));candidate=combined;
    RenderPreview();status.Text="Compiled  ·  Preview updated";timer.Start();return true;
   }catch(Exception ex){status.Text=ex.Message;return false;}
  }
  bool Confirm(string path)=>!File.Exists(path)||MessageBox.Show(dialog,"Replace "+Path.GetFileNameWithoutExtension(path)+" in your library?", "Lantern",MessageBoxButton.YesNo)==MessageBoxResult.Yes;
  void Finish(){
   try{
    var title=name.Text.Trim();
    if(shader){
     var path=ShaderPath(title);
     if(!Compile()||!Confirm(path))return;
     StoreShader(path,editor.Text);
     SetFile(path,true);
    }else{
     if(!Confirm(Look.PathFor(title)))return;
     draft.Save(title);Choose(draft);
    }
    Status(shader?"Saved in Shaders  ·  "+title:"Saved to My looks  ·  "+title);
    dialog.DialogResult=true;
   }catch(Exception ex){status.Text=ex.Message;}
  }
  var save=Btn("Save & use",Finish);save.Background=gold;save.Foreground=ink;save.Height=38;
  buttons.Children.Add(save);
  var sliders=new StackPanel();
  var sections=new UniformGrid{Rows=1,Height=36,Margin=new Thickness(0,12,0,4)};
  void Select(int index){
   foreach(Button b in sections.Children)b.Foreground=sections.Children.IndexOf(b)==index?gold:pale;
   sliders.Children.Clear();
   var ids=index==0?new[]{11,12,13,14,15,10}:index==1?new[]{2,3,4,5,6,7,8,9,1}:new[]{16,22,17,18,19,20,21};
   foreach(var i in ids)sliders.Children.Add(Row(i,index==1?33:40,draft));
  }
  void Base(bool current){
   draft=current?Copy(look):Look.Preset(-1);
   Glass.Check(Glass.PreviewShader(current?code:Glass.Code(null)));
   if(current&&cube!=null)Glass.Check(Glass.PreviewCube(cube.data,cube.N));else Glass.Check(Glass.PreviewCube(null,0));
   Select(0);status.Text=current?"Starting from "+look.Name+" with its LUT and shader.":"Starting from a neutral image.";
  }
  if(shader){
   var bar=new DockPanel();
   var templates=Btn("Templates  ▾",()=>{
    var m=new ContextMenu();
    void Add(string label,Func<string> src){
     var item=new MenuItem{Header=label};item.Click+=(o,e)=>Safe(()=>{
      if(editor.Text!=source&&MessageBox.Show(dialog,"Replace your editor text?","Lantern",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
      editor.Text=source=src();Compile();
     });m.Items.Add(item);
    }
    Add("Warm split",()=>Starter);
    Add("Blank",()=>"float3 Effect(float3 c, float2 uv, float seconds)\n{\n    return c;\n}");
    foreach(var file in Shaders(Path.Combine(Glass.root,"Shaders")))Add(Path.GetFileNameWithoutExtension(file),()=>File.ReadAllText(file));
    m.IsOpen=true;
   });
   DockPanel.SetDock(templates,Dock.Right);bar.Children.Add(templates);
   bar.Children.Add(Text("HLSL source",18));right.Children.Add(bar);right.Children.Add(editor);
   editor.TextChanged+=(o,e)=>status.Text="Changes pending. Compile to update the preview.";
   var note=Text("c is RGB, uv is position from 0 to 1, and seconds is elapsed time. Use readScreen(uv) to sample the original image.",13);
   note.Foreground=B("#BCB9C2");right.Children.Add(note);
   var compile=Btn("Compile preview    Ctrl + Enter",()=>Compile());compile.Margin=new Thickness(0,10,0,0);right.Children.Add(compile);
   dialog.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter&&System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.Control){Compile();e.Handled=true;}};
  }else{
   var bar=new DockPanel();var copy=Btn("Copy current",()=>Base(true));var clear=Btn("Start blank",()=>Base(false));
   copy.Margin=new Thickness(6,0,0,0);DockPanel.SetDock(copy,Dock.Right);DockPanel.SetDock(clear,Dock.Right);
   bar.Children.Add(copy);bar.Children.Add(clear);bar.Children.Add(Text("Adjustments",18));right.Children.Add(bar);
   foreach(var title in new[]{"Film","Color","Shaders"}){
    int k=sections.Children.Count;var b=Btn(title,()=>Select(k));b.Margin=new Thickness(0,0,4,0);sections.Children.Add(b);
   }
   right.Children.Add(sections);right.Children.Add(sliders);Select(0);
   status.Text="Start blank or copy the current look, including its LUT and shader.";
  }
  right.Children.Add(error);
  timer.Tick+=(o,e)=>{try{RenderPreview();}catch(Exception ex){timer.Stop();status.Text=ex.Message;}};
  try{
   Glass.Check(Glass.PreviewStart(Glass.Code(null),pixels,width,height));
   if(shader)Compile();else RenderPreview();
   timer.Start();
   if(test!=null)dialog.ContentRendered+=(o,e)=>{
    try{
     if(shader){
      editor.Text="invalid source";if(Compile())throw new Exception("Accepted invalid HLSL");
      editor.Text=Starter;if(!Compile())throw new Exception(status.Text);
     }else{
      Base(true);Base(false);Select(1);
      var slider=(Slider)((Grid)sliders.Children[3]).Children[1];
      slider.Value=43;if(draft.P[5]!=.43f)throw new Exception("Slider failed");
      Select(0);draft.P[11]=.35f;Select(0);
     }
     RenderPreview();dialog.UpdateLayout();Snapshot(dialog,test+(shader?"-shader.png":"-filter.png"));
     name.Text=shader?"Studio test shader":"Studio test filter";Finish();
     if(dialog.IsVisible)throw new Exception(status.Text);
    }catch(Exception ex){File.WriteAllText(test+".studio-error",ex.ToString());dialog.Close();}
   };
   dialog.ShowDialog();
  }finally{timer.Stop();Glass.PreviewClose();}
 }
 static void Snapshot(Window window,string file){
  var v=(FrameworkElement)window.Content;
  var img=new RenderTargetBitmap((int)v.ActualWidth,(int)v.ActualHeight,96,96,PixelFormats.Pbgra32);
  img.Render(v);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
  using(var f=File.Create(file))encoder.Save(f);
 }
}
