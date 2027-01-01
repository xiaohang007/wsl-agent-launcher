#define UNICODE
#define NOMINMAX
#include <windows.h>
#include <shlobj.h>
#include <shlwapi.h>
#include <exdisp.h>
#include <wincrypt.h>
#include <wrl/client.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.ApplicationModel.h>
#include <memory>
#include <stdexcept>
#include <string>
#include <cstdio>
using Microsoft::WRL::ComPtr;
using std::wstring;
#include "Launch.h"
#include "Options.h"
#include "Tray.h"

namespace {
constexpr int keyId=0x574c;
constexpr wchar_t stopName[]=L"Local\\WSLAgentLauncher.Shortcut.Stop";
constexpr wchar_t readyName[]=L"Local\\WSLAgentLauncher.Shortcut.Ready";
bool registered=false;
HWND active=nullptr;

bool explorer(HWND h) {
    wchar_t name[64]{};
    return h && GetClassNameW(h,name,64) && !wcscmp(name,L"CabinetWClass");
}

// Each Explorer tab has its own Shell view. HWND alone identifies only the frame.
wstring currentFolder(HWND frame) {
    if(!explorer(frame) || frame!=GetForegroundWindow()) return {};
    // Windows 11 leaves background views WS_VISIBLE. Only the top tab owns the active browser.
    HWND tab=FindWindowExW(frame,nullptr,L"ShellTabWindowClass",nullptr);
    ComPtr<IShellWindows> windows;
    if(FAILED(CoCreateInstance(CLSID_ShellWindows,nullptr,CLSCTX_LOCAL_SERVER,IID_PPV_ARGS(&windows)))) return {};
    long count=0;
    if(FAILED(windows->get_Count(&count))) return {};
    wstring result;
    HWND visible=nullptr;
    for(long i=0;i<count;++i) {
        VARIANT index{};
        index.vt=VT_I4;
        index.lVal=i;
        ComPtr<IDispatch> item;
        ComPtr<IWebBrowser2> web;
        SHANDLE_PTR handle=0;
        if(windows->Item(index,&item)!=S_OK || !item || FAILED(item.As(&web)) ||
           FAILED(web->get_HWND(&handle)) || reinterpret_cast<HWND>(handle)!=frame) continue;
        ComPtr<IShellBrowser> browser;
        ComPtr<IShellView> view;
        HWND child=nullptr,host=nullptr;
        if(FAILED(IUnknown_QueryService(item.Get(),SID_STopLevelBrowser,IID_PPV_ARGS(&browser))) ||
           (tab && (FAILED(browser->GetWindow(&host)) || host!=tab)) ||
           FAILED(browser->QueryActiveShellView(&view)) || !view || FAILED(view->GetWindow(&child)) ||
           !IsChild(frame,child) || !IsWindowVisible(child)) continue;
        if(visible && visible!=child) return {};
        ComPtr<IFolderView> folder;
        ComPtr<IPersistFolder2> persist;
        PIDLIST_ABSOLUTE pidl=nullptr;
        if(FAILED(view.As(&folder)) || FAILED(folder->GetFolder(IID_PPV_ARGS(&persist))) ||
           FAILED(persist->GetCurFolder(&pidl)) || !pidl) return {};
        PWSTR raw=nullptr;
        auto hr=SHGetNameFromIDList(pidl,SIGDN_FILESYSPATH,&raw);
        CoTaskMemFree(pidl);
        std::unique_ptr<wchar_t,TaskFree> owner(raw);
        if(FAILED(hr) || !raw || !*raw || (visible && result!=raw)) return {};
        result=raw;
        visible=child;
    }
    if(tab!=FindWindowExW(frame,nullptr,L"ShellTabWindowClass",nullptr)) return {};
    if(!visible || !IsWindowVisible(visible) || GetForegroundWindow()!=frame) return {};
    return result;
}

bool acquire() {
    return RegisterHotKey(nullptr,keyId,MOD_CONTROL|MOD_ALT|MOD_NOREPEAT,'G')!=FALSE;
}
void CALLBACK foreground(HWINEVENTHOOK,DWORD,HWND,LONG,LONG,DWORD,DWORD) {
    HWND h=GetForegroundWindow();
    active=explorer(h)?h:nullptr;
    if(active && !registered) registered=acquire();
    if(!active && registered) {
        UnregisterHotKey(nullptr,keyId);
        registered=false;
    }
}

int listen(HANDLE stop,HANDLE ready) {
    MSG msg{};
    PeekMessageW(&msg,nullptr,0,0,PM_NOREMOVE);
#ifndef SHORTCUT_TEST
    Tray tray;
    if(!tray.create()) return 2;
#endif
    auto hook=SetWinEventHook(EVENT_SYSTEM_FOREGROUND,EVENT_SYSTEM_FOREGROUND,nullptr,
                              foreground,0,0,WINEVENT_OUTOFCONTEXT);
    if(!hook) return 2;
    foreground(nullptr,0,nullptr,0,0,0,0);
    if(ready) SetEvent(ready);
#ifdef SHORTCUT_TEST
    puts("ready"); fflush(stdout);
#endif
    ULONGLONG last=0;
    bool done=false;
    while(!done && MsgWaitForMultipleObjects(1,&stop,FALSE,INFINITE,QS_ALLINPUT)==WAIT_OBJECT_0+1) {
        while(PeekMessageW(&msg,nullptr,0,0,PM_REMOVE)) {
            if(msg.message==WM_QUIT) { done=true;break; }
            if(msg.message!=WM_HOTKEY || msg.wParam!=keyId) {
                TranslateMessage(&msg); DispatchMessageW(&msg); continue;
            }
            HWND frame=active;
            if(!registered || !frame || frame!=GetForegroundWindow() || GetTickCount64()-last<650) continue;
            last=GetTickCount64();
            try {
                auto path=currentFolder(frame);
                if(frame!=active || frame!=GetForegroundWindow() || WaitForSingleObject(stop,0)!=WAIT_TIMEOUT) continue;
#ifdef SHORTCUT_TEST
                printf("%ls\n",path.c_str());
                fflush(stdout);
                done=true;break;
#else
                if(path.empty() || FAILED(launch(path,true))) MessageBeep(MB_ICONWARNING);
#endif
            } catch(...) { MessageBeep(MB_ICONWARNING); }
        }
    }
    if(ready) ResetEvent(ready);
    UnhookWinEvent(hook);
    if(registered) UnregisterHotKey(nullptr,keyId);
    return 0;
}
}

#ifdef SHORTCUT_TEST
int wmain(int argc,wchar_t** argv) {
    winrt::init_apartment(winrt::apartment_type::single_threaded);
    if(argc==2 && !wcscmp(argv[1],L"--tray")) {
        Tray tray;
        if(!tray.create()) return 2;
        return tray.test();
    }
    if(argc==2 && !wcscmp(argv[1],L"--listen")) {
        if(!acquire()) return 3;
        UnregisterHotKey(nullptr,keyId);
        winrt::handle stop(CreateEventW(nullptr,TRUE,FALSE,nullptr));
        return listen(stop.get(),nullptr);
    }
    if(argc==2 && !wcscmp(argv[1],L"--test")) {
        if(explorer(nullptr) || !currentFolder(nullptr).empty()) return 1;
        if(!acquire()) return 1;
        UnregisterHotKey(nullptr,keyId);
        return 0;
    }
    auto path=currentFolder(GetForegroundWindow());
    wprintf(L"%ls\n",path.c_str());
    return argc==2 && !_wcsicmp(argv[1],path.c_str()) ? 0 : 1;
}
#else
int WINAPI wWinMain(HINSTANCE,HINSTANCE,PWSTR args,int) {
    try {
        if(*args) {
            using namespace winrt::Windows::ApplicationModel;
            winrt::init_apartment();
            auto task=StartupTask::GetAsync(L"ExplorerShortcut").get();
            if(!wcscmp(args,L"--disable")) { task.Disable(); return 0; }
            if(wcscmp(args,L"--enable")) return 2;
            if(!acquire()) return 3;
            UnregisterHotKey(nullptr,keyId);
            auto state=task.State();
            if(state==StartupTaskState::Disabled) state=task.RequestEnableAsync().get();
            return state==StartupTaskState::Enabled || state==StartupTaskState::EnabledByPolicy ? 0 : 4;
        }
        winrt::init_apartment(winrt::apartment_type::single_threaded);
        winrt::handle stop(CreateEventW(nullptr,TRUE,FALSE,stopName));
        if(!stop || GetLastError()==ERROR_ALREADY_EXISTS) return 2;
        winrt::handle ready(CreateEventW(nullptr,TRUE,FALSE,readyName));
        if(!ready) return 2;
        return listen(stop.get(),ready.get());
    } catch(...) { return 2; }
}
#endif
