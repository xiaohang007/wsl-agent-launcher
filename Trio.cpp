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

static wstring arguments(const wstring& path, const wstring& systemDir) {
    // Only base64 crosses Terminal's action separator and shell parsers.
    wstring convert;
    wstring folder = path;
    if (path.size() >= 3 && iswalpha(path[0]) && path.substr(1,2)==L":\\") {
        convert = L"p=$(/usr/bin/wslpath -u $p) && ";
    } else {
        for (auto prefix : {L"\\\\wsl.localhost\\Ubuntu\\", L"\\\\wsl$\\Ubuntu\\"}) {
            if (!_wcsnicmp(path.c_str(), prefix, wcslen(prefix))) {
                folder = path.substr(wcslen(prefix)-1);
                for (auto& c : folder) if (c==L'\\') c=L'/';
                break;
            }
        }
        if (folder.empty() || folder.front()!=L'/') throw std::invalid_argument("unsupported");
    }
    const wstring encoded = encode(folder);
    wstring args = L"-w new";
    auto tab = [&](wstring title, wstring command) {
        if (title != L"Codex") args += L" ;";
        args += L" new-tab --title " + title + L" --suppressApplicationTitle -- \"" + systemDir +
                LR"(\wsl.exe" -d Ubuntu --cd ~ --exec /bin/bash -lc "IFS= && set -f && p=$(echo )" + encoded +
                L" | /usr/bin/base64 -d) && " + convert + L"cd -- $p && ";
#ifdef TRIO_TEST
        command = L"pwd -P > .test-" + title + L" && sleep 8";
#endif
        args += command + L"\"";
    };
    tab(L"Codex", L"exec ~/.local/bin/codex --sandbox=danger-full-access --ask-for-approval never");
    tab(L"Claude", L"exec ~/.local/bin/claude --dangerously-skip-permissions");
    tab(L"agy", L"exec ~/.local/bin/agy");
    if (args.size()>31500) throw std::length_error("command");
    return args;
}

static HRESULT launch(const wstring& folder) {
    PWSTR local = nullptr;
    HRESULT hr = SHGetKnownFolderPath(FOLDERID_LocalAppData, 0, nullptr, &local);
    if (FAILED(hr)) return hr;
    std::unique_ptr<wchar_t,TaskFree> owner(local);
    wstring wt = wstring(local) + L"\\Microsoft\\WindowsApps\\wt.exe";
    wchar_t sys[MAX_PATH];
    UINT n = GetSystemDirectoryW(sys, MAX_PATH);
    if (!n || n>=MAX_PATH) return E_FAIL;
    auto line = L"\"" + wt + L"\" " + arguments(folder,sys);
    STARTUPINFOW si{sizeof(si)};
    PROCESS_INFORMATION pi{};
    if (!CreateProcessW(wt.c_str(),line.data(),nullptr,nullptr,FALSE,0,nullptr,sys,&si,&pi))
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
        return SHStrDupW(L"启动 WSL 三联终端（高权限）",out);
    }
    IFACEMETHODIMP GetToolTip(IShellItemArray*, PWSTR* out) override {
        return SHStrDupW(L"Codex / Claude / agy · 仅用于可信目录",out);
    }
    IFACEMETHODIMP GetIcon(IShellItemArray*, PWSTR* out) override { *out=nullptr; return E_NOTIMPL; }
    IFACEMETHODIMP GetCanonicalName(GUID* id) override { *id=__uuidof(Trio); return S_OK; }
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* f) override { *f=ECF_DEFAULT; return S_OK; }
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** e) override { *e=nullptr; return E_NOTIMPL; }
    IFACEMETHODIMP GetState(IShellItemArray* items, BOOL, EXPCMDSTATE* state) override {
        DWORD n=0;
        *state=(items && (FAILED(items->GetCount(&n)) || n>1)) ? ECS_HIDDEN : ECS_ENABLED;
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
        MessageBoxW(nullptr,L"请检查目录和 Windows Terminal。支持本机盘符和 Ubuntu 目录。",L"WSL Trio",MB_ICONERROR);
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
