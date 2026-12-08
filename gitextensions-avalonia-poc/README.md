# GitExtensions on Avalonia — 互換レイヤ PoC

GitExtensions(WinForms 製の Windows 向け Git GUI)を macOS / Linux で動かすための検証です。
Avalonia 12 上に `System.Windows.Forms` / `System.Drawing` の互換レイヤを実装し、上流コードをほぼ無改変のままビルド・実行します。

> このディレクトリは LLMScheduleVaridator 本体とは無関係の検証コードです。

## 構成

| パス | 内容 |
| --- | --- |
| `Shim/` | 互換レイヤ。アセンブリ名は `System.Windows.Forms`(Windows 以外で WinForms の代わりに参照される) |
| `Shim/Generated/` | 参照アセンブリから生成した列挙型・Brushes/Pens(`tools/StubGen`) |
| `PlatformStubs/` | Windows 専用ライブラリ(WindowsAPICodePack Taskbar、WIC、SystemEvents、DirectorySearcher など)の API 互換スタブ |
| `build/CrossPlatform.targets` | ビルド注入。互換レイヤ参照、Windows 専用パッケージ除外、.resx の型名書き換え |
| `build/BeforeTfm.targets` | `net10.0-windows` 固定のプロジェクトを `net10.0` に変更 |
| `StartupHook/`, `Win32Stub/` | 検証用の仮措置。Win32 の P/Invoke を「0 を返すだけ」のネイティブライブラリに振り替える |
| `upstream-patch/` | 上流に必要だった最小限の変更(`AppSettings.cs` 29 行) |
| `scripts/` | Xvfb 上での起動・画面取り込み用スクリプト |
| `tools/` | 補助ツール(P/Invoke 一覧、型一覧、スモークテストなど) |

## 準備

作業ディレクトリ(`GE_WORK`)に以下を置きます。

- `dotnet/` — .NET SDK 10(`dotnet-install.sh --channel 10.0 --install-dir $GE_WORK/dotnet`)
- `src/gitextensions/` — 上流のクローン(サブモジュール込み)と `upstream-patch/*.patch` の適用

```sh
export GE_WORK=/path/to/work
git clone --recurse-submodules https://github.com/gitextensions/gitextensions $GE_WORK/src/gitextensions
git -C $GE_WORK/src/gitextensions apply $PWD/upstream-patch/AppSettings-nonwindows.patch
mkdir -p $GE_WORK/src/gitextensions/artifacts/Debug/bin/GitExtensions/net10.0/Plugins
build/setup.sh          # Win32 スタブと StartupHook
build/build.sh $GE_WORK/src/gitextensions/src/app/GitExtensions/GitExtensions.csproj
```

## 実行

```sh
xvfb-run -a -s "-screen 0 1400x900x24" scripts/run_app.sh 40 /tmp/shot.png browse /path/to/repo
```

環境変数(互換レイヤ側の開発用機能):

- `GE_SHIM_CAPTURE_DIR` / `GE_SHIM_CAPTURE_DELAY` — 表示された各フォームを PNG に保存
- `GE_SHIM_AUTOCLOSE="FormChooseTranslation=Cancel,Form=No"` — 指定フォームを自動で閉じる
- `GE_SOFTWARE_RENDERING=1` — X11 でソフトウェア描画を使う
- `GE_AVALONIA_LOG=Warning` — Avalonia のログを標準エラーへ

## リビジョングラフ（FormBrowse）

上流コード（`RevisionDataGridView` / `RevisionGraphColumnProvider` など）は無改変のまま、互換レイヤ側の実装で以下が動作します。

- グラフ列（レーン、マージ曲線、ブランチ色、ノード形状）、メッセージ・アバター・作成者・日付・コミットID列、参照ラベル
- 縦スクロール（ホイール・スクロールバー・キーボード）と Shift+ホイールの横スクロール
- 行選択：クリック、Ctrl/Shift による複数選択、↑↓/PageUp/PageDown/Home/End、右クリックのコンテキストメニュー

主な実装ポイント:

| 問題 | 対処 |
|---|---|
| `DpiUtil` が `GetDeviceCaps` スタブの 0 を受けて全寸法を 0 倍していた | `Win32Stub/overrides.c` で 96 DPI を返す（`GE_DPI` で変更可） |
| グラフはキャッシュ用 Bitmap にバックグラウンドスレッドで描画し、`Graphics` を保持し続ける | Bitmap 向け `Graphics` は描画操作をキューに積み、UI スレッドで Bitmap が読まれる時に `RenderTargetBitmap` へ再生する |
| GDI+ の `SetClip` は置き換え、`Clear(Transparent)` は画素の置き換え | 変換とクリップの状態を描画操作ごとにスナップショット。Bitmap 上の `Clear` は Skia で実行 |
| DataGridView が簡易描画のみだった | 表示順の列、Fill 列、`CellFormatting`/`CellPainting`、セルごとのクリップ、スクロールバー、選択、ヒットテスト、セルのマウスイベントを実装 |
| 空文字のツールチップが空のポップアップを開き、クリックを奪っていた | 空文字ではツールチップを出さない。`Active`/`Popup` に対応 |

動作確認:

```bash
scripts/make_demo_repo.sh $GE_WORK/demo/big 300          # 分岐・マージ・タグを含むテストリポジトリ
xvfb-run -a -s "-screen 0 1400x900x24" scripts/drive_grid.sh $GE_WORK/demo/big $GE_WORK/shots/d1   # xdotool で操作して撮影
```

`GE_SHIM_TRACE_INPUT=1` を付けると、ポインタやキー入力の経路をログに出力します。

未対応:
- グラフ上でのホバー時のツールチップ
- 行単位の再描画（現在は全体を再描画）

## コミット情報欄（RevisionInfo / CommitInfo）

上流の `CommitInfo` は `RichTextBox` に `SetXHTMLText` で書式付きテキストを流し込み、リンクの URL を `\v`（非表示文字）でリンク直後に埋め込み、`EM_GETCHARFORMAT` で1文字ずつ書式を読み戻してリンクを解決します。これを無改変で動かすため次を実装しました。

- `RichTextBox`（`Shim/Forms/RichTextBox.cs`）: 文字単位の書式モデル（太字・斜体・下線・取り消し線・リンク・非表示・上付き/下付き・色・フォント・サイズ）と段落書式（箇条書き・配置）。読み取り専用は Avalonia の `SelectableTextBlock` に Inline として描画、編集可能は従来どおり `TextBox`
- RTF のサブセット（`\v` 非表示、`\par`、`\u`）の `Rtf`/`SelectedRtf` 入出力、`SelectionTabs` によるタブ揃え、`DetectUrls`、`LinkClicked`、`ContentsResized`
- `SendMessage` のブリッジ: `Win32Stub/overrides.c` の `SendMessage*` が管理側コールバックへ転送し、`MessageBridge` が偽 HWND から Control を引いて `OnBridgedMessage` へ渡す。`EM_GET/SETCHARFORMAT`、`EM_GET/SETPARAFORMAT`、`EM_SETEVENTMASK`、`EM_GET/SETSCROLLPOS`、`WM_SETREDRAW` に対応

表示される内容: アバター、作成者・日付・コミットハッシュ・子/親コミット（リンク）、コミットメッセージ本文、含まれるブランチ/タグ、派生元タグ。リンクをクリックすると該当コミットへ移動します。

```bash
LINK_XY="490 367" xvfb-run -a -s "-screen 0 1400x900x24" scripts/drive_grid.sh $GE_WORK/demo/big $GE_WORK/shots/c4   # 親コミットのリンクをクリック
```

`GE_SHIM_TRACE_RTB=1` で RichTextBox の再構築とメッセージをログ出力します。

既知の問題: 「Commit hash:」ラベルがタブ位置より長く、値の列がわずかにずれる。
