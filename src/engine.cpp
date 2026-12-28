#define NOMINMAX
#include <windows.h>
#include <d3d11.h>
#include <d3dcompiler.h>
#include <dxgi1_2.h>
#include <dcomp.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Graphics.Capture.h>
#include <winrt/Windows.Graphics.DirectX.Direct3D11.h>
#include <windows.graphics.capture.interop.h>
#include <windows.graphics.directx.direct3d11.interop.h>
#include <memory>
#include <string>
#include <cmath>
using namespace winrt;
using namespace winrt::Windows::Graphics::Capture;
using namespace winrt::Windows::Graphics::DirectX;
using namespace winrt::Windows::Graphics::DirectX::Direct3D11;

#define API extern "C" __declspec(dllexport)
static std::wstring message;
template<class F> int guarded(F action) noexcept {
 try { action(); return 1; }
 catch(hresult_error const& e) {message=e.message();}
 catch(...) {message=L"Graphics operation failed.";}
 return 0;
}
API const wchar_t* ErrorText(){return message.c_str();}
com_ptr<ID3DBlob> compile(std::string code, const char* entry, const char* model){
 com_ptr<ID3DBlob> b,e;
 auto hr=D3DCompile(code.data(),code.size(),"Lantern",nullptr,nullptr,entry,model,
                    D3DCOMPILE_ENABLE_STRICTNESS|D3DCOMPILE_OPTIMIZATION_LEVEL3,0,b.put(),e.put());
 if(FAILED(hr)&&e) throw hresult_error(hr,to_hstring((char*)e->GetBufferPointer()));
 check_hresult(hr);return b;
}
using namespace winrt::Windows::Graphics;
struct Engine {
 HWND hwnd=nullptr;
 int w=0,h=0;
 GraphicsCaptureItem item{nullptr};
 GraphicsCaptureSession session{nullptr};
 Direct3D11CaptureFramePool pool{nullptr};
 com_ptr<ID3D11Device> dev;
 com_ptr<ID3D11DeviceContext> ctx;
 com_ptr<IDXGISwapChain1> swap;
 com_ptr<IDCompositionDevice> comp;
 com_ptr<IDCompositionTarget> target;
 com_ptr<IDCompositionVisual> visual;
 com_ptr<ID3D11RenderTargetView> out;
 com_ptr<ID3D11Texture2D> frame;
 com_ptr<ID3D11ShaderResourceView> src,lut;
 com_ptr<ID3D11SamplerState> sampler;
 com_ptr<ID3D11PixelShader> ps;
 com_ptr<ID3D11VertexShader> vs;
 com_ptr<ID3D11Buffer> cb;
 bool ready=false;
 unsigned frames=0;
 int side=0;
 DWORD start=0;
 ~Engine(){
  if(hwnd) ShowWindow(hwnd,SW_HIDE);
  try { if(session)session.Close(); if(pool)pool.Close(); } catch(...){}
  if(hwnd)DestroyWindow(hwnd);
 }
 void shader(const char* code){
  auto b=compile(code,"PS","ps_5_0");
  com_ptr<ID3D11PixelShader> p;
  check_hresult(dev->CreatePixelShader(b->GetBufferPointer(),b->GetBufferSize(),nullptr,p.put()));
  ps=std::move(p);
 }
 void cube(float* data,int n){
  if(!n){lut=nullptr;side=0;return;}
  if(n<2||n>129||!data)throw hresult_invalid_argument();
  D3D11_TEXTURE3D_DESC d={UINT(n),UINT(n),UINT(n),1,DXGI_FORMAT_R32G32B32A32_FLOAT,D3D11_USAGE_IMMUTABLE,D3D11_BIND_SHADER_RESOURCE};
  D3D11_SUBRESOURCE_DATA s={data,UINT(16*n),UINT(16*n*n)};
  com_ptr<ID3D11Texture3D> t;
  check_hresult(dev->CreateTexture3D(&d,&s,t.put()));
  com_ptr<ID3D11ShaderResourceView> v;
  check_hresult(dev->CreateShaderResourceView(t.get(),nullptr,v.put()));
  lut=std::move(v);side=n;
 }
 void init(int x,int y,const char* code){
  if(!GraphicsCaptureSession::IsSupported()) throw hresult_error(E_FAIL,L"Windows screen capture is unavailable.");
  HMONITOR mon=MonitorFromPoint({x,y},MONITOR_DEFAULTTONULL);
  MONITORINFO mi={sizeof(mi)};
  if(!mon||!GetMonitorInfoW(mon,&mi)) throw hresult_error(E_FAIL,L"Display disconnected.");
  auto r=mi.rcMonitor; w=r.right-r.left;h=r.bottom-r.top;
  auto f=get_activation_factory<GraphicsCaptureItem,IGraphicsCaptureItemInterop>();
  check_hresult(f->CreateForMonitor(mon,guid_of<GraphicsCaptureItem>(),put_abi(item)));
  setup(code);
  attach(r);
 }
 void setup(const char* code){
  check_hresult(D3D11CreateDevice(nullptr,D3D_DRIVER_TYPE_HARDWARE,nullptr,D3D11_CREATE_DEVICE_BGRA_SUPPORT,
   nullptr,0,D3D11_SDK_VERSION,dev.put(),nullptr,ctx.put()));
  shader(code);
  auto v=compile(code,"VS","vs_5_0");
  check_hresult(dev->CreateVertexShader(v->GetBufferPointer(),v->GetBufferSize(),nullptr,vs.put()));
  D3D11_BUFFER_DESC bd={32*sizeof(float),D3D11_USAGE_DEFAULT,D3D11_BIND_CONSTANT_BUFFER};
  check_hresult(dev->CreateBuffer(&bd,nullptr,cb.put()));
  D3D11_SAMPLER_DESC sd={};sd.Filter=D3D11_FILTER_MIN_MAG_MIP_LINEAR;
  sd.AddressU=sd.AddressV=sd.AddressW=D3D11_TEXTURE_ADDRESS_CLAMP;sd.MaxLOD=D3D11_FLOAT32_MAX;
  sd.ComparisonFunc=D3D11_COMPARISON_NEVER;
  check_hresult(dev->CreateSamplerState(&sd,sampler.put()));
  D3D11_VIEWPORT vp={0,0,float(w),float(h),0,1};ctx->RSSetViewports(1,&vp);
  ctx->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
  ctx->VSSetShader(vs.get(),nullptr,0);
  auto sm=sampler.get();auto buf=cb.get();ctx->PSSetSamplers(0,1,&sm);
  ctx->PSSetConstantBuffers(0,1,&buf);
  start=GetTickCount();
 }
 void attach(RECT r){
  auto dx=dev.as<IDXGIDevice>();
  com_ptr<IDXGIAdapter> adapter;check_hresult(dx->GetAdapter(adapter.put()));
  com_ptr<IDXGIFactory2> fac;check_hresult(adapter->GetParent(IID_PPV_ARGS(fac.put())));
  WNDCLASSW wc={};wc.lpfnWndProc=[](HWND win,UINT msg,WPARAM wp,LPARAM lp)->LRESULT {
   if(msg==WM_NCHITTEST)return HTTRANSPARENT;
   if(msg==WM_CLOSE)return 0;
   return DefWindowProcW(win,msg,wp,lp);
  };wc.hInstance=GetModuleHandleW(nullptr);wc.lpszClassName=L"LanternGlass";RegisterClassW(&wc);
  hwnd=CreateWindowExW(WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW|WS_EX_TOPMOST|WS_EX_TRANSPARENT|WS_EX_LAYERED|WS_EX_NOREDIRECTIONBITMAP,
     wc.lpszClassName,L"Lantern output",WS_POPUP,r.left,r.top,w,h,nullptr,nullptr,wc.hInstance,nullptr);
  check_bool(hwnd!=nullptr);
  check_bool(SetLayeredWindowAttributes(hwnd,0,255,LWA_ALPHA));
  check_bool(SetWindowDisplayAffinity(hwnd,WDA_EXCLUDEFROMCAPTURE));
  DXGI_SWAP_CHAIN_DESC1 sc={};sc.Width=w;sc.Height=h;sc.Format=DXGI_FORMAT_B8G8R8A8_UNORM;
  sc.SampleDesc.Count=1;sc.BufferUsage=DXGI_USAGE_RENDER_TARGET_OUTPUT;sc.BufferCount=2;
  sc.SwapEffect=DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL;sc.AlphaMode=DXGI_ALPHA_MODE_PREMULTIPLIED;
  check_hresult(fac->CreateSwapChainForComposition(dev.get(),&sc,nullptr,swap.put()));
  check_hresult(DCompositionCreateDevice(dx.get(),IID_PPV_ARGS(comp.put())));
  check_hresult(comp->CreateTargetForHwnd(hwnd,TRUE,target.put()));
  check_hresult(comp->CreateVisual(visual.put()));check_hresult(visual->SetContent(swap.get()));
  check_hresult(target->SetRoot(visual.get()));check_hresult(comp->Commit());
  com_ptr<ID3D11Texture2D> back;check_hresult(swap->GetBuffer(0,IID_PPV_ARGS(back.put())));
  check_hresult(dev->CreateRenderTargetView(back.get(),nullptr,out.put()));
  D3D11_TEXTURE2D_DESC td={};back->GetDesc(&td);td.BindFlags=D3D11_BIND_SHADER_RESOURCE;td.MiscFlags=0;
  check_hresult(dev->CreateTexture2D(&td,nullptr,frame.put()));
  check_hresult(dev->CreateShaderResourceView(frame.get(),nullptr,src.put()));
  com_ptr<IInspectable> insp;
  check_hresult(CreateDirect3D11DeviceFromDXGIDevice(dx.get(),insp.put()));
  pool=Direct3D11CaptureFramePool::CreateFreeThreaded(insp.as<IDirect3DDevice>(),DirectXPixelFormat::B8G8R8A8UIntNormalized,2,{w,h});
  session=pool.CreateCaptureSession(item);
  session.IsCursorCaptureEnabled(false);
  try {session.IsBorderRequired(false);} catch(...){}
  session.StartCapture();start=GetTickCount();
 }
 void draw(float* p,int* sample){
  auto next=pool.TryGetNextFrame();
  if(next){
   auto size=next.ContentSize();
   if(size.Width!=w||size.Height!=h) throw hresult_error(E_FAIL,L"Display size changed. Re-select your screen.");
   auto access=next.Surface().as<::Windows::Graphics::DirectX::Direct3D11::IDirect3DDxgiInterfaceAccess>();
   com_ptr<ID3D11Texture2D> img; check_hresult(access->GetInterface(IID_PPV_ARGS(img.put())));
   ctx->CopyResource(frame.get(),img.get());next.Close();frames++;
  }
  if(!frames){
   if(GetTickCount()-start>3500)throw hresult_error(E_FAIL,L"No frames received. Check screen capture permissions.");
   return;
  }
  paint(p);
  present(sample);
 }
 void paint(const float* p){
  float data[32]={};memcpy(data,p,24*sizeof(float));
  data[24]=1.f/w;data[25]=1.f/h;data[26]=float(GetTickCount()-start)*.001f;data[27]=float(side);
  ctx->UpdateSubresource(cb.get(),0,nullptr,data,0,0);
  auto rt=out.get();ctx->OMSetRenderTargets(1,&rt,nullptr);
  ctx->PSSetShader(ps.get(),nullptr,0);
  ID3D11ShaderResourceView* views[]={src.get(),lut.get()};ctx->PSSetShaderResources(0,2,views);
  ctx->Draw(3,0);
  views[0]=views[1]=nullptr;ctx->PSSetShaderResources(0,2,views);
 }
 void present(int* sample){
  if(sample){
   com_ptr<ID3D11Texture2D> back,stage;check_hresult(swap->GetBuffer(0,IID_PPV_ARGS(back.put())));
   D3D11_TEXTURE2D_DESC td={};back->GetDesc(&td);td.Width=td.Height=1;td.BindFlags=td.MiscFlags=0;
   td.Usage=D3D11_USAGE_STAGING;td.CPUAccessFlags=D3D11_CPU_ACCESS_READ;
   check_hresult(dev->CreateTexture2D(&td,nullptr,stage.put()));
   UINT a=w/2,b=h/2; D3D11_BOX box={a,b,0,a+1,b+1,1};
   ctx->CopySubresourceRegion(stage.get(),0,0,0,0,back.get(),0,&box);
   D3D11_MAPPED_SUBRESOURCE m={};check_hresult(ctx->Map(stage.get(),0,D3D11_MAP_READ,0,&m));
   *sample=*(int*)m.pData;ctx->Unmap(stage.get(),0);
  }
  check_hresult(swap->Present(0,0));
  if(!ready){
   ShowWindow(hwnd,SW_SHOWNOACTIVATE); ready=true;
  }
 }
};
static std::unique_ptr<Engine> engine;
API void Stop(){engine.reset();}
API int Start(int x,int y,const char* code){
 return guarded([&]{auto e=std::make_unique<Engine>();e->init(x,y,code);engine=std::move(e);});
}
API int Render(float* p,int* sample){return guarded([&]{if(engine)engine->draw(p,sample);});}
API int Frames(){return engine?engine->frames:0;}
API int SetCube(float* p,int n){return guarded([&]{if(engine)engine->cube(p,n);});}
API int SetShader(const char* code){return guarded([&]{if(engine)engine->shader(code);});}

// Offscreen studio renders an illustration only. It never opens a capture session.
struct Preview : Engine {
 com_ptr<ID3D11Texture2D> color,staging;
 void create(const char* code,const void* pixels,int width,int height) {
  w=width;h=height;setup(code);
  D3D11_TEXTURE2D_DESC td={};
  td.Width=w;td.Height=h;td.MipLevels=td.ArraySize=td.SampleDesc.Count=1;
  td.Format=DXGI_FORMAT_B8G8R8A8_UNORM;
  td.BindFlags=D3D11_BIND_SHADER_RESOURCE;
  D3D11_SUBRESOURCE_DATA s={pixels,UINT(w*4)};
  check_hresult(dev->CreateTexture2D(&td,&s,frame.put()));
  check_hresult(dev->CreateShaderResourceView(frame.get(),nullptr,src.put()));
  td.BindFlags=D3D11_BIND_RENDER_TARGET;
  check_hresult(dev->CreateTexture2D(&td,nullptr,color.put()));
  check_hresult(dev->CreateRenderTargetView(color.get(),nullptr,out.put()));
  td.BindFlags=0; td.Usage=D3D11_USAGE_STAGING; td.CPUAccessFlags=D3D11_CPU_ACCESS_READ;
  check_hresult(dev->CreateTexture2D(&td,nullptr,staging.put()));
 }
 void read(const float* p,unsigned char* dest){
  paint(p);
  ctx->CopyResource(staging.get(),color.get());
  D3D11_MAPPED_SUBRESOURCE m={};
  check_hresult(ctx->Map(staging.get(),0,D3D11_MAP_READ,0,&m));
  for(int y=0;y<h;++y) memcpy(dest+y*w*4,(unsigned char*)m.pData+y*m.RowPitch,w*4);
  ctx->Unmap(staging.get(),0);
 }
};
static std::unique_ptr<Preview> studio;
API int PreviewStart(const char* code,const void* img,int width,int height){
 return guarded([&]{auto s=std::make_unique<Preview>();s->create(code,img,width,height);studio=std::move(s);});
}
API int PreviewShader(const char* code){return guarded([&]{studio->shader(code);});}
API int PreviewCube(float* data,int n){return guarded([&]{studio->cube(data,n);});}
API int PreviewFrame(const float* p,unsigned char* dest){return guarded([&]{studio->read(p,dest);});}
API void PreviewClose(){studio.reset();}

