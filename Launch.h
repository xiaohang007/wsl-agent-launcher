#pragma once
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

static HRESULT startProgram(const wstring& program,wstring line) {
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

static HRESULT launch(const wstring& folder,bool shortcut=false) {
#ifdef TRIO_TEST
    auto program=sibling(L"CoreTest.exe");
    auto line=L"\""+program+L"\" \""+folder+L"\"";
#else
    auto program=sibling(L"Trio.exe");
    auto line=L"\""+program+(shortcut ? L"\" --shortcut " : L"\" --launch ")+encode(folder);
#endif
    return startProgram(program,std::move(line));
}
