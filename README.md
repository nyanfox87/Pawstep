# Pawstep 小爪步

**Windows 10 / 11**　·　C# / .NET Framework　·　[MIT License](LICENSE)

讓狐狸娘或貓咪在 Windows 桌面上追著你的滑鼠跑。拉開距離時，牠會加快腳步。突然停手，牠會滑一小段才站穩。靜止五秒，牠就在原地睡著。

> [!CAUTION]
> **Pawstep 的靈感來自 [Cat Cursor](https://www.catcursor.space/)。**
>
> 你停下來想事情，小貓就趁機打個盹。謝謝原作者的巧思，讓每天都在用的滑鼠游標，變成了陪在身邊的小夥伴。
>
> 如果你也喜歡這個點子，歡迎[到官網看看原作](https://www.catcursor.space/)，多多支持原作者的創意與付出！🐾
>
> ---
>
> **狐狸娘** 為非官方同人二創，原作者為 [@naga_U_](https://x.com/naga_U_)。若原作者要求，將立即下架。

[![狐狸娘、月牙黑貓、蜜橘虎斑和雪白虎斑正面搖尾巴](docs/media/Tail.gif)](docs/media/Pawstep.mp4)

**[觀看九段動作示範（MP4，約 29 秒）](docs/media/Pawstep.mp4)**　·　[連續追趕示範](docs/media/Preview.gif)　·　[新增模型](AGENTS.md)

<details>
<summary>在支援影片的閱讀器內播放完整示範</summary>

<video controls muted playsinline preload="none" width="960" src="docs/media/Pawstep.mp4" poster="docs/media/Tail.gif"></video>

若畫面無法播放，請[開啟 MP4 檔案](docs/media/Pawstep.mp4)，或往下看動作圖鑑。

</details>

## 下載與開始使用

在 [GitHub Releases](https://github.com/nyanfox87/Pawstep/releases/latest) 的 **Assets** 中選一個 EXE 即可。兩版都有狐狸娘、月牙黑貓、蜜橘虎斑和雪白虎斑，預設是狐狸娘。

| 下載檔案 | 使用方式 |
| --- | --- |
| [**`Pawstep-Portable.exe`**](https://github.com/nyanfox87/Pawstep/releases/latest/download/Pawstep-Portable.exe) | 免安裝，雙擊就能跑。圓點和角色都在單一 EXE 內，不需要另存任何檔案。 |
| [**`Pawstep-Setup.exe`**](https://github.com/nyanfox87/Pawstep/releases/latest/download/Pawstep-Setup.exe) | 繁中安裝精靈，安裝到目前的 Windows 帳戶。可以選安裝位置和桌面捷徑，另附獨立游標與 GLB 模型。 |

已經開啟其中一版時，請先在通知區域結束 Pawstep，再切換或更新。若下載的是 **Source code** 壓縮檔，請參考下方的[建置步驟](#從原始碼建置)。

### 操作

- **圓點模式**會暫時將 Windows「一般選擇」指標換成小黑點，圓心就是點擊位置。正常結束時，若你沒有另換指標，Pawstep 會還原先前的指標。
- **保留原指標**可從開始功能表選「Pawstep（保留原指標）」。免安裝版可在 PowerShell 執行 `.\Pawstep-Portable.exe --keep-cursor`。
- 在**通知區域的貓臉圖示**上按右鍵可換角色、大小、速度和急煞靈敏度。按兩下暫停或繼續。要退出時選「結束 Pawstep」。
- **解除安裝**請使用 Windows 設定中的「已安裝的應用程式」或「應用程式與功能」。免安裝版結束後直接刪除 EXE 即可。

兩版皆未經數位簽章。要核對下載檔，可將 PowerShell 的 `Get-FileHash .\Pawstep-Portable.exe -Algorithm SHA256` 結果與同一版的 `SHA256SUMS.txt` 比對。安裝版請將檔名換成 `Pawstep-Setup.exe`。

## 動作圖鑑

| 跑步與 3D 轉向 | 慢速與快速追趕 |
| :---: | :---: |
| ![狐狸娘的正面、跑步和原地轉身](docs/media/FoxGirl.gif) | ![同一條滑鼠路徑下兩種速度的差異](docs/media/Speed.gif) |
| 跑得越快，步幅越大、步頻越高。腳落地時身體下沉，尾巴慢半拍跟著起伏。 | 預設「慢」會先落後，距離拉大時持續加速。「快」會緊跟滑鼠。 |

| 點擊 | 拖移 |
| :---: | :---: |
| ![按一下滑鼠，狐狸娘揮袖，蜜橘虎斑拍爪](docs/media/Click.gif) | ![按住滑鼠繞行，狐狸娘跟著拖移方向轉身](docs/media/Drag.gif) |
| 按一下滑鼠，狐狸娘會揮袖，貓咪會伸爪。 | 按住滑鼠移動，角色會伸手抓住並轉向。停住或放開時保留最後的角度。 |

| 急煞滑行 | 前滾翻與後滾翻 |
| :---: | :---: |
| ![狐狸娘向前伸腳，貓咪撐開前爪，滑行後站穩](docs/media/Brake.gif) | ![相同滾輪方向下，正面與背面的翻滾方向相反](docs/media/Rolls.gif) |
| 快速移動後突然停手，角色追近時會滑行煞車。靈敏度有「標準、高、最高」，預設為「高」。 | 面向你時，滾輪往下是前滾翻、往上是後滾翻。背向你時方向互換，頁面仍能正常捲動。 |

| 眩暈、倒地與起身 | 睡覺與喚醒 |
| :---: | :---: |
| ![角色繞圈後出現螺旋眼和星星，原地仰倒再起身](docs/media/Dizzy.gif) | ![狐狸娘和月牙黑貓閉眼睡著，點一下便醒來](docs/media/Sleep.gif) |
| 約 2.5 秒內同方向畫三個大圓，角色會在原地暈倒。約三秒後起身，從小步逐漸加速追上。 | 靜止五秒後會睡著。移動或點擊就能喚醒，也能從選單調整睡著時的透明度。 |

<details>
<summary>從起跑、轉彎到暈倒再追上的連續示範</summary>

![同一次操作中的起跑、轉向、暈倒、起身與追趕](docs/media/Preview.gif)

</details>

## 模型與游標

每個角色有自己的 C# 模型檔。三隻貓共用 [CatRig.cs](src/Rendering/CatRig.cs) 的身體和四足步態，毛色、花紋選擇和游標配色分別放在自己的檔案裡。狐狸娘的頭髮、服裝、四肢和尾巴集中在一個檔案。

| 角色 | 模型原始碼 | 建置後的獨立模型 |
| --- | --- | --- |
| 狐狸娘 | [FoxGirl.cs](src/Models/FoxGirl.cs) | `Models/FoxGirl.glb` |
| 月牙黑貓 | [Midnight.cs](src/Models/Midnight.cs) | `Models/Midnight.glb` |
| 蜜橘虎斑 | [Marmalade.cs](src/Models/Marmalade.cs) | `Models/Marmalade.glb` |
| 雪白虎斑 | [Snow.cs](src/Models/Snow.cs) | `Models/Snow.glb` |

桌面程式透過透明、可穿透點擊的視窗即時繪製 3D 角色。跟隨、煞車和翻滾由滑鼠輸入驅動。要修改外觀，請編輯 `src/Models` 下的檔案後重新建置。

- **獨立模型**可用支援 glTF 2.0 的工具開啟。每個 `.glb` 包含分件網格、材質和一段 `Idle` 待機動畫。桌面互動由程式計算，外部檢視器的燈光和描邊也可能不同。
- **獨立游標**放在 `Cursors`。`.cur` 是靜態圖案，`.ani` 會循環眨眼、擺尾。兩者都可以單獨套用。要讓角色追著滑鼠跑，請啟動互動版。

## 從原始碼建置

使用 Windows 10 或 11、Windows PowerShell 與 .NET Framework 4.x 內建的 `csc.exe`。測試會呼叫 Windows 的游標與視窗 API，請在桌面工作階段執行。若正在執行同一個輸出目錄的 Pawstep，先從通知區域結束它。

### 免安裝版

在專案根目錄執行下列命令。一般建置無須額外下載工具。

```powershell
powershell.exe -NoProfile -File .\src\Build.ps1
```

[Build.ps1](src/Build.ps1) 會產生 `dist/Pawstep-Portable.exe`、`Cursors/` 和 `Models/`，並測試游標、腳步、轉向和各項動作。看到 `Pawstep is ready.` 即可執行。加上 `-Smoke` 可額外測試啟動、暫停、繼續和結束。

### 製作兩種發行檔

先準備 [NSIS 3](https://nsis.sourceforge.io/Download)。`-Setup` 會建置免安裝版，接著將同一個執行檔、游標、模型、說明和授權包進安裝精靈。

```powershell
powershell.exe -NoProfile -File .\src\Build.ps1 -Smoke -Setup
```

若 NSIS 未安裝在預設位置，可加上 `-MakeNSIS "D:\Tools\NSIS\makensis.exe"` 指定編譯器。將以下三個檔案放到同一個 GitHub Release。

```text
dist/
├── Pawstep-Portable.exe
├── Pawstep-Setup.exe
└── SHA256SUMS.txt
```

### 更新示範影片

讓 PowerShell 找得到支援 `libx264` 的 `ffmpeg.exe`，再執行下列命令。一般建置和使用不需要 FFmpeg。

```powershell
powershell.exe -NoProfile -File .\src\Previews\BuildPreviews.ps1
```

## 原始碼導覽

| 資料夾 | 內容 |
| --- | --- |
| [Models](src/Models) | 每個角色的造型和配色。新增角色請看 [AGENTS.md](AGENTS.md)。 |
| [Rendering](src/Rendering) | [角色清單](src/Rendering/ModelCatalog.cs)、共用骨架、幾何、光影、描邊與特效。 |
| [Motion](src/Motion) | 跟隨、步態、急煞、滾翻、眩暈與起身。 |
| [Desktop](src/Desktop) | 主程式、通知區域選單、滑鼠事件、透明視窗和圓點啟動器。 |
| [Assets](src/Assets) | 游標、動畫游標與應用程式圖示。 |
| [Export](src/Export) | 將角色的幾何形狀和顏色匯出成 GLB。 |
| [Previews](src/Previews) | 以桌面版的繪圖與動作程式產生 [README 示範檔](docs/media)。 |
| [Installer](src/Installer) | 安裝精靈、捷徑、解除安裝與發行檔校驗碼。 |
| [Tests](src/Tests) | 驗證游標、動作與視窗。 |

## 授權

Pawstep 的程式碼採用 [MIT License](LICENSE)。Copyright © 2026 nyanfox87。

可自由使用、修改、再散布與商用。散布本軟體的複本或主要部分時，請一併保留著作權及授權聲明。可從通知區域選單的「關於與授權」查看全文。

狐狸娘的原角色與原始參考圖權利歸原權利人所有。上述 MIT 授權不涵蓋這些第三方權利。本專案未收錄原始參考圖。
