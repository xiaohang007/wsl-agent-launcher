#pragma once
#include <winrt/Windows.Data.Json.h>

struct Options {
    bool zh=PRIMARYLANGID(GetUserDefaultUILanguage())==LANG_CHINESE;
    bool menu=true;

    void parse(std::string_view text) {
        // Only top-level settings control Explorer. Ignore key order, indentation and a UTF-8 BOM.
        if (text.substr(0,3)=="\xEF\xBB\xBF") text.remove_prefix(3);
        auto json=winrt::Windows::Data::Json::JsonObject::Parse(winrt::to_hstring(text));
        auto lang=json.GetNamedString(L"language",L"auto");
        if(lang==L"en") zh=false;
        if(lang==L"zh") zh=true;
        menu=json.GetNamedBoolean(L"menu",true);
    }

    Options() noexcept {
        try {
            PWSTR raw=nullptr;
            if(FAILED(SHGetKnownFolderPath(FOLDERID_LocalAppData,0,nullptr,&raw))) return;
            std::unique_ptr<wchar_t,TaskFree> local(raw);
            auto path=wstring(raw)+L"\\WSLAgentLauncher\\settings.json";
            auto file=CreateFileW(path.c_str(),GENERIC_READ,FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,
                nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);
            if(file==INVALID_HANDLE_VALUE) return;
            winrt::handle owner(file);
            LARGE_INTEGER size{};
            if(!GetFileSizeEx(file,&size) || size.QuadPart<=0 || size.QuadPart>512*1024) return;
            std::string data(static_cast<size_t>(size.QuadPart),'\0');
            DWORD n=0;
            if(ReadFile(file,data.data(),static_cast<DWORD>(data.size()),&n,nullptr) && n==data.size()) parse(data);
        } catch (...) {
            // The settings UI handles recovery. Never propagate exceptions to the shell.
        }
    }
};
