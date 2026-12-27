# Agent Usage Monitor 0.2.20

Windows 11 x64向けの起動不能の修正です。配布物は**未署名**です。
SHA256SUMSで資産の整合性を確認し、Windowsの保護機能を有効なまま使用してください。

## 修正

- Codex CLIを入れ直した（例: npm版からWinGet版へ）後、アプリが「起動できませんでした」と表示して起動しなくなる問題を直しました。設定に保存した`codex.exe`が無くなっていても起動し、取得時にPATH上の公式CLIを探し直します。`gh.exe`が無くなった場合も同じです。アカウントの照合は変わりません。
- 自動検出が、WinGet版のCodex（`codex-x86_64-pc-windows-msvc.exe`）を見つけられるようになりました。`codex.cmd`などのshellスクリプトは実行しません。
- Codexのfallbackまたは実行ファイルを設定画面で変更して保存するときは、これまでどおりファイルの存在を確認します。
- 起動できない場合のダイアログに、理由と読み込みに失敗したファイルを表示します。診断ログ（`diagnostics\host.jsonl`）にも理由のコードを記録します。

0.2.19以前で起動できなくなった場合は、0.2.20のSetupを実行して上書きインストールしてください。設定と履歴はそのまま使えます。

## 検証と限界

合成データの自動テストと、起動に失敗していた実際の設定のコピーで起動と取得を確認しています。
実機の画面操作・キーボード・スクリーンリーダー操作は未確認です。

## English

Fixes a startup failure. After reinstalling the Codex CLI (for example moving from the npm package to WinGet), the app
showed "could not start" and exited because the saved `codex.exe` no longer existed. The app now starts and looks up the
official CLI on PATH again when fetching; the same applies to `gh.exe`. Account verification is unchanged.

Auto detection now finds the WinGet build of Codex; shell scripts such as `codex.cmd` are never executed. Saving a
changed Codex fallback or executable in Settings still requires the file to exist. The startup failure dialog shows the
reason and the file that could not be loaded, and the diagnostics log records the reason code.

If 0.2.19 or earlier no longer starts, run the 0.2.20 Setup over it; settings and history are kept. Automated tests and a
copy of the settings that failed to start verify this. The installed UI, keyboard and screen-reader operation have not
been verified on a real machine. Binaries are unsigned; verify SHA256SUMS without disabling Windows protection.
