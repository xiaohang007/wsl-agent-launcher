#pragma once

// A hidden top-level window receives TaskbarCreated when Explorer restarts.
// It shares the shortcut thread and its message loop.
class Tray {
    static constexpr UINT callback=WM_APP+17;
    static constexpr UINT open=1, quit=2;
    static constexpr UINT_PTR retry=1;
    HWND window=nullptr;
    UINT taskbar=RegisterWindowMessageW(L"TaskbarCreated");
    NOTIFYICONDATAW icon{};

    bool add() noexcept {
        if(!Shell_NotifyIconW(NIM_ADD,&icon) && !Shell_NotifyIconW(NIM_MODIFY,&icon)) {
            SetTimer(window,retry,3000,nullptr);
            return false;
        }
        KillTimer(window,retry);
        icon.uVersion=NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION,&icon);
        return true;
    }

    void settings() noexcept {
        try {
            auto exe=sibling(L"Trio.exe");
            if(SUCCEEDED(startProgram(exe,L"\""+exe+L"\""))) return;
        } catch(...) {}
        MessageBeep(MB_ICONWARNING);
    }

    void menu(POINT point) noexcept {
        bool zh=Options().zh;
        HMENU popup=CreatePopupMenu();
        if(!popup) return;
        AppendMenuW(popup,MF_DISABLED,0,L"WSL Agent Launcher   ·   Ctrl+Alt+G");
        AppendMenuW(popup,MF_SEPARATOR,0,nullptr);
        AppendMenuW(popup,MF_STRING,open,zh?L"打开设置(&S)":L"Open &settings");
        AppendMenuW(popup,MF_STRING,quit,zh?L"退出助手（下次登录恢复）(&X)":L"E&xit helper until next sign-in");
        SetMenuDefaultItem(popup,open,FALSE);
        SetForegroundWindow(window);
        UINT choice=TrackPopupMenuEx(popup,TPM_RETURNCMD|TPM_RIGHTBUTTON|TPM_NONOTIFY,
                                      point.x,point.y,window,nullptr);
        DestroyMenu(popup);
        PostMessageW(window,WM_NULL,0,0);
        if(choice==open) settings();
        else if(choice==quit) PostQuitMessage(0);
    }

    static LRESULT CALLBACK proc(HWND h,UINT msg,WPARAM w,LPARAM l) {
        auto self=reinterpret_cast<Tray*>(GetWindowLongPtrW(h,GWLP_USERDATA));
        if(!self) return DefWindowProcW(h,msg,w,l);
        if((self->taskbar && msg==self->taskbar) || (msg==WM_TIMER && w==retry)) {
            self->add();
            return 0;
        }
        if(msg==callback) {
            switch(LOWORD(l)) {
            case WM_LBUTTONDBLCLK: case NIN_KEYSELECT:
                self->settings();
                break;
            case WM_CONTEXTMENU: case WM_RBUTTONUP: {
                POINT p{static_cast<short>(LOWORD(w)),static_cast<short>(HIWORD(w))};
                if(LOWORD(l)==WM_RBUTTONUP || (p.x==-1 && p.y==-1)) GetCursorPos(&p);
                self->menu(p);
                break;
            }
            }
            return 0;
        }
        if(msg==WM_CLOSE) { PostQuitMessage(0);return 0; }
        return DefWindowProcW(h,msg,w,l);
    }

public:
    bool create() {
        WNDCLASSW wc{};
        wc.hInstance=GetModuleHandleW(nullptr);
        wc.lpfnWndProc=proc;
        wc.lpszClassName=L"WSLAgentLauncher.Shortcut.Tray";
        if(!RegisterClassW(&wc)) return false;
        window=CreateWindowExW(WS_EX_TOOLWINDOW,wc.lpszClassName,L"WSL Agent Launcher",WS_POPUP,
                               0,0,0,0,nullptr,nullptr,wc.hInstance,nullptr);
        if(!window) return false;
        SetWindowLongPtrW(window,GWLP_USERDATA,reinterpret_cast<LONG_PTR>(this));
        icon.cbSize=sizeof(icon);
        icon.hWnd=window;
        icon.uID=1;
        icon.uFlags=NIF_ICON|NIF_MESSAGE|NIF_TIP|NIF_SHOWTIP;
        icon.uCallbackMessage=callback;
        wcscpy_s(icon.szTip,L"WSL Agent Launcher  ·  Ctrl+Alt+G");
#ifdef SHORTCUT_TEST
        auto file=sibling(L"package\\Launcher.ico");
#else
        auto file=sibling(L"Launcher.ico");
#endif
        icon.hIcon=static_cast<HICON>(LoadImageW(nullptr,file.c_str(),IMAGE_ICON,
            GetSystemMetrics(SM_CXSMICON),GetSystemMetrics(SM_CYSMICON),LR_LOADFROMFILE));
        if(!icon.hIcon) return false;
        add();
        return true;
    }
    ~Tray() {
        if(window) {
            KillTimer(window,retry);
            Shell_NotifyIconW(NIM_DELETE,&icon);
            DestroyWindow(window);
        }
        if(icon.hIcon) DestroyIcon(icon.hIcon);
    }
#ifdef SHORTCUT_TEST
    int test() {
        NOTIFYICONIDENTIFIER id{sizeof(id),window,icon.uID};
        RECT rect{};
        if(FAILED(Shell_NotifyIconGetRect(&id,&rect))) return 3;
        if(!Shell_NotifyIconW(NIM_DELETE,&icon)) return 4;
        SendMessageW(window,taskbar,0,0);
        return SUCCEEDED(Shell_NotifyIconGetRect(&id,&rect))?0:5;
    }
#endif
};
