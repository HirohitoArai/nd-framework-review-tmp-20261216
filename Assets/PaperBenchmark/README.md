# Paper Benchmark

論文の表（3D・4Dブーリアン演算の処理時間と4Dの精度）を、ボタン一つで
測り直してログファイルに出すための測定コード。

## 使い方

Unity Editor のメニューから実行する。

- `Tools > Paper Benchmark > Run Full Bench (All Combinations)`
  全組合せ（3D・4Dとも Cube / Pole / Random / Hollow Cube の10組合せ×
  和・積・差）を測定する。数分かかる。進捗バーでキャンセルできる。
- `Tools > Paper Benchmark > Run Quick Bench (Cube-Cube only, for debugging)`
  Cube-Cube だけを測定する。動作確認・デバッグ用。
- `Tools > Paper Benchmark > Open Results Log`
  結果ログを開く。

結果はプロジェクト直下の `paper_benchmark_results.csv` に書かれる。
1組合せ終わるごとにファイルへ書き出して flush するので、途中で失敗・
キャンセルしても、そこまでの結果がログに残る。終了時にダイアログで
ログの場所を表示する。

## 計測条件

- 計時対象は `BooleanManager3D/4D.CutMeshes()` の中だけ（Stopwatch）。
  オブジェクト生成、和・積・差のファセット選択、精度集計、ファイル
  出力は計時に入らない。
- 組合せごとにウォームアップ1回（計時なし）のあと5回計時し、
  中央値・平均・最小・最大と各試行の時間をログに出す。
  各試行の前に `GC.Collect()` を呼ぶ（計時の外）。
- ObjB は各軸 +0.5 ずらして配置。`CELLSIZE = 0.1`（3D・4Dとも）。
  差集合は B − A。
- 4Dの精度集計: 体積と参照値の差、面積ベクトル和のノルム |S|、
  相手のいないリッジ数、TJの組数、3,000点の内外判定の不一致数
  （点は [-2.6, 2.6]^4 一様分布、System.Random シード0、
  全30演算で同じ点を使う）。

条件を変えたいときは `PaperBenchmark.cs` 冒頭の
`WarmupTrials` / `Trials` / `CellSize` を編集する。

## ファイル

- `PaperBenchmark.cs` — 測定本体
- `PaperObjects4D.cs` / `PaperObjects3D.cs` — 基本オブジェクト4種のデータ
- `Editor/PaperBenchmarkEntry.cs` — メニュー項目

## デバッグ

- まず Quick Bench で1組合せだけ回して、ログが出るか確認する。
- 失敗した組合せはログに `# ... FAILED:` の行が残り、Console に
  例外が出る。他の組合せは続行する。
- ブレークポイントは `PaperBenchmark.Run4D` / `Run3D` の
  `TimeCut(cut)` の前後、または `BooleanManager4D.CutMeshes` に置く。
- バッチ実行: `Unity -batchmode -executeMethod PaperBenchmark.RunBatch`
  でも同じログが出る。
