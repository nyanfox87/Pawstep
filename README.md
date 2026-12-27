# Pawstep 小爪步

**Windows 10 / 11**　·　C# / .NET Framework　·　[MIT License](LICENSE)

Pawstep 是一款 Windows 桌面寵物程式。移動滑鼠時，狐狸娘或貓咪會追著游標跑，落後越多就跑得越快。滑鼠一停，角色有時還會來不及煞車，往前滑一小段才站穩。

> [!CAUTION]
> **Pawstep 的靈感來自 [Cat Cursor](https://www.catcursor.space/)。**
>
> 原作裡的小貓會追著游標跑。滑鼠停久了，牠還會趴下來打個盹。
>
> 謝謝原作者的巧思！如果你也喜歡這個點子，歡迎[去購買 Cat Cursor](https://www.catcursor.space/)，多多支持原作者的創作。🐾
>
> ---
>
> **狐狸娘**模型是非官方同人二創作品。原角色由 [@naga_U_](https://x.com/naga_U_) 創作。若原作者要求，將立即下架。

[![狐狸娘、月牙黑貓、蜜橘虎斑和雪白虎斑面向鏡頭搖尾巴](docs/media/Tail.gif)](docs/media/Pawstep.mp4)

**[觀看 9 段動作示範（MP4，約 29 秒）](docs/media/Pawstep.mp4)**　·　[跟隨游標示範（GIF）](docs/media/Preview.gif)　·　[如何新增模型](AGENTS.md)

<details>
<summary>展開觀看示範影片</summary>

<video controls muted playsinline preload="none" width="960" src="docs/media/Pawstep.mp4" poster="docs/media/Tail.gif"></video>

如果影片無法播放，可以[直接開啟 MP4 檔](docs/media/Pawstep.mp4)，或往下看「動作圖鑑」。

</details>

## 下載與開始使用

兩個版本都可以從下表或 [GitHub Releases](https://github.com/nyanfox87/Pawstep/releases/latest) 的 **Assets** 下載。想先試試看，選免安裝版就好。預設角色是狐狸娘，也可以換成月牙黑貓、蜜橘虎斑或雪白虎斑。

| 下載檔案 | 版本說明 |
| --- | --- |
| [**`Pawstep-Portable.exe`**](https://github.com/nyanfox87/Pawstep/releases/latest/download/Pawstep-Portable.exe) | **免安裝版**　按兩下就能啟動。角色和圓點游標都已內建，只需下載這一個檔案。 |
| [**`Pawstep-Setup.exe`**](https://github.com/nyanfox87/Pawstep/releases/latest/download/Pawstep-Setup.exe) | **安裝版**　透過繁體中文安裝精靈選擇安裝位置，也可以建立桌面捷徑。程式只會安裝在目前的 Windows 帳戶，另附游標檔和 GLB 模型。 |

更新或切換版本前，請先在工作列通知區域的貓臉圖示上按右鍵，選擇「結束 Pawstep」。如果下載的是 **Source code** 壓縮檔，請依照下方的[建置步驟](#從原始碼建置)自行編譯。

### 操作

- Pawstep 預設會把 Windows 的「一般選擇」指標換成**小黑點**，圓心就是點擊位置。正常結束程式後，指標會恢復原狀。如果你中途換了指標，Pawstep 會保留你的設定。
- 想**保留原本的指標**，可以從開始功能表開啟「Pawstep（保留原指標）」。若使用免安裝版，請在執行檔所在的資料夾開啟 PowerShell，執行 `.\Pawstep-Portable.exe --keep-cursor`。
- 在通知區域的**貓臉圖示**上按右鍵，就能切換角色，調整大小、速度和急煞靈敏度。按兩下圖示可暫停跟隨，再按兩下就會繼續。
- 要**解除安裝**，請到 Windows 設定的「已安裝的應用程式」或「應用程式與功能」中移除 Pawstep。免安裝版只要結束程式，再刪除 EXE 檔即可。

兩個版本都沒有數位簽章。若要檢查檔案是否下載完整，可在 PowerShell 執行 `Get-FileHash .\Pawstep-Portable.exe -Algorithm SHA256`，再與同一版本的 `SHA256SUMS.txt` 比對。安裝版請將指令中的檔名換成 `Pawstep-Setup.exe`。

## 動作圖鑑

| 跑步與 3D 轉身 | 跟隨速度 |
| :---: | :---: |
| ![狐狸娘面向鏡頭，接著跑步、轉身](docs/media/FoxGirl.gif) | ![游標沿著同一條路線移動，角色分別以兩種速度跟隨](docs/media/Speed.gif) |
| 角色會跟著游標轉身，跑得越快，步伐就越大、越急。每一步落地時，身體都會稍微下沉，尾巴慢半拍跟著擺動。 | 跟隨速度預設為「慢」。角色一開始會稍微落後，離游標越遠就跑得越快。調成「快」之後，角色會緊跟著游標。 |

| 點擊 | 拖曳 |
| :---: | :---: |
| ![按一下滑鼠，狐狸娘揮動衣袖，蜜橘虎斑伸爪輕拍](docs/media/Click.gif) | ![拖曳滑鼠繞圈，狐狸娘跟著轉身](docs/media/Drag.gif) |
| 按一下滑鼠，狐狸娘會揮揮衣袖，貓咪則會伸出前爪拍一下。 | 拖曳時，角色會伸手抓住游標，跟著滑鼠轉身。停下來或放開滑鼠鍵後，角色會繼續面向剛才的方向。 |

| 急煞與滑行 | 前滾翻與後滾翻 |
| :---: | :---: |
| ![狐狸娘伸腳、貓咪張開前爪，往前滑了一小段才停下來](docs/media/Brake.gif) | ![滾輪往同一方向捲動，角色轉身前後的翻滾方向正好相反](docs/media/Rolls.gif) |
| 快速移動滑鼠後突然停下，角色追上游標時就可能急煞。「急煞靈敏度」預設為「高」，另有「標準」和「最高」可選。靈敏度越高，越容易看到滑行動作。 | 角色面向你時，向下捲動滾輪會前滾翻，向上則會後滾翻。背對你時，方向剛好相反。角色翻滾時，頁面仍會照常捲動。 |

| 眩暈、倒地與起身 | 睡覺與喚醒 |
| :---: | :---: |
| ![角色轉得頭昏眼花，頭上冒出星星，接著在原地仰倒再起身](docs/media/Dizzy.gif) | ![狐狸娘和月牙黑貓閉上眼睛睡著，按一下滑鼠就醒來](docs/media/Sleep.gif) |
| 試著在 2.5 秒內用滑鼠朝同一個方向畫三個大圈。角色會在原地暈倒，約三秒後爬起來，先小跑幾步，再加速追上游標。 | 五秒沒動滑鼠，角色就會睡著。移動滑鼠或按一下就能喚醒角色。若不想讓角色變淡，可在選單中取消勾選「睡著時半透明」。 |

<details>
<summary>展開動圖，看角色暈倒後怎麼追上游標</summary>

![角色追著游標轉彎，繞圈後暈倒，起身後再加速追上游標](docs/media/Preview.gif)

</details>

## 模型與游標

每個角色都有獨立的 C# 模型檔。三隻貓共用 [CatRig.cs](src/Rendering/CatRig.cs) 裡的骨架和步態，各自的模型檔則定義了毛色、花紋和游標配色。狐狸娘的頭髮、服裝、四肢和尾巴都定義在同一個檔案中。

| 角色 | 模型原始碼 | 匯出的模型檔 |
| --- | --- | --- |
| 狐狸娘 | [FoxGirl.cs](src/Models/FoxGirl.cs) | `Models/FoxGirl.glb` |
| 月牙黑貓 | [Midnight.cs](src/Models/Midnight.cs) | `Models/Midnight.glb` |
| 蜜橘虎斑 | [Marmalade.cs](src/Models/Marmalade.cs) | `Models/Marmalade.glb` |
| 雪白虎斑 | [Snow.cs](src/Models/Snow.cs) | `Models/Snow.glb` |

Pawstep 會根據滑鼠操作，在透明視窗中即時繪製 3D 角色。即使角色擋住了畫面上的按鈕，你仍然可以直接點擊那個按鈕。想修改角色的外觀，請編輯 `src/Models` 裡對應的 C# 檔案，再重新建置。

- **GLB 模型**可以用支援 glTF 2.0 的工具開啟。每個 `.glb` 檔都包含各部位的網格、材質和一段待機動畫（`Idle`）。跟隨游標、急煞和翻滾等動作由 Pawstep 即時計算。用其他工具開啟模型時，光影和輪廓線也可能略有不同。
- **游標檔**放在 `Cursors` 資料夾，可以單獨套用到 Windows。`.cur` 是靜態游標，`.ani` 則會循環播放眨眼和搖尾巴的動畫。想讓角色追著游標跑，請啟動 Pawstep。

## 從原始碼建置

請在 Windows 10 或 11 上開啟 Windows PowerShell。建置腳本使用 .NET Framework 4.x 隨附的 C# 編譯器 `csc.exe`。測試會呼叫 Windows 的游標和視窗 API，因此需要在桌面環境中執行。若 `dist` 裡的 Pawstep 正在執行，請先從通知區域結束程式。

### 免安裝版

在專案根目錄執行以下指令即可，無須另外安裝工具。

```powershell
powershell.exe -NoProfile -File .\src\Build.ps1
```

[Build.ps1](src/Build.ps1) 會產生 `dist/Pawstep-Portable.exe`，並將游標和模型分別存到 `Cursors/` 和 `Models/`。腳本會自動測試游標、步態、轉向和各種動作。看到 `Pawstep is ready.` 就表示建置完成。在指令後加上 `-Smoke`，還可以測試程式能否正常啟動、暫停、繼續和結束。

### 製作兩種發行檔

請先安裝 [NSIS 3](https://nsis.sourceforge.io/Download)，再執行以下指令。加上 `-Setup` 後，腳本會先建置免安裝版，再將同一個執行檔連同游標、模型、使用說明和授權檔打包成安裝程式。

```powershell
powershell.exe -NoProfile -File .\src\Build.ps1 -Smoke -Setup
```

若 NSIS 裝在其他位置，可在指令後加上 `-MakeNSIS "D:\Tools\NSIS\makensis.exe"`，並將路徑換成 `makensis.exe` 的實際位置。發布新版本時，請將 `dist` 裡的三個檔案上傳到同一個 GitHub Release。

```text
dist/
├── Pawstep-Portable.exe
├── Pawstep-Setup.exe
└── SHA256SUMS.txt
```

### 更新示範影片

只有重新製作示範影片和動圖時才需要 FFmpeg。請選用支援 `libx264` 的版本，將 `ffmpeg.exe` 所在的資料夾加入 `PATH`，然後在專案根目錄執行以下指令。

```powershell
powershell.exe -NoProfile -File .\src\Previews\BuildPreviews.ps1
```

## 原始碼導覽

| 資料夾 | 用途 |
| --- | --- |
| [Models](src/Models) | 定義每個角色的外觀和配色。新增角色的步驟請見 [AGENTS.md](AGENTS.md)。 |
| [Rendering](src/Rendering) | 維護[角色清單](src/Rendering/ModelCatalog.cs)和共用骨架，繪製 3D 模型、光影、輪廓線和特效。 |
| [Motion](src/Motion) | 控制角色的移動和步伐，處理急煞、翻滾、眩暈和起身等動作。 |
| [Desktop](src/Desktop) | 包含主程式和圓點游標啟動程式，負責處理滑鼠輸入、透明視窗和通知區域選單。 |
| [Assets](src/Assets) | 產生靜態游標、動畫游標和程式圖示。 |
| [Export](src/Export) | 將角色模型和材質匯出成 GLB 檔。 |
| [Previews](src/Previews) | 使用桌面版的繪圖和動作程式碼，製作 [README 中的影片和動圖](docs/media)。 |
| [Installer](src/Installer) | 製作安裝程式、設定捷徑和解除安裝流程，並計算發行檔的 SHA-256 雜湊值。 |
| [Tests](src/Tests) | 測試滑鼠游標、角色動作和視窗行為。 |

## 授權

Pawstep 的程式碼採用 [MIT License](LICENSE)。Copyright © 2026 nyanfox87。

你可以自由使用、修改及散布程式碼，也可以用於商業用途。散布軟體的複本或其中的重要部分時，請一併保留著作權及授權聲明。要查看授權全文，請在通知區域的貓臉圖示上按右鍵，選擇「關於與授權」。

狐狸娘的原始角色設計和參考圖仍屬原權利人所有，不在 MIT 授權範圍內。本專案未收錄原始參考圖。
