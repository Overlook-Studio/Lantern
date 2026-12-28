using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Runtime.InteropServices;
using System.Windows.Controls.Primitives;
using System.Threading;
using Forms=System.Windows.Forms;

partial class Program {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int value,int size);
 static string log;
 [STAThread] public static void Main(string[] args){
  Glass.RoInitialize(0);
  if(args.Length==2&&args[0]=="--test"){Probe.Run(args[1]);return;}
  if(args.Length==2&&args[0]=="--verify")log=args[1];
  using(var mutex=new Mutex(true,log==null?"Local\\LanternSDR-202612":null,out bool first)){
   if(!first){Forms.MessageBox.Show("Lantern is already open. Look for its amber icon in the system tray.");return;}
   try{new Application();var ui=new Program();Application.Current.Run(ui.win);}
   catch(Exception e){if(log!=null)File.WriteAllText(log+".error",e.ToString());else Forms.MessageBox.Show(e.ToString(),"Lantern");}
  }
 }
 Window win;
 T Get<T>(string n) where T:class =>(T)win.FindName(n);
 static SolidColorBrush B(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
 Brush gold=B("#FFC183"),dim=B("#27272B"),ink=B("#211A14"),pale=B("#F4F0EC");
 Look look; Cube cube;Forms.Screen display;
 bool live,hot;int tab;IntPtr handle;
 Forms.NotifyIcon tray;
 DispatcherTimer clock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(12)};
 Button power,monitor;
 Button[] cards=new Button[8],tabs=new Button[3];
 string code;
 void Safe(Action a){try{a();}catch(Exception e){if(log!=null)throw;MessageBox.Show(win,e.Message,"Lantern",MessageBoxButton.OK,MessageBoxImage.Warning);}}
 Button Btn(string title,Action a){
  var b=new Button{Content=title,VerticalContentAlignment=VerticalAlignment.Center};b.Click+=(o,e)=>Safe(a);return b;
 }
 void On(string name,Action a){Get<Button>(name).Click+=(o,e)=>Safe(a);}
 public Program(){
  using(var stream=Glass.Resource("panel"))win=(Window)XamlReader.Load(stream);
  var icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
  Get<Image>("Logo").Source=win.Icon=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
  win.MaxHeight=SystemParameters.WorkArea.Height;
  power=Get<Button>("Power");monitor=Get<Button>("Display");
  for(int j=0;j<8;j++){
   int i=j;var b=cards[i]=Btn("",()=>Choose(Look.Preset(i)));
   b.Padding=new Thickness(0);b.Margin=new Thickness(4);b.BorderThickness=new Thickness(2);
   b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.VerticalContentAlignment=VerticalAlignment.Stretch;
   var pic=new Border{CornerRadius=new CornerRadius(5),Background=new ImageBrush(Cards.Paint(i)){Stretch=Stretch.UniformToFill}};
   pic.Child=new TextBlock{Text=Look.Names[i],FontSize=14,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(10,0,0,8),Foreground=Brushes.White};
   b.Content=pic;System.Windows.Automation.AutomationProperties.SetName(b,Look.Names[i]);Get<UniformGrid>("Cards").Children.Add(b);
  }
  for(int j=0;j<3;j++){
   int i=j;var b=tabs[i]=Btn(new[]{"Film","Color","Shaders"}[i],()=>{tab=i;Refresh();});
   b.Margin=new Thickness(2,0,2,0);Get<UniformGrid>("Tabs").Children.Add(b);
  }
  On("Create",()=>Studio(false));
  On("Neutral",()=>Choose(Look.Preset(-1)));On("Power",Toggle);On("LoadLut",()=>Browse(false));
  On("ClearLut",()=>SetFile(null,false));On("Save",Save);On("Saved",Saved);
  On("Display",()=>{
   var menu=new ContextMenu();
   foreach(var d in Screens()){
    var item=new MenuItem{Header=Label(d),IsChecked=d.DeviceName==display.DeviceName};
    item.Click+=(o,e)=>Safe(()=>{bool was=live;Off();display=d;State();if(was)Toggle();});
    menu.Items.Add(item);
   }Popup(menu,monitor);
  });
  win.Drop+=(o,e)=>Safe(()=>{
   string path=(e.Data.GetData(DataFormats.FileDrop) as string[])?.FirstOrDefault();
   if(path==null)return;
   string ext=Path.GetExtension(path).ToLowerInvariant();
   if(ext==".cube")SetFile(path,false);else if(ext==".hlsl")SetFile(path,true);else throw new Exception("Drop a .cube or .hlsl file.");
  });
  display=Forms.Screen.PrimaryScreen;
  Choose(Look.Preset(0));
  clock.Tick+=(o,e)=>{
   try{Glass.Check(Glass.Render(look.P,IntPtr.Zero));if(Glass.Frames()>0&&power.Tag==null){power.Tag=true;State();}}
   catch(Exception ex){Off();Status(ex.Message);}
  };
  win.SourceInitialized+=(o,e)=>{
   handle=new WindowInteropHelper(win).Handle;int yes=1;DwmSetWindowAttribute(handle,20,ref yes,4);
   hot=log==null&&Glass.RegisterHotKey(handle,41,0x4003,0x4c);
   Get<TextBlock>("Keys").Text=hot?"Ctrl + Alt + L    Toggle overlay":"Toggle via tray  •  Hotkey busy";
   HwndSource.FromHwnd(handle).AddHook(Messages);
  };
  tray=new Forms.NotifyIcon{Text="Lantern",Icon=icon,Visible=true};
  var cm=new Forms.ContextMenuStrip();
  cm.Items.Add("Open Lantern",null,(o,e)=>Show());
  cm.Items.Add("Toggle overlay",null,(o,e)=>Safe(Toggle));
  cm.Items.Add("Exit",null,(o,e)=>win.Close());tray.ContextMenuStrip=cm;
  tray.DoubleClick+=(o,e)=>Show();
  win.StateChanged+=(o,e)=>{if(win.WindowState==WindowState.Minimized&&live)win.Hide();};
  win.Closed+=(o,e)=>{Off();if(hot)Glass.UnregisterHotKey(handle,41);tray.Visible=false;tray.Dispose();};
  win.ContentRendered+=(o,e)=>{if(log!=null)Verify();};
  State();
 }
 IntPtr Messages(IntPtr h,int m,IntPtr wp,IntPtr lp,ref bool handled){
  if(m==0x312&&wp.ToInt32()==41){handled=true;win.Dispatcher.BeginInvoke(new Action(()=>Safe(Toggle)));}
  if(m==0x7e||m==0x218&&wp.ToInt32()==4)win.Dispatcher.BeginInvoke(new Action(()=>{Off();display=Forms.Screen.PrimaryScreen;State();Status("Displays changed. Choose a screen to resume.");}));
  return IntPtr.Zero;
 }
 void Show(){win.Show();win.WindowState=WindowState.Normal;win.Activate();}
 Forms.Screen[] Screens()=>Forms.Screen.AllScreens.OrderBy(d=>d.Bounds.Left).ToArray();
 string Label(Forms.Screen d){
  var a=Screens();int i=Array.FindIndex(a,x=>x.DeviceName==d.DeviceName);
  string where=a.Length==3&&i>=0?new[]{"Left","Center","Right"}[i]:a.Length==2?(i==0?"Left":"Right"):"Display";
  return where+"   ·   "+d.DeviceName.Replace(@"\\.\DISPLAY","Display ")+"   ·   "+d.Bounds.Width+" × "+d.Bounds.Height;
 }
 void Status(string s){var t=Get<TextBlock>("Status");t.Text=s;t.ToolTip=s;}
 void State(){
  monitor.Content=Label(display)+"     ▾";
  power.Background=live?dim:gold;power.Foreground=live?pale:ink;power.BorderBrush=live?gold:dim;
  power.Content=live?"Turn off":"Turn on";
  Get<System.Windows.Shapes.Ellipse>("Light").Fill=live?gold:B("#888890");
  Status(live?(power.Tag==null?"Connecting…":"Live   ·   "+Label(display)):"Overlay off   ·   Choose a display and turn on");
 }
 void Off(){clock.Stop();Glass.Stop();live=false;power.Tag=null;State();}
 void Toggle(){
  if(live){Off();Show();return;}
  var r=display.Bounds;
  try{
   Glass.Check(Glass.Start(r.Left+r.Width/2,r.Top+r.Height/2,code));cube?.Apply();
   live=true;clock.Start();State();
  }catch{Off();throw;}
 }
 void Choose(Look next){
  Cube nextCube=String.IsNullOrEmpty(next.Lut)?null:(look!=null&&look.Lut==next.Lut?cube:Cube.Load(next.Lut));
  var nextCode=Glass.Code(next.Shader);
  if(live){
   if(code!=nextCode)Glass.Check(Glass.SetShader(nextCode));
   try{if(nextCube==null)Glass.Check(Glass.SetCube(null,0));else nextCube.Apply();}catch{Off();throw;}
  }
  code=nextCode;cube=nextCube;look=next;Refresh();
 }
 void SetFile(string path,bool shader){
  var next=new Look{Name=look.Name,Lut=look.Lut,Shader=look.Shader,P=(float[])look.P.Clone()};
  if(shader){next.Shader=path;next.P[21]=1;tab=2;}
  else{next.Lut=path;next.P[1]=1;tab=1;}
  if(path!=null)next.Name=Path.GetFileNameWithoutExtension(path);
  Choose(next);
 }
 void Browse(bool shader){
  var dlg=new Microsoft.Win32.OpenFileDialog{Filter=shader?"Lantern shader|*.hlsl":"3D color lookup table|*.cube",InitialDirectory=Path.Combine(Glass.root,shader?"Shaders":"Looks")};
  if(dlg.ShowDialog(win)==true)SetFile(dlg.FileName,shader);
 }
 void Popup(ContextMenu m,Button b){m.PlacementTarget=b;m.Placement=PlacementMode.Bottom;m.IsOpen=true;}
 void Saved(){
  var m=new ContextMenu();
  if(Directory.Exists(Look.Folder))foreach(var f in Directory.GetFiles(Look.Folder,"*.xml")){
   var item=new MenuItem{Header=Path.GetFileNameWithoutExtension(f)};
   item.Click+=(o,e)=>Safe(()=>Choose(Look.Load(f)));m.Items.Add(item);
  }
  if(m.Items.Count==0)m.Items.Add(new MenuItem{Header="Use Save look to add a preset",IsEnabled=false});
  Popup(m,Get<Button>("Saved"));
 }
 void Save(){
  var dlg=new Window{Title="Save look",Width=340,Height=163,Owner=win,Background=dim,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var group=new StackPanel{Margin=new Thickness(16)};
  var text=new TextBox{Text=look.Name,MaxLength=40,Padding=new Thickness(6),FontSize=15};
  var ok=Btn("Save",()=>dlg.DialogResult=true);ok.IsDefault=true;ok.Margin=new Thickness(0,12,0,0);ok.Background=gold;
  group.Children.Add(text);group.Children.Add(ok);dlg.Content=group;dlg.Loaded+=(o,e)=>{text.Focus();text.SelectAll();};
  if(dlg.ShowDialog()!=true)return;
  var name=text.Text.Trim();
  if(File.Exists(Look.PathFor(name))&&MessageBox.Show(win,"Replace this saved look?","Lantern",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  look.Save(name);Refresh();Status("Saved to My looks   ·   "+name);
 }
 void Refresh(){
  Get<TextBlock>("TitleText").Text=look.Name;
  Get<TextBlock>("LutName").Text=string.IsNullOrEmpty(look.Lut)?"Drop a .cube here":Path.GetFileName(look.Lut);
  Get<Button>("ClearLut").Visibility=cube==null?Visibility.Collapsed:Visibility.Visible;
  for(int i=0;i<8;i++)cards[i].BorderBrush=look.Name==Look.Names[i]?gold:Brushes.Transparent;
  for(int i=0;i<3;i++){tabs[i].Foreground=i==tab?gold:pale;tabs[i].Background=i==tab?B("#45362B"):dim;tabs[i].BorderBrush=i==tab?B("#765137"):dim;}
  var mix=Get<StackPanel>("Mix");mix.Children.Clear();mix.Children.Add(Row(0,38));
  var rows=Get<StackPanel>("Rows");rows.Children.Clear();
  if(tab==2){
   var wrap=new DockPanel{Height=35,Margin=new Thickness(0,0,0,4)};
   var open=Btn("Load",ShaderMenu);DockPanel.SetDock(open,Dock.Right);wrap.Children.Add(open);
   var edit=Btn(string.IsNullOrEmpty(look.Shader)?"+ New shader":"Edit shader",()=>Studio(true));
   edit.Margin=new Thickness(5,0,5,0);DockPanel.SetDock(edit,Dock.Right);wrap.Children.Add(edit);
   if(!string.IsNullOrEmpty(look.Shader)){var remove=Btn("×",()=>SetFile(null,true));DockPanel.SetDock(remove,Dock.Right);wrap.Children.Add(remove);}
   wrap.Children.Add(new TextBlock{Text=string.IsNullOrEmpty(look.Shader)?"Custom shader":Path.GetFileName(look.Shader),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis});
   rows.Children.Add(wrap);
  }
  int[] list=tab==0?new[]{11,12,13,14,15,10}:tab==1?new[]{1,2,3,4,5,6,7,8,9}:new[]{21,16,22,17,18,19,20};
  foreach(int k in list)rows.Children.Add(Row(k,tab==0?43:tab==1?30:33));
  Get<TextBlock>("Hint").Text=new[]{"Grain updates at 24 fps. Double-click a slider to reset it.","Drop an SDR .cube to replace the color grade.","Try a bundled shader or drop a Lantern .hlsl file."}[tab];
 }
 Grid Row(int i,int height,Look model=null,Action changed=null){
  var owner=model??look;
  var grid=new Grid{Height=height};
  foreach(var w in new[]{104,-1,46})grid.ColumnDefinitions.Add(new ColumnDefinition{Width=w<0?new GridLength(1,GridUnitType.Star):new GridLength(w)});
  var label=new TextBlock{Text=Look.Controls[i],VerticalAlignment=VerticalAlignment.Center};
  var val=new TextBlock{Foreground=gold,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};
  var s=new Slider{Minimum=i>=2&&i<=9?-100:0,Maximum=100,TickFrequency=1,IsSnapToTickEnabled=true,Value=Math.Round(owner.P[i]*100),VerticalAlignment=VerticalAlignment.Center};
  System.Windows.Automation.AutomationProperties.SetName(s,Look.Controls[i]);
  Action update=()=>{owner.P[i]=(float)(s.Value/100);val.Text=(s.Minimum<0&&s.Value>0?"+":"")+s.Value.ToString("0")+(s.Minimum==0?"%":"");};
  update();s.ValueChanged+=(o,e)=>{update();changed?.Invoke();};
  s.PreviewMouseDoubleClick+=(o,e)=>{s.Value=Look.Preset(-1).P[i]*100;e.Handled=true;};
  Grid.SetColumn(s,1);Grid.SetColumn(val,2);grid.Children.Add(label);grid.Children.Add(s);grid.Children.Add(val);
  if(i==1&&string.IsNullOrEmpty(owner.Lut)||i==21&&string.IsNullOrEmpty(owner.Shader)){grid.IsEnabled=false;grid.Opacity=.45;}
  return grid;
 }
 void Verify(){
  var target=log;log=null;
  try{
   for(int i=0;i<3;i++){
    tab=i;Refresh();win.UpdateLayout();var img=new System.Windows.Media.Imaging.RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);
    img.Render((Visual)win.Content);
    var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
    using(var f=File.Create(target+i+".png"))png.Save(f);
   }
   Look.TestRoot=Path.Combine(Path.GetTempPath(),"LanternTest-"+Guid.NewGuid().ToString("N"));
   Studio(false,target);
   var result=Look.Load(Look.PathFor("Studio test filter"));
   if(result.P[5]!=.43f||result.P[11]!=.35f)throw new Exception("Filter persistence failed");
   Studio(true,target);
   if(!File.Exists(look.Shader)||!File.ReadAllText(look.Shader).StartsWith("float3 Effect"))throw new Exception("Shader persistence failed");
   look.Save("Combined");
   Choose(Look.Load(Look.PathFor("Combined")));
   if(look.P[5]!=.43f||look.P[11]!=.35f||!File.Exists(look.Shader))throw new Exception("Combined look failed");
   File.WriteAllText(target,"PASS: filter slider persistence, shader compile, invalid shader rejection, saved combination, preview rendering");
  }catch(Exception e){File.WriteAllText(target+".error",e.ToString());}
  win.Close();
 }
}

