#define UNICODE
#define NOMINMAX
#include <windows.h>
#include <shlobj.h>
#include <shlwapi.h>
#include <wincrypt.h>
#include <wrl/module.h>
#include <string>
#include <memory>
#include <stdexcept>
using namespace Microsoft::WRL;
using std::wstring;
using Server = Module<InProc>;

#include "Launch.h"

#include "Options.h"

class __declspec(uuid("D53334D3-013F-4553-8FCB-9F88883037FA")) Trio final :
    public RuntimeClass<RuntimeClassFlags<ClassicCom>,IExplorerCommand,IObjectWithSite> {
    ComPtr<IUnknown> site;
    HRESULT resolve(IShellItemArray* items, IShellItem** item) {
        DWORD count=0;
        if (items && FAILED(items->GetCount(&count))) return E_FAIL;
        if (count==1) return items->GetItemAt(0,item);
        if (count || !site) return E_INVALIDARG;
        ComPtr<IFolderView> view;
        HRESULT hr=IUnknown_QueryService(site.Get(), SID_SFolderView, IID_PPV_ARGS(&view));
        return FAILED(hr) ? hr : view->GetFolder(IID_PPV_ARGS(item));
    }
public:
    IFACEMETHODIMP SetSite(IUnknown* s) override { site=s; return S_OK; }
    IFACEMETHODIMP GetSite(REFIID id, void** out) override { return site ? site->QueryInterface(id,out) : E_FAIL; }
    IFACEMETHODIMP GetTitle(IShellItemArray*, PWSTR* out) override {
        return SHStrDupW(Options().zh ? L"启动 WSL Agents" : L"Launch WSL Agents",out);
    }
    IFACEMETHODIMP GetToolTip(IShellItemArray*, PWSTR* out) override {
        return SHStrDupW(Options().zh ? L"仅在可信目录中启动已配置的标签" : L"Open configured tabs in trusted folders only",out);
    }
    IFACEMETHODIMP GetIcon(IShellItemArray*, PWSTR* out) override {
        try { return SHStrDupW((sibling(L"Trio.exe")+L",0").c_str(),out); }
        catch (...) { *out=nullptr; return E_NOTIMPL; }
    }
    IFACEMETHODIMP GetCanonicalName(GUID* id) override { *id=__uuidof(Trio); return S_OK; }
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* f) override { *f=ECF_DEFAULT; return S_OK; }
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** e) override { *e=nullptr; return E_NOTIMPL; }
    IFACEMETHODIMP GetState(IShellItemArray* items, BOOL, EXPCMDSTATE* state) override {
        DWORD n=0;
        *state=!Options().menu || (items && (FAILED(items->GetCount(&n)) || n>1)) ? ECS_HIDDEN : ECS_ENABLED;
        return S_OK;
    }
    IFACEMETHODIMP Invoke(IShellItemArray* items, IBindCtx*) override {
        try {
            ComPtr<IShellItem> item;
            PWSTR path=nullptr;
            if (SUCCEEDED(resolve(items,&item)) && SUCCEEDED(item->GetDisplayName(SIGDN_FILESYSPATH,&path))) {
                std::unique_ptr<wchar_t,TaskFree> owner(path);
                if (SUCCEEDED(launch(path))) return S_OK;
            }
        } catch (...) {}
        MessageBoxW(nullptr,Options().zh ? L"无法启动，请检查目录。" : L"Cannot launch. Check the folder.",L"WSL Agent Launcher",MB_ICONERROR);
        return E_FAIL;
    }
};
CoCreatableClass(Trio)
CoCreatableClassWrlCreatorMapInclude(Trio)
STDAPI DllGetClassObject(REFCLSID cls, REFIID iid, void** out) {
    return Server::GetModule().GetClassObject(cls,iid,out);
}
STDAPI DllCanUnloadNow() { return Server::GetModule().GetObjectCount() ? S_FALSE : S_OK; }
#ifdef TRIO_TEST
int wmain(int argc, wchar_t** argv) {
    if (argc!=2) return 1;
    if(FAILED(RoInitialize(RO_INIT_SINGLETHREADED)))return 2;
    if(wcscmp(argv[1],L"--test-options")==0) {
        Options o;
        o.parse(R"({"extra":{"menu":true,"language":"zh"},"long":"0123456789012345678901234567890123456789",
                        "menu" : false, "language" : "en"})");
        if(o.menu || o.zh) return 3;
        o.parse(R"({"language":"zh","menu":true})");
        return o.menu && o.zh ? 0 : 4;
    }
    ComPtr<IClassFactory> factory;
    ComPtr<IExplorerCommand> cmd;
    ComPtr<IShellItem> folder;
    ComPtr<IShellItemArray> items;
    if (FAILED(DllGetClassObject(__uuidof(Trio), IID_PPV_ARGS(&factory))) ||
        FAILED(factory->CreateInstance(nullptr,IID_PPV_ARGS(&cmd))) ||
        FAILED(SHCreateItemFromParsingName(argv[1],nullptr,IID_PPV_ARGS(&folder))) ||
        FAILED(SHCreateShellItemArrayFromShellItem(folder.Get(),IID_PPV_ARGS(&items)))) return 2;
    return FAILED(cmd->Invoke(items.Get(),nullptr));
}
#endif
