# swf2exe_rebuild

[English](README.md) | [简体中文](README.zh-CN.md) | **繁體中文**

把 SWF 影片打包成可獨立執行的 EXE。介面為自繪的現代 WinForms，支援拖曳、中文路徑、多語言與系統深淺色主題；轉換邏輯與舊版 `sWf2eXe.exe` 完全一致，輸出逐位元組相同。

本專案是 `sWf2eXe.exe` 的重寫版。原程式為 **Trong SWF to EXE Converter**（作者署名 Trong® Corporation，網站 `wWw.Trong.Tk` 已無法連線），原始檔案資訊：`sWf2eXe.exe`，檔案說明 `SWF to EXE Converter`，介面語言越南語，版權 © Trong® Corporation。重寫版保留原有的輸出格式與工作方式，介面、程式碼與互動全部重寫。

## 功能

- 拖曳 SWF 檔案或資料夾到視窗任意位置，支援一次拖入多個。
- 加入檔案使用系統 `IFileOpenDialog`，支援多選、最近目錄、中文與長路徑。
- 加入資料夾預設遞迴收集子資料夾，可取消勾選；資料夾裡沒有 SWF 時會給出提示。
- 清單每列三行資訊：檔案名稱、`來源` 原始路徑、`目標` 產出路徑，右側為大小、狀態與獨立的 × 移除按鈕。支援多選、右鍵選單、雙擊定位、Ctrl+A、Delete。修改輸出目錄後目標路徑會立即更新。
- 狀態列顯示目前還有多少個待處理檔案。
- 主要控制項都有懸停提示：加入資料夾、清空、包含子資料夾、同名原則、內建核心等。
- 同名輸出預設自動編號（下拉第一項），也可改為每次詢問、直接覆寫或略過，並能「套用到全部」。
- 內建 Flash Player 32.0 與 11.4 兩個核心，以資源形式嵌入 `swf2exe_rebuild.exe`。介面只列這兩項，不在程式目錄或 `Lib` 中尋找外部播放器；舊設定裡的 `Lib\SA.exe`、`Lib\flashplayer_sa.exe` 會分別對應到 11.4 與 32.0，不會出現重複項目。
- 轉換在背景執行緒執行，逐檔案更新狀態與總進度，可隨時取消；寫入使用暫存檔，失敗不會留下半個 EXE。
- 介面語言：簡體中文、繁體中文、English；主題按鈕顯示點擊後切換到的外觀（如目前淺色時顯示「深色模式」），也可按 Ctrl+T，選擇會立即儲存，下次啟動保持。
- 版面自上而下：標題與核心、語言、主題、關於 → 檔案操作與包含子資料夾、同名原則 → 輸入清單（可為空）→ 待處理數量與進度 → 輸出目錄與轉換按鈕同一列。
- 「關於」頁面分六類介紹：概覽、輸出格式、核心差異（11.4 與 32.0 的差異與選擇建議）、檔案位置、快捷鍵、關於本專案（來源與原作者）。
- 設定儲存在 `%LOCALAPPDATA%\SwfToExe\settings.ini`（語言、主題、輸出目錄、核心、遞迴、同名原則、最近目錄）。
- 命令列模式可批次轉換，便於腳本呼叫。

## 建置

需要 Windows 10/11 與 .NET Framework 4.8（系統內建），不需要 .NET SDK：

```bat
swf2exe_rebuild\build.cmd
```

腳本呼叫 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，把 `kernels\` 下的兩個核心以資源嵌入，產生約 24.5 MB 的 `swf2exe_rebuild.exe`。首次啟動或轉換時，核心會釋放並驗證到 `%LOCALAPPDATA%\SwfToExe\kernels`。

## 測試

```bat
swf2exe_rebuild\run-tests.cmd
```

涵蓋 FWS/CWS 位元組一致、中文與空白路徑、非法 SWF、長路徑（>260）、去重、自動編號、設定與專案往返、內建核心提取與舊路徑去重，共 11 項。

介面與轉換流程的端對端測試（需要互動桌面，會真實轉換、切換語言並截圖）：

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:exe ^
  /out:swf2exe_rebuild\bin\flow.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:swf2exe_rebuild\kernels\flash-32.0-sa.exe,kernels.flash-32.0-sa.exe ^
  /resource:swf2exe_rebuild\kernels\flash-11.4-sa.exe,kernels.flash-11.4-sa.exe ^
  swf2exe_rebuild\src\MainForm.cs swf2exe_rebuild\src\Theme.cs swf2exe_rebuild\src\Localization.cs swf2exe_rebuild\src\Ui\*.cs ^
  swf2exe_rebuild\src\Core\*.cs swf2exe_rebuild\src\Native\*.cs swf2exe_rebuild\tests\UiFlow.cs
swf2exe_rebuild\bin\flow.exe
```

## 命令列

```
swf2exe_rebuild.exe                        開啟圖形介面
swf2exe_rebuild.exe [選項] <檔案或資料夾>...
  --out <目錄>     輸出目錄，預設 <程式目錄>\Output
  --recursive      遞迴處理資料夾
  -h, --help       顯示說明
```

命令列依設定中選擇的內建核心轉換（預設 32.0），同名輸出自動編號，不會覆寫既有檔案。

## 輸出格式

產出物 = 播放器核心 EXE（來自程式內建資源）+ SWF 原始位元組 + 8 位元組尾標：

```
[stub EXE][SWF bytes][uint32 0xFA123456][uint32 SWF 長度]
```

播放器啟動時讀取檔案末尾 8 位元組，驗證標記後定位並播放 SWF。舊版工具即採用這一格式，本專案不改寫 SWF、不修改播放器，因此輸出與舊版逐位元組一致（`FileEG.swf` 的產物 SHA-256 為 `9460DDE3…BACCB00`）。

預設使用內建的 Flash Player 32.0，可在介面切換內建的 Flash Player 11.4。核心決定能播放哪些 SWF；ZWS（LZMA 壓縮）可原樣打包，但需要支援它的核心。11.4 產出檔案約 8.9 MB，對老遊戲和舊 AS3 內容相容性最好；32.0 產出檔案約 15.5 MB，對新的 AS3 API、視訊編碼和安全修正支援更好。程式只提供這兩個內建核心，不再接受自訂播放器。

## 目錄

```
swf2exe_rebuild\
  build.cmd, run-tests.cmd
  kernels\              Flash Player 11.4 與 32.0 獨立播放器（建置時嵌入 exe）
  scripts\pack.ps1      產生 dist\swf2exe_rebuild-<版本>-win64.zip
  src\Program.cs        入口、命令列、崩潰日誌
  src\MainForm.cs       主視窗與轉換流程
  src\Theme.cs          配色、DPI、字型
  src\Localization.cs   三語文案
  src\Ui\               按鈕、下拉選單、清單、對話框等自繪控制項
  src\Core\             轉換、SWF 驗證、內建核心提取、設定、專案、拖曳收集
  src\Native\           IFileOpenDialog、Win32 呼叫
  src\assets\           manifest 與圖示
  tests\                Core 測試與介面流程測試
  docs\                 介面截圖
```

## 發行

```powershell
pwsh swf2exe_rebuild\scripts\pack.ps1
```

腳本先執行 `build.cmd`，再把 `swf2exe_rebuild.exe`、各語言 README、`THIRD-PARTY.md` 放入暫存目錄，產生：

```
dist\swf2exe_rebuild-1.1.0-win64.zip
```

壓縮包解壓即可執行，不需要安裝程式。核心已嵌入 exe，發行包不包含 `kernels\` 資料夾；執行時的核心快取位於 `%LOCALAPPDATA%\SwfToExe\kernels`，缺失或驗證失敗時會從 exe 重新釋放。更新核心需要替換原始碼目錄的 `kernels\` 檔案並重新建置。

## 版本管理

倉庫包含全部原始碼、測試、文件與兩個播放器核心（約 24 MB），`bin\` 與 `dist\` 不納入。兩個核心作為建置資源嵌入 exe，因此發行包只含單一執行檔；`kernels\` 目錄中的檔案重新命名為 `flash-11.4-sa.exe`、`flash-32.0-sa.exe`，便於辨識來源與版本。舊設定中的 `Lib\SA.exe`、`Lib\flashplayer_sa.exe` 路徑會分別對應到內建 11.4 與 32.0，不再讀取外部檔案或產生重複項目。

## 介面

![淺色](docs/screenshot-light-zh-tw.png)

![深色](docs/screenshot-dark-zh-tw.png)

清單裡每個檔案分三行顯示名稱、來源路徑與目標路徑，列尾的 × 可單獨移除：

![清單](docs/screenshot-list-zh-tw.png)

「關於」頁面（左側分類，右側捲動內容）：

![關於](docs/screenshot-about-zh-tw.png)

## 來源

- 原程式：Trong SWF to EXE Converter（`sWf2eXe.exe`），作者署名 Trong® Corporation，網站 `wWw.Trong.Tk`。
- 版權：© Trong® Corporation. All rights reserved.
- 重寫版僅複用公開的輸出格式與工作方式，不包含原程式的程式碼；原始程式的版權歸其作者所有。
