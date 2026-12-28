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

struct TaskFree { void operator()(PWSTR p) const { CoTaskMemFree(p); } };
static wstring encode(const wstring& path) {
    int n = WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, path.data(), (int)path.size(), nullptr, 0, nullptr, nullptr);
    if (!n || n > 7000) throw std::invalid_argument("path");
    std::string bytes(n, 0);
    WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, path.data(), (int)path.size(), bytes.data(), n, nullptr, nullptr);
    DWORD size = 4*((n+2)/3)+1;
    wstring out(size, 0);
    if (!CryptBinaryToStringW((BYTE*)bytes.data(), n, CRYPT_STRING_BASE64|CRYPT_STRING_NOCRLF, out.data(), &size))
        throw std::runtime_error("base64");
    out.resize(size);
    return out;
}

extern "C" IMAGE_DOS_HEADER __ImageBase;

static wstring sibling(const wchar_t* name) {
    wchar_t path[32768];
    DWORD n=GetModuleFileNameW(reinterpret_cast<HMODULE>(&__ImageBase),path,32768);
    if (!n || n>=32768) throw std::runtime_error("module");
    wstring full(path,n);
    return full.substr(0,full.find_last_of(L'\\')+1)+name;
}

struct Options {
    bool zh=PRIMARYLANGID(GetUserDefaultUILanguage())==LANG_CHINESE;
    bool menu=true;
    Options() noexcept {
        // A bounded read of the canonical header only. Explorer never parses commands.
        wchar_t local[MAX_PATH];
        if (FAILED(SHGetFolderPathW(nullptr,CSIDL_LOCAL_APPDATA,nullptr,0,local)) ||
            !PathAppendW(local,L"WSLAgentLauncher\\settings.json")) return;
        HANDLE f=CreateFileW(local,GENERIC_READ,FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,
            nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);
        if (f==INVALID_HANDLE_VALUE) return;
        char head[80]={}; DWORD n=0;
        ReadFile(f,head,79,&n,nullptr); CloseHandle(f);
        if(strstr(head,"\"language\":\"en\"")) zh=false;
        if(strstr(head,"\"language\":\"zh\"")) zh=true;
        menu=!strstr(head,"\"menu\":false");
    }
};
static HRESULT launch(const wstring& folder) {
#ifdef TRIO_TEST
    auto program=sibling(L"CoreTest.exe");
    auto line=L"\""+program+L"\" \""+folder+L"\"";
#else
    auto program=sibling(L"Trio.exe");
    auto line=L"\""+program+L"\" --launch "+encode(folder);
#endif
    wchar_t sys[MAX_PATH];
    UINT n=GetSystemDirectoryW(sys, MAX_PATH);
    if (!n || n>=MAX_PATH) return E_FAIL;
    STARTUPINFOW si{sizeof(si)};
    PROCESS_INFORMATION pi{};
    if (!CreateProcessW(program.c_str(),line.data(),nullptr,nullptr,FALSE,CREATE_NO_WINDOW,nullptr,sys,&si,&pi))
        return HRESULT_FROM_WIN32(GetLastError());
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    return S_OK;
}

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
    CoInitializeEx(nullptr,COINIT_APARTMENTTHREADED);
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
