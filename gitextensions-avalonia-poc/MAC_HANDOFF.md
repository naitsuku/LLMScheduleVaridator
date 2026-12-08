# macOS 検証 引き継ぎ

Linux（Xvfb）で開発・確認してきた互換レイヤ PoC を、macOS 実機で検証するための手順とチェックリストです。

## 1. セットアップ（初回 15〜30 分程度）

前提: macOS 13 以降、Xcode Command Line Tools（`xcode-select --install`）、**git 2.43 以上**（Apple 同梱の git 2.39 では不可。`brew install git`）。
.NET 10 SDK は入っていれば流用し、なければ `$GE_WORK/dotnet` に自動で入れます。

```sh
git clone <このリポジトリ> gitextensions-avalonia-poc
cd gitextensions-avalonia-poc
export GE_WORK=~/ge-work          # 省略時も ~/ge-work
scripts/bootstrap.sh
```

`bootstrap.sh` が行うこと（再実行すると済んだ手順は飛ばします）:

1. .NET 10 SDK の用意
2. 上流 GitExtensions を検証済みコミット `98dab94a0d7a` で取得し（サブモジュールを含む）、`upstream-patch/` を適用
3. Win32 スタブ（macOS では arm64/x86_64 ユニバーサルの `libgewin32stub.dylib`）と StartupHook のビルド
4. GitExtensions のビルド。失敗した場合はログ `$GE_WORK/build.log` を確認
5. 分岐・マージ・タグを含む 300 コミットのデモリポジトリ `$GE_WORK/demo/big` を作成

## 2. 起動

```sh
scripts/run.sh browse ~/ge-work/demo/big          # リポジトリブラウザ
scripts/run.sh commit                             # カレントディレクトリのリポジトリでコミット画面
GE_ISOLATED_HOME=1 scripts/run.sh browse ...      # 設定を ~/ge-work/demo/home に分離（普段の設定を汚さない）
```

初回は「設定チェック」画面が出ることがあります。`GE_SHIM_AUTOCLOSE="FormChooseTranslation=Cancel,FormSettings=Cancel"` を付けると自動で閉じます。

## 3. 確認チェックリスト

Linux で動作確認済みの項目です。macOS でも同じに動くかを確認してください。

| # | 項目 | 確認方法 |
|---|---|---|
| 1 | 起動して FormBrowse が開く | `run.sh browse <repo>` |
| 2 | リビジョングラフ（レーン・マージ曲線・色・ブランチ/タグラベル） | demo/big で目視 |
| 3 | スクロール（トラックパッド・ホイール、Shift で横） | 二本指スクロール |
| 4 | 行選択：クリック、⌘/Shift の複数選択、↑↓/PageUp/PageDown/Home/End | ⌘ は Ctrl に読み替える（`InputState.MapMetaToControl`） |
| 5 | 右クリック（二本指クリック）のコンテキストメニュー | |
| 6 | 下ペインのコミット情報（アバター、作成者/日付/ハッシュ/親子、本文、ブランチ/タグ） | |
| 7 | コミット情報のリンククリックで、該当コミットへ移動 | 「Parent:」のハッシュをクリック |
| 8 | 差分ビューア | |
| 9 | コミット画面（`run.sh commit`）でのステージ操作と、メッセージ入力 | 日本語 IME での入力も試す |
| 10 | 各ダイアログ（ブランチ作成、チェックアウト、タグ、スタッシュ、リモート、設定） | メニューから開く |

## 4. macOS で起こりそうな問題と、見るべき場所

| 症状 | 可能性のある原因 | 場所 |
|---|---|---|
| 起動直後に `DllNotFoundException` / `EntryPointNotFoundException` | `GE_WIN32STUB` の dylib が見つからない、または `entries.txt` にない Win32 API | `scripts/run.sh`、`Win32Stub/`（`GE_WIN32STUB_LOG=1` で呼ばれた API がわかる） |
| dylib の読み込み拒否（quarantine） | ダウンロードしたバイナリの検疫属性 | `xattr -dr com.apple.quarantine .` か、手元でビルドし直す |
| 文字やアイコンがすべて 0 サイズ | `GetDeviceCaps` が 96 を返していない | `Win32Stub/overrides.c` |
| Retina で全体がぼやける | Bitmap キャッシュ（グラフなど）が 1x の `RenderTargetBitmap` | `Shim/Drawing/Image.cs`（`PixelSize` に描画スケールを掛ける対応が必要） |
| フォントの見た目、文字幅、行の高さが合わない | Segoe UI→.AppleSystemUIFont、Consolas→Menlo に置き換えている（設定済み） | `Shim/Drawing/Font.cs`、`TextMetrics.cs` |
| ⌘ ショートカットが効かない、または Ctrl と重複する | Meta→Control の読み替え | `Shim/Forms/InputState.cs` |
| メニューバーが画面上部ではなくウィンドウ内に出る | MenuStrip をウィンドウ内に描いている（現状の仕様） | `Shim/Forms/ToolStrip.cs`（NativeMenu 対応は今後の課題） |
| リビジョングラフにブランチ/タグのラベルが出ない（git が古いという警告も出る） | Apple git 2.39 に `for-each-ref --exclude`（2.42 で追加）がない【実機で確認】 | `brew install git` で 2.43 以上を PATH の先頭に置く |
| 起動直後に `Avalonia.Native was not able to start the RenderTimer`（-6661） | ディスプレイがスリープ中か画面ロック中で、使えるディスプレイが 0 台【実機で確認】 | ディスプレイを起こしてから起動する（リモートからなら `caffeinate -u -t 120 &`） |
| 起動直後に `Stack overflow`（`ManagedExtensibility.CurrentDomain_AssemblyResolve` の再帰） | UI カルチャが日本語のとき、.NET の例外メッセージ用リソースを探す処理と上流の AssemblyResolve が無限に再帰する【実機で確認】 | StartupHook が UI カルチャを en-US に固定する（`GE_KEEP_UI_CULTURE=1` で無効化） |
| `GE_SOFTWARE_RENDERING` | X11 専用なので macOS では無視される | `Shim/Forms/Application.cs` |

## 5. デバッグ用の環境変数

| 変数 | 内容 |
|---|---|
| `GE_SHIM_CAPTURE_DIR` / `GE_SHIM_CAPTURE_DELAY` | 表示された各フォームを PNG に保存する（ディレクトリと遅延 ms） |
| `GE_SHIM_AUTOCLOSE` | `FormType=Cancel,...` の形で、指定フォームを自動で閉じる |
| `GE_SHIM_DUMP_DIR` | 表示中の各フォームのコントロールツリー（表示状態・位置と大きさ）を5秒ごとにテキストで書き出す |
| `GE_SHIM_FOLDER_PICK` | フォルダ選択ダイアログを出さずに、指定したパスを選んだことにする（自動テスト用） |
| `GE_SHIM_TRACE_INPUT=1` | ポインタやキー入力の経路をログ出力 |
| `GE_SHIM_TRACE_RTB=1` | RichTextBox の再構築と EM_* メッセージをログ出力 |
| `GE_WIN32STUB_LOG=1` | スタブ化された Win32 API の初回呼び出しをログ出力 |
| `GE_DPI` | `GetDeviceCaps` が返す DPI（既定 96） |
| `GE_AVALONIA_LOG=Warning` | Avalonia のログを標準エラーへ出す |

## 6. GitHub Actions での macOS スモークテスト

`.github/workflows/macos.yml`（`macos-smoke`）は手動実行専用です。Actions タブから **Run workflow** で実行します。

- 中身: bootstrap → FormBrowse の起動 → フォームのキャプチャと画面全体のスクリーンショットを artifact として保存
- `runner` 入力で Apple silicon（`macos-15`）と Intel（`macos-15-intel`）を切り替えられる
- 非公開リポジトリでは、macOS ランナーは Actions の無料枠を 10 倍の速さで消費する点に注意

## 7. 開発の約束事

- 上流のソースは変更しない（例外は `upstream-patch/` だけ）。足りない API は互換レイヤ（`Shim/`）側に実装する
- ビルドは `build/build.sh <csproj>`、エラーの要約は `build/errs.sh <csproj>`
- Linux でのヘッドレス確認は `scripts/run_app.sh`、`scripts/drive_grid.sh`（Xvfb + xdotool）
- 詳しい経緯と実装の要点は `README.md`

## 8. 実機検証の結果（MacBook Pro、Apple silicon、macOS 26.3、日本語環境、Apple git 2.39.5）

| 項目 | 結果 |
|---|---|
| `bootstrap.sh`（SDK 取得から上流ビルドまで） | ○ 約1分半。Win32 スタブは arm64/x86_64 のユニバーサル dylib |
| FormBrowse：リビジョングラフ、アバター、コミット情報欄（リンク付き） | ○ Linux と同等。日付は日本語の書式で表示 |
| FormBrowse：グラフ上のブランチ/タグのラベル | ○ Homebrew git 2.56 で表示（Apple git 2.39 では一覧取得が失敗する） |
| commit / about / branch / checkout / tag / stash / remotes / settings / merge / pull / push / init の各画面 | ○ 12 画面すべて例外なしで表示 |
| コミット画面・スタッシュ画面のファイル一覧 | × 空のまま（Linux でも同じ。互換レイヤの TreeView が OwnerDraw に未対応。Mac 固有ではない） |
| 左ペインのブランチツリー | △ ルートノードだけで、展開されない（Linux でも同じ） |
| ダッシュボードからリポジトリを開く | × ツールバーの下が真っ白 → 修正済み、Mac 実機で確認（空の左右 ToolStripPanel が全幅を取っていた。Linux でも再現） |

Mac 固有で見つかった問題は 3 件（表 4 の【実機で確認】の行）。対処済みは UI カルチャの固定だけで、残る 2 件（git のバージョン、ディスプレイのスリープ）は環境側の問題。
