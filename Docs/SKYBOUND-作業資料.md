# SKYBOUND（躍向天際）作業說明與驗收依據

這是一款 Unity 2D 物理跳躍遊戲。玩家操控金眼黑貓，從夜空下的第一座雲朵往上跳，在第 9 座雲啟用檢查點，最後碰到第 16 座雲上的旗幟。

## 啟動與操作

使用 Unity 6000.6.4f1 開啟 HW8，載入 [GameScene](../Assets/Skybound/Generated/Scenes/GameScene.unity)，按 Play 並讓 Game 視窗保持焦點。場景和 Prefab 已建好，不需要執行生成選單。

| 操作 | 效果 |
|---|---|
| ←、→ | 水平移動及轉身。空中也能調整落點。 |
| Space | 腳下有支撐時起跳。在彈跳雲落地時會自動彈起。 |
| 踩上第 9 座雲 | 圖示變成「已存點」。此後摔到存點下方或觸電會回到存點中央。 |
| 碰到終點旗幟 | 進入 [ClearScene](../Assets/Skybound/Generated/Scenes/ClearScene.unity) 並播放過關音效。 |
| 點擊結算畫面 | 重新載入遊戲，回到起點並重設存點。 |

前半段從普通雲開始，接著練習移動、消失及冰面滑行。後半段要從移動雲轉回中央，利用第 12 座彈跳雲跨越 4.85 單位的高差。第 14 座是安全的普通雲，可先觀察第 15 座雷電雲，等放電結束再出發。

## 六種雲朵

全關使用 [六種雲朵 Prefab](../Assets/Skybound/Generated/Clouds)，共 16 座。第 9 座是掛上檢查點元件的普通雲。各平台皆有 Rigidbody2D 及 BoxCollider2D，碰撞盒尺寸為 2.55 × 0.44，中心向上偏移 0.17。移動雲使用 Kinematic，其餘使用 Static。

| 種類與位置 | 實作與回饋 |
|---|---|
| 普通雲 01、02、03、05、07、09、11、13、14、16 | 銀白色固定平台，以碰撞盒支撐玩家。移動雲及彈跳雲上方的接應平台另有 PlatformEffector2D，允許玩家由下往上穿過。 |
| 移動雲 04、10 | 天空藍雙箭頭。MovingCloud 在 FixedUpdate 以 MovePosition 往返，速度 1.2，沿 X 軸相對起始點左右各移動 0.55。玩家站上後，水平速度加上平台當步的實際速度。 |
| 消失雲 06 | 淡金沙漏。VanishingCloud 只在從上方踩踏時啟動，離開後繼續閃爍淡出。1.5 秒後停用圖片與碰撞盒，隱藏 3 秒再用 Physics2D.OverlapBox 檢查。玩家仍在範圍內就延後恢復。 |
| 冰凍雲 08 | 淺藍雪花。Ice.physicsMaterial2D 的摩擦力與彈性均為 0。IceCloud 提供加速度 21、減速度 4，玩家用 MoveTowards 調整水平速度，鬆鍵後仍會滑行。離開冰面就恢復一般控制。 |
| 彈跳雲 12 | 青綠向上箭頭。BounceCloud 清除垂直速度，以 18.38 的衝量向上彈起並發射 24 個粒子。相同質量和重力下，理想跳高與初速平方成正比，因此採用普通衝量 13 的約 √2 倍。 |
| 雷電雲 15 | 靛紫閃電。ThunderCloud 依序循環安全 2.5 秒、閃爍預警 0.7 秒、放電 0.8 秒。放電開始時仍在接觸或放電中碰到都會觸發 Respawn。 |

## 課程實作對照

- **物理設定**　Physics 2D 重力為 (0, −9.81)，固定步長 0.02 秒。玩家使用 Dynamic Rigidbody2D，質量 1、Gravity Scale 3、凍結 Z 軸旋轉、連續碰撞偵測，搭配半徑 0.42 的 CircleCollider2D。一般水平速度為每秒 6 單位。
- **輸入與起跳**　Input System 1.20.0 在 Update 讀取方向鍵與 Space。FixedUpdate 設定 linearVelocityX，以 GetContacts 檢查支撐法線的 Y 分量大於 0.7，且垂直速度不高於 0.05 時才接受手動起跳。Jump 呼叫 Rigidbody2D.AddForce，使用 ForceMode2D.Impulse，同步播放音效。
- **翻轉與動畫**　根物件的 localScale.x 依方向設為 −1 或 +1。Cat 子物件的 Animator 使用 [Cat.controller](../Assets/Skybound/Generated/Animation/Cat.controller)。Walking 布林值控制 Idle 和 Walk 轉換。[Walk.anim](../Assets/Skybound/Generated/Animation/Walk.anim) 以每秒 9 格循環播放 cat_walk1、cat_walk2、cat_walk3、cat_walk2；停止輸入後回到 cat_idle。
- **相機與重生**　相機在 LateUpdate 將 Y 設為玩家 Y 加 2，X 維持 0，Z 維持 −10。開始時跌到出生點下方 6 單位會重生。存點啟用後改為存點下方 1.5 單位。重生時清空速度和未處理的跳躍輸入。
- **場景切換**　旗幟使用勾選 Is Trigger 的 BoxCollider2D。PlayerController.OnTriggerEnter2D 確認 GoalFlag 後呼叫 SceneManager.LoadScene。ClearScreen 讀取 Pointer 按下事件重玩。

## 主要程式與素材來源

| 檔案 | 工作內容 |
|---|---|
| [PlayerController.cs](../Assets/Skybound/Scripts/PlayerController.cs) | 讀取輸入、判斷腳下支撐、控制水平速度、跳躍、翻轉、動畫、存點與重生，並處理碰旗切換場景。 |
| [CameraFollow.cs](../Assets/Skybound/Scripts/CameraFollow.cs)、[SkyBackdrop.cs](../Assets/Skybound/Scripts/SkyBackdrop.cs) | 跟隨高度、保持天空圖片比例並適配視窗。 |
| [GoalFlag.cs](../Assets/Skybound/Scripts/GoalFlag.cs)、[ClearScreen.cs](../Assets/Skybound/Scripts/ClearScreen.cs) | 辨識終點旗幟，並在結算場景接收點擊。 |
| [Clouds 資料夾](../Assets/Skybound/Scripts/Clouds) | LandingCloud.cs 以碰撞法線判斷上方踩踏並防止重複觸發。CheckpointCloud.cs 設定重生點及更換圖示。MovingCloud.cs、VanishingCloud.cs、IceCloud.cs、BounceCloud.cs、ThunderCloud.cs 分別實作五種特殊機制。 |
| [Editor 工具](../Assets/Editor) | SkyboundBuilder.cs 建立基本場景、動畫、音效引用與 UI。SkyboundPhase2.cs 建立各種雲朵和材質。SkyboundPhase3.cs 配置正式路線。執行前兩階段的生成選單會改變目前關卡。 |

- [SkyboundArt.cs](../Tools/SkyboundArt.cs) 使用 C# 與 System.Drawing 繪製原創貓咪、連續走路影格、雲朵、天空、旗幟和結算圖。[SkyboundSigns.cs](../Tools/SkyboundSigns.cs) 產生操作與存點提示。圖片上的文字使用 Georgia、Microsoft JhengHei 和 Segoe UI，遊戲左上標題使用 Unity 內建 LegacyRuntime 字型。
- [CloudArt.cs](../Assets/Editor/CloudArt.cs) 用程式繪製特殊雲朵圖案及粒子星光。特殊雲沿用原始雲圖並調整顏色。專案使用 URP 2D 及 Unity 粒子系統。
- [Jump.wav 和 Clear.wav](../Assets/Skybound/Audio) 由 OpenAI Sound 生成。跳躍音效經裁切及音量調整，長 0.43 秒；過關音效長 1.5 秒。開發過程使用 Codex 協助撰寫程式、產生素材與執行測試。

## 第五階段實測

使用 Unity Editor Play Mode、Input System 虛擬鍵盤與滑鼠。先在執行期間把角色放到指定平台測試單項機制，再回到起點，逐台以按鍵輸入通關。正式場景未保存測試時的瞬間位置或物理參數。詳見[實測紀錄](PlayMode-test.txt)。

| 檢查 | 結果 |
|---|---|
| 專案完整性 | 掃描 Assets 下 4 個場景與 9 個 Prefab，共 230 個元件，未發現 Missing Script 或失效的序列化物件引用。清除臨時測試腳本後編譯成功，Console 顯示 0 錯誤、0 警告。 |
| 操作及動畫 | 確認左右轉身、Idle 與 Walk 狀態、動畫素材順序、Space 起跳及落地。空中再次按 Space 未產生第二次跳躍。 |
| 移動與消失 | 移動雲承載期間量到相對偏移 0。消失雲離開後繼續倒數，隱藏時圖像和碰撞都停用。刻意重疊時未恢復，離開後兩者都恢復。 |
| 彈跳及滑行 | 彈跳雲實測上升約 5.56 單位。起點正上方有另一座雲，原地跳實測約 2.51，受頂部空間限制，不能用兩者比值代表無遮擋跳高。冰面初速 4，放開方向約 0.2 秒後仍有 3.2 的速度。 |
| 重生及相機 | 起點掉落回到 (0, 0.42)。第 9 座存點生效後，掉落與等到雷電放電都回到 (0, 16.58)，相機回到 (0, 18.58, −10)。 |
| 通關和重玩 | 觸電後重爬成功，碰旗進入原版結算畫面。一般跳躍、彈跳及過關音效均觀察到播放進度。點擊後載入 GameScene，角色回到起點，檢查點恢復未啟用。 |

Build Profiles 共用場景清單依序為 GameScene（索引 0）、ClearScene（索引 1）、SampleScene（索引 2）。前兩者構成遊戲流程，保留原本的範例場景。專案的 Assets、Packages、ProjectSettings 和必要的 .meta 檔應一併保留。[.gitignore](../.gitignore) 排除 Unity 快取、暫存、使用者偏好與一般建置輸出。

**尚未驗證**　未建立或測試獨立執行檔，未在其他電腦重新匯入專案。此次未做真人鍵鼠通關計時、多種螢幕比例的完整檢查或實體揚聲器音量評估。測試紀錄中的自動操作時間不代表一般玩家的通關時間。

## 還原後的結算畫面

沿用第四階段之前的圖片、位置、尺寸及半透明遮罩，保留第四階段的過關音效。[檢視 Unity Play Mode 原始截圖](ClearScene.png)。

