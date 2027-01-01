# 全車升弓（All Pantographs Up）

Cities: Skylines II 的程式模組。原版遊戲裡，固定編組的列車就算有好幾支集電弓，也只會升起最前面那一支。這個模組讓你指定的列車升起全部集電弓，遊戲原本的升降動畫照常。

**下載：[Paradox Mods 的「全車升弓」模組頁](https://mods.paradoxplaza.com/mods/174882/Windows)**（模組編號 174882）

English: [README.md](README.md)

![上面是原版，只升一支；下面裝了模組，全部升起。電腦算圖。](docs/images/before-after.jpg)

*圖片是電腦算圖，不是遊戲截圖。*

## 選擇列車

**安裝後，請打開遊戲選項，選「全車升弓」，再打開想要的列車。** 模組不會自動打開任何列車。在你選好之前，所有列車都照原版。

## 哪些列車可以打開

- 有兩支以上集電弓的固定編組客運列車、貨運列車和地鐵列車，原版和 Paradox Mods 上的都算。集電弓本身要會動。
- 清單裡沒有路面電車。也沒有機車頭牽引的列車，因為原版就會升起它們全部的集電弓。

在遊戲裡測試過的列車：作者自己的 EMU3000、EMU900 和 E1000 PP 自強號。

## 設定

- **啟用模組**：總開關。關閉時，所有列車都照原版，選好的列車會保留。
- **新安裝的列車自動打開**：打開後，之後新裝的列車一開始就是打開的。這個選項預設關閉。
- **全部打開**和**全部關閉**：一次改變整份清單。
- **每款列車一個開關**：共用同一種集電弓車廂的列車會一起切換，開關的說明會列出是哪幾款。

改了設定後，可能不會立刻看到效果。正在跑的列車可能要等狀態改變才會生效，例如下次到站停靠之後。

## 安裝

在 [Paradox Mods](https://mods.paradoxplaza.com/mods/174882/Windows) 訂閱就可以。要手動安裝的話，先關閉遊戲，再把整個 `AllPantographsUp` 資料夾複製到

`%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\`

兩種方式只能選一種。兩種都用的話，遊戲會找到兩份同樣的模組。

## 原理

遊戲的 `TransportTrainAISystem.UpdatePantograph` 會從車頭往車尾檢查，升起第一支集電弓後，如果那節車的預製件有 `TrainFlags.MultiUnit` 旗標就停下來。在 1.7.0f1 版，遊戲只有這裡會讀這個旗標。[`PantographSystem`](src/PantographSystem.cs) 會把選定列車的集電弓車廂清掉這個旗標，並更新當時城市裡的列車，其他都由遊戲自己處理。列車拿到下一段路線（通常是離站時）或折返時，遊戲會重新決定一次。從存檔載入的列車，在那之前會維持存檔時的狀態。

- 沒有使用 Harmony 修補。
- 只有列車資產或設定改變時才會動作，其他每一幀只檢查一次就結束。
- 不會在存檔裡寫入資料。設定存在 `ModsSettings\AllPantographsUp\AllPantographsUp.coc`。
- 紀錄檔是 `Logs\AllPantographsUp.log`。

## 建置

需要 .NET SDK 8 以上和已安裝的遊戲，不需要 Visual Studio、Unity 或遊戲的模組工具鏈。

```
dotnet build -c Release -p:ManagedPath="C:\Program Files (x86)\Steam\steamapps\common\Cities Skylines II\Cities2_Data\Managed"
```

成品在 `bin\package\AllPantographsUp`。建置不會自動安裝，也不會上架。

## 測試

```
bash tests/offline/run.sh "/path/to/Cities Skylines II/Cities2_Data/Managed"
```

不用開遊戲，就能讓模組和遊戲自己的列車、設定、選項頁程式一起執行。需要 .NET SDK 8。腳本只讀取遊戲檔案，修改和執行的都是 `tests/offline/run` 裡的副本，請不要提交或分享那個資料夾。

這項測試不會畫出畫面，所以還是要進遊戲看過。遊戲每次更新後請重跑一次。

## 上架

1. 先建置，再更新 [`Properties/PublishConfiguration.xml`](Properties/PublishConfiguration.xml) 裡的 `ModVersion` 和 `ChangeLog`。
2. 在遊戲裡登入過一次 Paradox Mods，然後關閉遊戲。
3. 第一次上傳執行 `tools\publish.bat`，新版本執行 `tools\publish.bat version`，只改文字和圖片執行 `tools\publish.bat texts`。
4. 第一次上傳後，把模組編號填進 `ModId` 並提交。

## 授權

程式碼採用 [GNU 通用公共授權條款第 3 版](LICENSE)（只限第 3 版），並附上可以和 Cities: Skylines II 結合使用的[額外許可](COPYING-EXCEPTION.md)。分享修改過的版本時，必須用同樣的授權公開原始碼。

- 來自其他專案的部分列在 [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)。
- `docs/images` 裡的圖片不適用 GPL。圖中是作者的 EMU900 列車模型，採用 [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/deed.zh-hant) 授權。台鐵的標誌和名稱屬於其權利人。

## AI 製作聲明與免責

程式碼、圖片和文字由 Anthropic 的 Claude 協助製作，製作方向與遊戲內測試由作者本人負責。

這是玩家自製的非官方作品，與 Paradox Interactive、Colossal Order、國營臺灣鐵路公司沒有任何關係，也未經其背書。所有商標屬於各自的權利人。

## 搜尋關鍵字

都市天際線2 集電弓模組、全車升弓、多弓同時升起、雙弓、只升一支集電弓、受電弓、電聯車、高鐵、地鐵、架線、パンタグラフ

Cities: Skylines II (CS2) train pantograph mod, raise all pantographs, multiple pantographs, only one pantograph raised, EMU, high-speed rail, metro, catenary, overhead line
