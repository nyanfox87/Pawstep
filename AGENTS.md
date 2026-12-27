# 新增 Pawstep 角色

- 每個角色一個 `src/Models/<角色代號>.cs`。在 `partial class Sculpt` 裡定義 `ModelSpec`，再把它加入 [ModelCatalog.cs](src/Rendering/ModelCatalog.cs) 的 `Catalog.All`。
- 換貓咪花色可照 [Marmalade.cs](src/Models/Marmalade.cs) 共用 `CatBody`。新造型可參考 [FoxGirl.cs](src/Models/FoxGirl.cs)，以 `+Y` 向上、`+Z` 朝前，用 `Oval`、`Rod` 或 `Loft` 分開畫頭、身體、四肢和尾巴。依 `Pose3D` 擺姿勢，`neutral` 時畫出供 GLB 匯出的站姿。
- 動作要有待機眨眼與正面搖尾巴、轉身、走跑與急煞滑行、點擊、拖移、前後滾翻、眩暈原地倒下與起身追趕、睡覺與醒來。停下時保留朝向。
- 完成後執行 `powershell.exe -NoProfile -File .\src\Build.ps1`，確認新角色可從選單切換。
